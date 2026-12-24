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
            ["MarAzul"] = "#3F6FA3", ["MarVinho"] = "#A8483F", ["MarCreme"] = "#F1E8D6", ["MarVerde"] = "#5E9C8C", ["MarOcre"] = "#C98F4A", ["MarMostarda"] = "#E3A92F", ["MarMadeira"] = "#A97B50",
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
                    t.SetColor("_ShadowColor", HexColor(m.name == "MarVela" ? "#EFE3D8" : "#CDBFC6"));   // pano deixa passar luz; pintura clara nao vira rosa na sombra
                    t.SetFloat("_Preso", 1f);   // a pintura anda com a peca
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
        static Renderer Wake(Transform boat, float length, float beam)
        {
            const int along = 14, across = 6;
            float z0 = length * 0.46f, z1 = -length * 2.4f, half = beam * 1.5f + length * 0.18f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= along; i++)
                for (int j = 0; j <= across; j++) { float a = i / (float)along, x = j / (float)across * 2f - 1f; v.Add(new Vector3(x * half, 0f, Mathf.Lerp(z0, z1, a))); uv.Add(new Vector2(x, a)); }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++) { int a = i * (across + 1) + j, b = a + across + 1; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            var g = MeshObject("Rastro", WakeMat(), v, t, uv); g.transform.SetParent(boat, false);
            return g.GetComponent<Renderer>();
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

        // Gotas de agua (salto do golfinho, proa do barco). Quem usa solta as gotas: nada sai sozinho.
        static ParticleSystem Spray(Transform root, string name, int max)
        {
            var sp = new GameObject(name); sp.transform.SetParent(root, false);
            var ps = sp.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.gravityModifier = 0.9f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 34f; sh.radius = 0.15f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var so = ps.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var pr = sp.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); pr.sharedMaterial = MatUnlit("GotaMar", "#F3FAF7");
            return ps;
        }

        // Quem navega e quem vive na agua. f = metros pra frente do pier, s = pro lado.
        static void SeaLife(Transform root)
        {
            var side = Vector3.Cross(Vector3.up, pierDir).normalized;
            Vector3 P(float f, float s) => pierStart + pierDir * f + side * s;
            Vector3[] R(params (float f, float s)[] p) => p.Select(q => P(q.f, q.s)).ToArray();

            var v = Ship(root, "Veleiro", 7f, 2.1f, 1.9f, 0.1f, 0.05f, R((45, -22), (58, -2), (85, 8), (108, 0), (88, -20), (64, -30))); v.heel = 9f;
            v = Ship(root, "Traineira", 9f, 3.1f, 2.2f, 0.05f, 0.1f, R((38, 24), (50, 48), (82, 58), (104, 44), (84, 28), (58, 20))); v.roll = 3f;
            NightGlow(v.transform, (new Vector3(0f, 5.0f, 0.75f), Vector3.one * 0.22f), (new Vector3(0f, 1.95f, 0.2f), new Vector3(1.4f, 0.5f, 0.03f)), (new Vector3(0f, 1.95f, -1f), new Vector3(1.8f, 0.45f, 1.5f)));
            v = Ship(root, "Balsa", 24f, 6.2f, 4.2f, 0.12f, 0.3f, R((225, -180), (222, 0), (228, 180), (250, 195), (258, 0), (250, -195))); v.roll = 0.6f;
            NightGlow(v.transform, (new Vector3(0f, 2.45f, -1.6f), new Vector3(4.78f, 0.6f, 12.6f)), (new Vector3(0f, 4.4f, -0.4f), new Vector3(3.98f, 0.5f, 8.2f)), (new Vector3(0f, 8.7f, 3f), Vector3.one * 0.3f));
            var ps = Spray(root, "Espirro", 80);   // um so pra todos os saltos

            void Leap(string model, Vector3 c, Vector2 area, float h, float reach, float sec, Vector2 every, int jumps, float follow, float size)
            {
                var g = Child(root, model); g.position = c + Vector3.down * 2f; var body = SeaModel(model, g);
                var l = g.gameObject.AddComponent<Leaper>();
                l.center = c; l.area = area; l.across = side; l.height = h; l.reach = reach; l.seconds = sec; l.every = every; l.jumps = jumps; l.follow = follow; l.size = size;
                l.model = body; l.tail = g.GetComponentsInChildren<Transform>().First(x => x.name == "Rabo"); l.splash = ps;
            }
            // dois golfinhos em grupo
            Leap("Golfinho", P(40f, 4f), new Vector2(16f, 5f), 1.7f, 4.6f, 1.35f, new Vector2(12f, 26f), 3, 0f, 2.4f);
            Leap("Golfinho", P(43f, 4f), new Vector2(16f, 5f), 1.5f, 4.3f, 1.3f, new Vector2(12f, 26f), 3, 0.7f, 2.2f);

            void Bird(Vector3 c, float radius, float h, float speed, Transform[] perches)
            {
                var g = Child(root, "Gaivota"); g.position = c;
                SeaModel("Gaivota", g);
                var all = g.GetComponentsInChildren<Transform>(); Transform T(string n) => all.First(x => x.name == n);
                var b = g.gameObject.AddComponent<Gull>();
                b.center = c; b.radius = radius; b.height = h; b.speed = speed; b.perches = perches;
                b.arm = new[] { T("Asa.L"), T("Asa.R") }; b.hand = new[] { T("Mao.L"), T("Mao.R") }; b.feet = T("Patas");
            }
            // poucas e bem colocadas: duas no ceu, uma no pier
            // duas usam o pier e trocam de mourao; uma so voa. Voltas do pier altas e afastadas: por cima do mastro do barco e longe dos telhados
            var spots = GameObject.Find("Pier").GetComponentsInChildren<Transform>().Where(x => x.name == "Pouso").ToArray();
            Bird(P(20f, -6f), 10f, 6.5f, 5f, spots); Bird(P(24f, 7f), 12f, 7.5f, 5.4f, spots); Bird(P(46f, 12f), 19f, 11f, 6f, null);
        }

        const float PostOut = 0.2f, PostR = 0.1f, RailGap = 0.3f;   // eixo do mourao pra fora da borda do piso; raio; recuo da parede invisivel

        // Tubo macio por uma linha de pontos (mourao, corda, volta de corda). gomos = cordoes torcidos aparentes.
        static GameObject Tube(Transform root, string name, Material m, IList<Vector3> pts, System.Func<float, float> radius, int sides = 14, int strands = 0, float turns = 0f)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 dir = (pts[1] - pts[0]).normalized, side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            for (int i = 0; i < pts.Count; i++)
            {
                var d = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                side = (Quaternion.FromToRotation(dir, d) * side).normalized; dir = d;
                var up = Vector3.Cross(dir, side); float u = i / (pts.Count - 1f);
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides, r = radius(u) * (strands > 0 ? 1f + 0.13f * Mathf.Cos(a * strands + u * turns * Mathf.PI * 2f) : 1f);
                    v.Add(pts[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
                }
            }
            for (int i = 0; i < pts.Count - 1; i++)
                for (int j = 0; j < sides; j++) { int a = i * sides + j, b = i * sides + (j + 1) % sides; t.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides }); }
            var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
            int k = (pts.Count / 2) * sides;
            if (Vector3.Dot(mesh.normals[k], v[k] - pts[pts.Count / 2]) < 0f) { t.Reverse(); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); }
            mesh.RecalculateBounds();
            var g = new GameObject(name); g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }
        // Corda bamba e torcida entre dois pontos.
        static GameObject Cord(Transform root, Material m, Vector3 a, Vector3 b, float drop, float r, bool twist = true)
        {
            float len = (b - a).magnitude; int n = Mathf.Max(12, Mathf.CeilToInt(len / (twist ? 0.03f : 0.12f)));
            var p = new List<Vector3>();
            for (int i = 0; i <= n; i++) { float u = i / (float)n; p.Add(Vector3.Lerp(a, b, u) + Vector3.down * drop * 4f * u * (1f - u)); }
            return Tube(root, "Corda", m, p, _ => r, twist ? 9 : 6, twist ? 3 : 0, len / 0.55f);
        }
        // Tres voltas de corda em torno de um mourao de raio R.
        static void Coil(Transform root, Material m, Vector3 c, float R)
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= 60; i++) { float a = i / 60f * Mathf.PI * 6f; p.Add(c + new Vector3(Mathf.Cos(a) * R, (i / 60f - 0.5f) * 0.115f, Mathf.Sin(a) * R)); }
            Tube(root, "Volta de corda", m, p, u => 0.021f * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 40f + 0.05f), 8);
        }
        // Mourao inteiro, do fundo ao topo, com a cabeca arredondada (plana no meio: e onde a gaivota pousa).
        static void Post(Transform root, Material m, float x, float z, float yTop, float r, float rTop)
        {
            var p = new List<Vector3>(); var rs = new List<float>();
            void Ring(float y, float q) { p.Add(new Vector3(x, y, z)); rs.Add(q); }
            for (int i = 0; i <= 8; i++) Ring(Mathf.Lerp(-1.2f, yTop - 0.09f, i / 8f), Mathf.Lerp(r * 1.06f, rTop, i / 8f));
            Ring(yTop - 0.075f, rTop * 0.93f); Ring(yTop - 0.06f, rTop * 1.08f); Ring(yTop - 0.03f, rTop * 1.12f); Ring(yTop - 0.01f, rTop * 1.05f); Ring(yTop - 0.002f, rTop * 0.92f); Ring(yTop, rTop * 0.75f); Ring(yTop + 0.0005f, 0.001f);
            Tube(root, "Mourao", m, p, u => rs[Mathf.RoundToInt(u * (rs.Count - 1))], 18);
        }

        // Espuma da agua batendo numa estaca (a altura vem da agua, no shader).
        static void StakeFoam(Transform root, float x, float z)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= 12; i++) { float a = i / 12f * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * 0.09f); v.Add(d * 0.4f); uv.Add(new Vector2(i / 12f, 0f)); uv.Add(new Vector2(i / 12f, 1f)); }
            for (int i = 0; i < 12; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            var f = MeshObject("Espuma estaca", FoamMat(), v, t, uv); f.transform.SetParent(root, false); f.transform.localPosition = new Vector3(x, -0.165f, z);
            f.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Em cima do pier, so o que conta historia: guarda-corpo de corda, luzinhas ate o poste, pescaria e um covo. O resto fica livre pro mar.
        static void PierLife(Transform root, float len, float half, float top, System.Func<float, float> Y)
        {
            Material post = Mat("Trunk", "#8A6A4F"), corda = Mat("Corda", "#D8C39A"), ferro = Mat("MarFerro", "#4A4550");
            // Mouroes por fora do piso (nada atravessa as tabuas), com travessa embaixo segurando as vigas.
            // Do lado do mar sobem e levam a corda; do lado do barco ficam baixos. O de z = 8 e o mastro das luzinhas.
            // Altura da corda: a vara da pescaria encosta nela por cima (z = 10,2) sem cruzar.
            const float rail = 0.855f, low = 0.45f;
            float X = half + PostOut; var zs = new List<float>();
            void Perch(float x, float y, float z, Vector3 outward) { var p = Child(root, "Pouso"); p.localPosition = new Vector3(x, y, z); p.localRotation = Quaternion.LookRotation(outward); }
            for (float z = 2f; z <= len; z += 3f)
            {
                bool mast = Mathf.Approximately(z, 8f);
                Post(root, post, -X, z, mast ? top + 2.42f : Y(z) + 1f, PostR, mast ? 0.065f : PostR);
                Post(root, post, X, z, Y(z) + 0.12f, PostR, PostR);
                Part(root, "Travessa", post, new Vector3(0f, Y(z) - 0.29f, z), new Vector3(2f * (X - PostR), 0.14f, 0.14f), false);
                if (z > 6f)   // maos francesas: do mourao pra travessa, onde a estrutura aparece por cima da agua
                    foreach (float s in new[] { -1f, 1f }) Part(root, "Mao francesa", post, new Vector3(s * (X - 0.36f), Y(z) - 0.52f, z), new Vector3(0.08f, 0.62f, 0.09f), false).transform.localRotation = Quaternion.Euler(0f, 0f, s * 45f);
                float rm = mast ? 0.092f : PostR;
                foreach (float h in new[] { rail, low }) Coil(root, corda, new Vector3(-X, Y(z) + h, z), rm + 0.018f);
                zs.Add(z);
            }
            foreach (float z in new[] { 8f, 14f }) Coil(root, corda, new Vector3(X, top - 0.05f, z), PostR + 0.018f);   // onde o barco amarra
            for (int i = 1; i < zs.Count; i++)
                foreach (var (h, s) in new[] { (rail, 0.12f), (low, 0.1f) })
                    Cord(root, corda, new Vector3(-X, Y(zs[i - 1]) + h, zs[i - 1] + 0.1f), new Vector3(-X, Y(zs[i]) + h, zs[i] - 0.1f), s, 0.022f);
            // pousos com caminho livre pro mar: longe do mastro, do poste e da vara (a seta azul e por onde ela chega)
            Perch(-X, Y(5f) + 1f, 5f, Vector3.left); Perch(-X, Y(2f) + 1f, 2f, Vector3.left); Perch(X, top + 0.12f, len, Vector3.forward);
            for (float z = 2f; z <= len; z += 3f) foreach (float x in new[] { -X, X }) StakeFoam(root, x, z);
            // luzinhas do mastro ate o poste do fim: acendem com as da rua
            var varal = Child(root, "Varal do pier"); varal.gameObject.AddComponent<NightLight>();
            Vector3 v1 = new(-half + 0.27f, top + 2.5f, len - 0.46f);
            Vector3 mid = new(-half - PostOut + 0.01f, top + 2.3f, 8f + 0.07f);   // sai da face do mastro (o mourao de z = 8 e mais alto)
            Cord(root, ferro, mid, v1, 0.3f, 0.009f, false);
            for (int i = 1; i < 6; i++)
            {
                float u = i / 6f; var q = Vector3.Lerp(mid, v1, u) + Vector3.down * (0.3f * 4f * u * (1f - u) + 0.07f);
                Cyl(root, "Soquete", ferro, q + Vector3.up * 0.045f, new Vector3(0.035f, 0.03f, 0.035f));
                Ball(root, "Lampada", Mat("LampadaFria", "#F3E6C4"), q, 0.07f).transform.localScale = new Vector3(0.07f, 0.09f, 0.07f);
                var g = Ball(varal, "Brilho", MatUnlit("Glow", "#FFD58A"), q, 0.08f); g.transform.localScale = new Vector3(0.08f, 0.1f, 0.08f); g.GetComponent<Renderer>().enabled = false;
            }
            // pescaria: a vara e o balde vem do modelo; boia e linha se mexem (FishingRod)
            var pesca = Child(root, "Pescaria"); pesca.localPosition = new Vector3(-half + 0.26f, top, 10.2f);
            var imp = (ModelImporter)AssetImporter.GetAtPath("Assets/Art/Mar/Pesca.fbx");
            if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }   // a FishingRod flexiona a malha
            var rod = SeaModel("Pesca", pesca).GetComponentsInChildren<Transform>().First(x => x.name == "Vara");
            var f0 = pesca.gameObject.AddComponent<FishingRod>();
            f0.rod = rod;
            f0.tip = rod.GetComponent<MeshFilter>().sharedMesh.vertices.OrderByDescending(q => q.sqrMagnitude).First();   // o ponto mais longe do cabo
            var bob = Child(pesca, "Boinha");
            var drop = f0.TipNow + root.TransformDirection(Vector3.left) * 0.45f; drop.y = Sea.Level; bob.position = drop; bob.localScale = Vector3.one * 2f; f0.bob = bob;   // grande de proposito: tem que se ver do pier
            Ball(bob, "Boia baixo", Mat("MarVela", "#FBF6EC"), new Vector3(0f, -0.012f, 0f), 0.105f); Ball(bob, "Boia cima", Mat("MarBoia", "#E8734F"), new Vector3(0f, 0.012f, 0f), 0.108f);
            Cyl(bob, "Antena", Mat("MarBoia", "#E8734F"), new Vector3(0f, 0.08f, 0f), new Vector3(0.016f, 0.035f, 0.016f));
            var line = Child(pesca, "Linha").gameObject.AddComponent<LineRenderer>(); f0.line = line;
            line.useWorldSpace = true; line.positionCount = 10; line.widthMultiplier = 0.007f; line.sharedMaterial = MatUnlit("LinhaPesca", "#F4EFE2"); line.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 10; i++) line.SetPosition(i, Vector3.Lerp(f0.TipNow, bob.position, i / 9f));
            var covo = SeaModel("Covo", root); covo.localPosition = new Vector3(-half + 0.4f, top, len - 1.3f); covo.localRotation *= Quaternion.Euler(0f, 82f, 0f);
        }
    }
}
