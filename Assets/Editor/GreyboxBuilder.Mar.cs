using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Vida do mar: malha da agua com ondas, embarcacoes nas rotas, gaivotas, peixes e golfinhos saltando, e o que ha em cima do pier.
    // Modelos: Art/mar_build.py (o nome do material diz a cor).
    public static partial class GreyboxBuilder
    {
        static readonly Dictionary<string, string> SeaColors = new()
        {
            ["MarAzul"] = "#3F6FA3", ["MarVinho"] = "#A8483F", ["MarCreme"] = "#F1E8D6", ["MarVerde"] = "#5E9C8C", ["MarOcre"] = "#D9A441", ["MarMadeira"] = "#A97B50",
            ["MarEscura"] = "#6E4E38", ["MarVela"] = "#FBF6EC", ["MarVidro"] = "#35566B", ["MarRede"] = "#7FA08C", ["MarBoia"] = "#E8734F", ["MarFerro"] = "#4A4550",
            ["MarGaivota"] = "#F7F4EC", ["MarAsa"] = "#A9B4BE", ["MarPreto"] = "#2E2C33", ["MarBico"] = "#EBA33C", ["MarGolfinho"] = "#6E8CA3", ["MarBarriga"] = "#DCE6EA", ["MarPeixe"] = "#8FB7C4",
        };

        /// <summary>Modelo de varias pecas com os materiais trocados pelos do jogo (cor pelo nome).</summary>
        static Transform Model(string path, Transform parent, Dictionary<string, string> colors)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    var t = Mat(m.name, colors[m.name]);
                    t.SetFloat("_Cull", 0f);   // borda do casco, pano e nadadeira aparecem dos dois lados
                    return t;
                }).ToArray();
            g.transform.SetParent(parent, false);
            return g.transform;
        }
        static Transform SeaModel(string name, Transform parent) => Model($"Assets/Art/Mar/{name}.fbx", parent, SeaColors);

        // Agua numa malha so, da beira ate o horizonte: aneis de 2 m onde ha onda, largos la longe. uv.y = metros ate a praia / 15,3.
        static void SeaMesh()
        {
            var off = new List<float> { 0.7f, 2f, 3.5f, 5f, 7f };
            while (off[^1] < 60f) off.Add(off[^1] + 2f);
            while (off[^1] < 200f) off.Add(off[^1] * 1.05f);
            while (off[^1] < 900f) off.Add(off[^1] * 1.35f);
            int n = islandRim.Length;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (float o in off)
                for (int i = 0; i <= n; i++) { v.Add(Toward(islandRim[i % n], o) + Vector3.up * Sea.Level); uv.Add(new Vector2(i / (float)n, (o - 0.7f) / 15.3f)); }
            for (int r = 0; r < off.Count - 1; r++)
                for (int i = 0; i < n; i++) { int a = r * (n + 1) + i, b = a + n + 1; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            var g = MeshObject("Mar", WaterMat(), v, t, uv);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var sea = g.AddComponent<Sea>();
            sea.center = IslandCenter; sea.radius = new Vector2(RX, RZ);
        }

        static Material WakeMat()
        {
            string path = $"{MatDir}/Rastro.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Wake")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Wake");
            return m;
        }

        // Faixa deitada atras da proa, com pontos bastante pra acompanhar a onda.
        static void Wake(Transform boat, float length, float beam)
        {
            const int along = 14, across = 6;
            float z0 = length * 0.46f, z1 = -length * 2.4f, half = beam * 1.5f + length * 0.18f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= along; i++)
                for (int j = 0; j <= across; j++) { float a = i / (float)along, x = j / (float)across * 2f - 1f; v.Add(new Vector3(x * half, 0f, Mathf.Lerp(z0, z1, a))); uv.Add(new Vector2(x, a)); }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++) { int a = i * (across + 1) + j, b = a + across + 1; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            MeshObject("Rastro", WakeMat(), v, t, uv).transform.SetParent(boat, false);
        }

        static Vessel Ship(Transform root, string model, float length, float beam, float speed, float start, float draft, IEnumerable<Vector3> route)
        {
            var b = new GameObject(model).transform;
            b.SetParent(root, false);
            b.position = route.First() + Vector3.up * Sea.Level;   // fora da ilha: na origem o rastro tirava a grama
            var body = SeaModel(model, b);
            var v = b.gameObject.AddComponent<Vessel>();
            v.route = route.ToArray(); v.speed = speed; v.start = start; v.length = length; v.beam = beam; v.draft = draft;
            v.sail = b.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Vela");
            Wake(b, length, beam);
            return v;
        }

        static void NightGlow(Transform b, params (Vector3 at, Vector3 size)[] lamps)
        {
            var n = Child(b, "Luzes"); n.gameObject.AddComponent<NightLight>();
            foreach (var (at, size) in lamps) Part(n, "Brilho", MatUnlit("Glow", "#FFD58A"), at, size, false).GetComponent<Renderer>().enabled = false;
        }

        // Quem navega e quem vive na agua. f = metros pra frente do pier, s = pro lado.
        static void SeaLife(Transform root)
        {
            var side = Vector3.Cross(Vector3.up, pierDir).normalized;
            Vector3 P(float f, float s) => pierStart + pierDir * f + side * s;
            Vector3[] R(params (float f, float s)[] p) => p.Select(q => P(q.f, q.s)).ToArray();

            var v = Ship(root, "Veleiro", 7f, 2.1f, 1.9f, 0.1f, 0.05f, R((45, -22), (58, -2), (85, 8), (108, 0), (88, -20), (64, -30))); v.heel = 9f;
            v = Ship(root, "Veleiro", 7f, 2.1f, 2.1f, 0.55f, 0.05f, R((115, 15), (135, 40), (165, 32), (170, -4), (146, -26), (122, -12))); v.heel = 10f; v.name = "Veleiro 2";
            v = Ship(root, "Traineira", 9f, 3.1f, 2.2f, 0.05f, 0.1f, R((38, 24), (50, 48), (82, 58), (104, 44), (84, 28), (58, 20))); v.roll = 3f;
            NightGlow(v.transform, (new Vector3(0f, 5.0f, 0.75f), Vector3.one * 0.22f), (new Vector3(0f, 1.95f, 0.2f), new Vector3(1.4f, 0.5f, 0.03f)), (new Vector3(0f, 1.95f, -1f), new Vector3(1.8f, 0.45f, 1.5f)));
            v = Ship(root, "Balsa", 24f, 6.2f, 4.2f, 0.12f, 0.3f, R((225, -180), (222, 0), (228, 180), (250, 195), (258, 0), (250, -195))); v.roll = 0.6f;
            NightGlow(v.transform, (new Vector3(0f, 2.45f, -1.6f), new Vector3(4.78f, 0.6f, 12.6f)), (new Vector3(0f, 4.4f, -0.4f), new Vector3(3.98f, 0.5f, 8.2f)), (new Vector3(0f, 8.7f, 3f), Vector3.one * 0.3f));
            // jangada: volta inteira na ilha, perto o bastante pra ver da praia
            v = Ship(root, "Jangada", 5.5f, 1.8f, 1.25f, 0.02f, 0.02f,
                Enumerable.Range(0, 18).Select(i => { float a = i * Mathf.PI * 2f / 18f; return IslandCenter + new Vector3(Mathf.Cos(a) * (RX + 20f), 0f, Mathf.Sin(a) * (RZ + 20f)); })); v.heel = 5f; v.roll = 3f;

            // espirro de agua, um so pra todos os saltos
            var sp = new GameObject("Espirro"); sp.transform.SetParent(root, false);
            var ps = sp.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.gravityModifier = 0.9f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 80;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 34f; sh.radius = 0.15f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var so = ps.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var pr = sp.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); pr.sharedMaterial = MatUnlit("GotaMar", "#F3FAF7");

            void Leap(string model, Vector3 c, Vector2 area, float h, float reach, float sec, Vector2 every, int jumps, float follow, float size)
            {
                var g = Child(root, model); g.position = c + Vector3.down * 2f; var body = SeaModel(model, g);
                var l = g.gameObject.AddComponent<Leaper>();
                l.center = c; l.area = area; l.across = side; l.height = h; l.reach = reach; l.seconds = sec; l.every = every; l.jumps = jumps; l.follow = follow; l.size = size;
                l.model = body; l.tail = g.GetComponentsInChildren<Transform>().First(x => x.name == "Rabo"); l.splash = ps;
            }
            Leap("Peixe", P(19f, -4f), new Vector2(5f, 4f), 0.8f, 1.5f, 0.75f, new Vector2(4f, 11f), 1, 0f, 0.7f);
            Leap("Peixe", P(22f, 8f), new Vector2(5f, 5f), 0.95f, 1.7f, 0.8f, new Vector2(6f, 15f), 2, 3f, 0.7f);
            // dois golfinhos em grupo
            Leap("Golfinho", P(40f, 4f), new Vector2(16f, 5f), 1.7f, 4.6f, 1.35f, new Vector2(12f, 26f), 3, 0f, 2.4f);
            Leap("Golfinho", P(43f, 4f), new Vector2(16f, 5f), 1.5f, 4.3f, 1.3f, new Vector2(12f, 26f), 3, 0.7f, 2.2f);

            void Bird(Vector3 c, float radius, float h, float speed, Transform perch)
            {
                var g = Child(root, "Gaivota"); g.position = c;
                SeaModel("Gaivota", g);
                var all = g.GetComponentsInChildren<Transform>(); Transform T(string n) => all.First(x => x.name == n);
                var b = g.gameObject.AddComponent<Gull>();
                b.center = c; b.radius = radius; b.height = h; b.speed = speed; b.perch = perch;
                b.arm = new[] { T("Asa.L"), T("Asa.R") }; b.hand = new[] { T("Mao.L"), T("Mao.R") }; b.feet = T("Patas");
            }
            Bird(P(24f, 5f), 13f, 6.5f, 5f, null); Bird(P(33f, -9f), 17f, 8.5f, 5.6f, null); Bird(P(52f, 14f), 20f, 11f, 6f, null);
            Bird(P(48f, 30f), 9f, 5f, 5f, null); Bird(IslandCenter + new Vector3(-24f, 0f, -6f), 15f, 7f, 5f, null);
            foreach (var pp in GameObject.Find("Pier").GetComponentsInChildren<Transform>().Where(x => x.name == "Pouso").ToArray()) Bird(P(12f, 0f), 11f, 4.5f, 5f, pp);
            foreach (var pp in root.GetComponentsInChildren<Transform>().Where(x => x.name == "Pouso").ToArray()) Bird(pp.position, 12f, 5f, 5f, pp);
        }

        // Em cima e em volta do pier: guarda-corpo de corda, espuma nas estacas, varal de lampadas, covos, barril, balde, vara de pesca.
        static void PierLife(Transform root, float len, float half, float top, System.Func<float, float> Y)
        {
            Material post = Mat("Trunk", "#8A6A4F"), corda = Mat("Corda", "#D8C39A"), madeira = Mat("Caixote", "#B88A5C"), ferro = Mat("MarFerro", "#4A4550");
            Transform Perch(Vector3 at) { var p = Child(root, "Pouso"); p.localPosition = at + Vector3.up * 0.27f; return p; }
            void Sag(Vector3 a, Vector3 b, float drop, Material m)   // corda bamba em 6 gomos
            {
                Vector3 last = a;
                for (int i = 1; i <= 6; i++) { float u = i / 6f; var q = Vector3.Lerp(a, b, u) + Vector3.down * drop * 4f * u * (1f - u); { var c = Cyl(root, "Corda", m, (last + q) / 2f, new Vector3(m == ferro ? 0.018f : 0.035f, (q - last).magnitude / 2f, m == ferro ? 0.018f : 0.035f)); c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, q - last); } last = q; }
            }
            // moirões altos do lado esquerdo e corda entre eles; do lado do barco fica aberto
            var tops = new List<Vector3>();
            for (float z = 2f; z <= len; z += 3f)
            {
                var a = new Vector3(-half, Y(z) + 0.82f, z);
                Cyl(root, "Mourao", post, new Vector3(-half, Y(z) + 0.45f, z), new Vector3(0.15f, 0.4f, 0.15f));
                Cyl(root, "Mourao topo", corda, new Vector3(-half, Y(z) + 0.70f, z), new Vector3(0.19f, 0.035f, 0.19f));
                tops.Add(a);
            }
            for (int i = 1; i < tops.Count; i++) { Sag(tops[i - 1] - Vector3.up * 0.12f, tops[i] - Vector3.up * 0.12f, 0.16f, corda); Sag(tops[i - 1] - Vector3.up * 0.45f, tops[i] - Vector3.up * 0.45f, 0.12f, corda); }
            Perch(tops[2]); Perch(new Vector3(half, top + 0.1f, 14f));
            // espuma batendo nas estacas
            var foam = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Espuma do barco.mat");
            for (float z = 2f; z <= len; z += 3f)
                foreach (float x in new[] { -half, half })
                {
                    var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                    for (int i = 0; i <= 12; i++) { float a = i / 12f * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * 0.09f); v.Add(d * 0.42f); uv.Add(new Vector2(i / 12f, 0f)); uv.Add(new Vector2(i / 12f, 1f)); }
                    for (int i = 0; i < 12; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
                    var f = MeshObject("Espuma estaca", foam, v, t, uv); f.transform.SetParent(root, false); f.transform.localPosition = new Vector3(x, -0.165f, z);
                    f.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            // varal de lampadas da areia ate o poste do fim: acende com as luzes da rua
            var varal = Child(root, "Varal do pier"); varal.gameObject.AddComponent<NightLight>();
            Vector3 v0 = new(-half, Y(2f) + 2.3f, 2f), v1 = new(-half + 0.15f, top + 2.5f, len - 0.4f);
            Cyl(root, "Mastro do varal", post, new Vector3(-half, Y(2f) + 1.15f, 2f), new Vector3(0.12f, 1.2f, 0.12f));
            Vector3 mid = new(-half, top + 2.35f, 8f); Cyl(root, "Mastro do varal", post, new Vector3(-half, top + 1.18f, 8f), new Vector3(0.12f, 1.22f, 0.12f));
            foreach (var (a, b) in new[] { (v0, mid), (mid, v1) })
            {
                Sag(a, b, 0.32f, ferro);
                for (int i = 1; i < 6; i++)
                {
                    float u = i / 6f; var q = Vector3.Lerp(a, b, u) + Vector3.down * (0.32f * 4f * u * (1f - u) + 0.09f);
                    Ball(root, "Lampada", Mat("LampadaFria", "#F3E6C4"), q, 0.08f); var g = Ball(varal, "Brilho", MatUnlit("Glow", "#FFD58A"), q, 0.092f); g.GetComponent<Renderer>().enabled = false;
                }
            }
            // covos de caranguejo empilhados, barril com vara, balde e rolo de rede, junto da borda pra nao fechar a passagem
            var rede = Mat("MarRede", "#7FA08C");
            void Covo(Vector3 at, float yaw)
            {
                var c = Child(root, "Covo"); c.localPosition = at; c.localRotation = Quaternion.Euler(0f, yaw, 0f);
                foreach (float x in new[] { -0.24f, 0.24f }) foreach (float z in new[] { -0.17f, 0.17f }) Part(c, "Ripa", madeira, new Vector3(x, 0.16f, z), new Vector3(0.035f, 0.32f, 0.035f), false);
                foreach (float y in new[] { 0.02f, 0.31f }) { foreach (float z in new[] { -0.17f, 0f, 0.17f }) Part(c, "Ripa", madeira, new Vector3(0f, y, z), new Vector3(0.52f, 0.03f, 0.035f), false); foreach (float x in new[] { -0.24f, 0.24f }) Part(c, "Ripa", madeira, new Vector3(x, y, 0f), new Vector3(0.035f, 0.03f, 0.37f), false); }
                Part(c, "Tela", rede, new Vector3(0f, 0.16f, 0f), new Vector3(0.45f, 0.26f, 0.31f), false);
            }
            Covo(new Vector3(-half + 0.34f, top, 9.9f), 86f); Covo(new Vector3(-half + 0.36f, top + 0.33f, 9.95f), 97f); Covo(new Vector3(-half + 0.33f, top, 10.55f), 78f);
            Cyl(root, "Barril", Mat("MarOcre", "#D9A441"), new Vector3(-half + 0.35f, top + 0.3f, 7.1f), new Vector3(0.46f, 0.3f, 0.46f), true);
            foreach (float y in new[] { 0.14f, 0.46f }) Cyl(root, "Barril aro", ferro, new Vector3(-half + 0.35f, top + y, 7.1f), new Vector3(0.485f, 0.025f, 0.485f));
            Rope(root, Mat("MarEscura", "#6E4E38"), new Vector3(-half + 0.3f, top + 0.5f, 7.1f), new Vector3(-half - 1.1f, top + 1.9f, 7.9f));
            Rope(root, Mat("MarVela", "#FBF6EC"), new Vector3(-half - 1.1f, top + 1.9f, 7.9f), new Vector3(-half - 1.35f, -0.2f, 8.1f));
            Ball(root, "Boinha", Mat("MarBoia", "#E8734F"), new Vector3(-half - 1.35f, -0.17f, 8.1f), 0.13f);
            Cyl(root, "Balde", Mat("MarAzul", "#3F6FA3"), new Vector3(half - 0.25f, top + 0.14f, 6.4f), new Vector3(0.28f, 0.14f, 0.28f)); Cyl(root, "Balde agua", Mat("Agua", "#8FD0E8"), new Vector3(half - 0.25f, top + 0.275f, 6.4f), new Vector3(0.24f, 0.008f, 0.24f));
            foreach (var (x, z, s) in new[] { (0.36f, 12.0f, 0.5f), (0.52f, 12.35f, 0.38f) }) Ball(root, "Rede", rede, new Vector3(-half + x, top + 0.08f, z), s).transform.localScale = new Vector3(s, s * 0.45f, s * 0.8f);
        }
    }
}
