using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Praca dos Gatos: abrigos ao norte (portas pra camera), fonte com a bacia rasa a leste, potes e camas ao lado dos abrigos,
    // quadro na entrada da rua e a mesa da feira ao sul, que so aparece no sabado a noite. Modelos: Art/praca_build.py.
    public static partial class GreyboxBuilder
    {
        const string PracaArt = "Assets/Art/Praca";
        static Dictionary<string, string> pracaColors;
        static Dictionary<string, string> PracaColors => pracaColors ??= new(IslandColors)
        {
            ["PracaParede"] = "#F1DFC0", ["PracaTelha"] = "#C9674A", ["PracaTelhaClara"] = "#D98163", ["PracaAlmofada"] = "#D98A8A", ["PedraFonte"] = "#B8B2AA", ["PracaPedraClara"] = "#D3CCC0",
            ["PracaCobre"] = "#B9774A", ["AguaFonte"] = "#8FD0E8", ["PracaFio"] = "#C23A33", ["PracaPalha"] = "#D9B27A", ["PracaPano"] = "#C9574A", ["Brilho"] = "#FFD58A",
        };

        // (id, x, giro). Um abrigo a mais e uma linha a mais: o jogo le a quantidade daqui.
        static readonly (string id, float x, float yaw)[] ShelterPlaces = { ("abrigo_1", -2.13f, 5f), ("abrigo_2", -0.71f, 2f), ("abrigo_3", 0.71f, -2f), ("abrigo_4", 2.13f, -5f) };
        const float ShelterZ = 5.95f, BasinAt = 112.5f, BasinR = 1.95f;

        static Transform PracaModel(string name, Transform at)
        {
            var t = Model($"{PracaArt}/{name}.fbx", at, PracaColors);
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("Lampada")) { r.name = "Brilho"; r.sharedMaterial = MatUnlit("Glow", "#FFD58A"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            return t;
        }

        // modo 0 = espelho, 1 = fio de agua, 2 = gota
        static Material FountainMat(string name, int mode)
        {
            string path = $"{MatDir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Fountain")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Fountain");
            bool clear = mode == 1;
            m.SetFloat("_Fluxo", mode);
            m.SetFloat("_Src", clear ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : 1f); m.SetFloat("_Dst", clear ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : 0f); m.SetFloat("_ZW", clear ? 0f : 1f);
            m.renderQueue = clear ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
            m.SetShaderPassEnabled("DepthOnly", !clear);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Agua de um tanque: espelho com a beira (raios a e b, miolo no centro), fios das bicas e gotas onde caem.</summary>
        static void Water(Transform model, string name, Vector2 rim, float core, float murk, params Vector3[] falls)
        {
            float level = 0f, top = 0f;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                bool mirror = r.name.StartsWith("Agua"), jet = r.name.StartsWith("Jatos");
                if (!mirror && !jet) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = r.sharedMaterial = FountainMat(name + (jet ? "Fio" : ""), jet ? 1 : 0);
                if (jet) { top = r.bounds.max.y; m.SetVector("_Queda", new Vector4(r.bounds.max.y, r.bounds.min.y, 0f, 0f)); continue; }
                level = r.bounds.max.y;
                Vector3 Q(int i) => i < falls.Length ? falls[i] : Vector3.one * 999f; var c = model.position; float a = model.eulerAngles.y * Mathf.Deg2Rad;
                m.SetVector("_Centro", new Vector4(c.x, c.z, rim.x, rim.y)); m.SetVector("_Giro", new Vector4(Mathf.Cos(a), Mathf.Sin(a), core, 0f)); m.SetFloat("_Fundura", murk);
                m.SetVector("_Q01", new Vector4(Q(0).x, Q(0).z, Q(1).x, Q(1).z)); m.SetVector("_Q23", new Vector4(Q(2).x, Q(2).z, Q(3).x, Q(3).z));
            }
            float force = Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0.3f, 0.45f, top - level));
            foreach (var f in falls)
            {
                var ps = Spray(model, "Gotas da bica", 18); ps.transform.position = new Vector3(f.x, level + 0.01f, f.z);
                var main = ps.main; main.loop = main.playOnAwake = main.prewarm = true; main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f * force, 1.0f * force); main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.009f, 0.022f); main.gravityModifier = 0.7f;
                var em = ps.emission; em.enabled = true; em.rateOverTime = 42f;
                var sh = ps.shape; sh.angle = 32f; sh.radius = 0.03f;
                var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = FountainMat("FonteGota", 2); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Bloqueio invisivel redondo (a malha bonita fica sem colisao).
        static void Drum(Transform p, string name, Vector3 at, Vector3 size) => Object.DestroyImmediate(Cyl(p, name, null, at, size, true).GetComponent<Renderer>());

        /// <summary>Tanque da fonte e, colada nele, a bacia rasa onde os gatos bebem sem chegar perto da parte funda.</summary>
        static Transform[] Fountain(Transform praca, Vector3 c)
        {
            var root = Child(praca, "Fonte"); root.position = c;
            var falls = new[] { 45f, 135f, 225f, 315f }.Select(a => c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.18f).ToArray();
            Water(PracaModel("Fonte", root), "FonteAgua", new Vector2(1.385f, 1.385f), 0.75f, 0.92f, falls);
            Drum(root, "Fonte base", new Vector3(0f, 0.27f, 0f), new Vector3(3.26f, 0.27f, 3.26f));
            var bacia = Child(root, "Bacia dos gatos"); var fora = Quaternion.Euler(0f, BasinAt, 0f);
            bacia.SetPositionAndRotation(c + fora * Vector3.forward * BasinR + Vector3.up * 0.055f, fora);
            Water(PracaModel("Bacia", bacia), "BaciaAgua", new Vector2(0.569f, 0.397f), 0f, 0.55f, bacia.TransformPoint(new Vector3(0f, 0f, -0.015f)));
            Drum(bacia, "Fonte bacia", new Vector3(0f, 0.16f, 0f), new Vector3(1.34f, 0.16f, 0.94f));   // alto de proposito: gato e Izzy contornam em vez de pisar na agua
            return new[] { -1f, 1f }.Select(s =>
            {
                var sip = Child(bacia, "Beber"); sip.localPosition = new Vector3(s * 0.60f, 0.005f, 0.66f);
                sip.localRotation = Quaternion.LookRotation(new Vector3(-s * 0.505f, 0f, -0.863f));
                return sip;
            }).ToArray();
        }

        static Plaza PlazaLife(Vector3 c, Transform[] sips)
        {
            var root = new GameObject("Praca dos Gatos").transform; root.position = c;
            Cyl(root, "Piso dos abrigos", Mat("Caminho", "#D9C6A5"), new Vector3(0f, 0.026f, 5.3f), new Vector3(8.2f, 0.026f, 4.1f), true);
            var plaza = root.gameObject.AddComponent<Plaza>();
            plaza.sips = sips;
            plaza.way = Child(root, "Passagem"); plaza.way.localPosition = new Vector3(0f, 0.06f, 4.3f);

            plaza.shelters = ShelterPlaces.Select(p =>
            {
                var t = Child(root, "Abrigo"); t.localPosition = new Vector3(p.x, 0.05f, ShelterZ); t.localRotation = Quaternion.Euler(0f, 180f + p.yaw, 0f);
                var art = PracaModel("Casinha", t); t.gameObject.AddComponent<NightLight>();
                // paredes e fundo; a porta fica aberta. O teto e alto e fino: ninguem sobe nem entra por cima
                void Wall(string n, Vector3 at, Vector3 size) { var b = Child(t, n).gameObject.AddComponent<BoxCollider>(); b.center = at; b.size = size; }
                foreach (float s in new[] { -1f, 1f }) { Wall("Parede", new Vector3(s * 0.52f, 0.5f, 0f), new Vector3(0.08f, 1f, 1.1f)); Wall("Batente", new Vector3(s * 0.46f, 0.5f, 0.52f), new Vector3(0.18f, 1f, 0.06f)); }
                Wall("Parede", new Vector3(0f, 0.5f, -0.52f), new Vector3(1.1f, 1f, 0.08f)); Wall("Assoalho", new Vector3(0f, 0.04f, 0.03f), new Vector3(1.18f, 0.08f, 1.24f));
                var gate = Child(t, "Entrada").gameObject; gate.layer = 2; var g = gate.AddComponent<BoxCollider>(); g.center = new Vector3(0f, 0.75f, 0.5f); g.size = new Vector3(0.74f, 0.5f, 0.06f);   // segura a Izzy e gato de passagem; quem mora entra (Glide)
                var s_ = t.gameObject.AddComponent<Shelter>(); s_.id = p.id; s_.radius = 1.75f; s_.promptHeight = 1.45f;
                s_.bed = Child(t, "Dormir"); s_.bed.localPosition = new Vector3(0f, 0.14f, 0f); s_.door = Child(t, "Porta"); s_.door.localPosition = new Vector3(0f, 0.01f, 1.05f);
                s_.tied = art.GetComponentsInChildren<Transform>().First(x => x.name.StartsWith("Ocupado")).gameObject; s_.tied.SetActive(false);
                return s_;
            }).ToArray();

            var sides = new[] { -1f, 1f };
            plaza.bowls = sides.Select(s =>
            {
                var t = Child(root, "Comedouro"); t.localPosition = new Vector3(s * 2.75f, 0.055f, 4.0f);
                PracaModel("Comedouro", t);
                var stop = t.gameObject.AddComponent<BoxCollider>(); stop.center = new Vector3(0f, 0.14f, 0f); stop.size = new Vector3(0.5f, 0.28f, 0.4f);   // ninguem pisa na comida
                var b = t.gameObject.AddComponent<FoodBowl>(); b.id = s < 0f ? "pote_oeste" : "pote_leste"; b.radius = 1.15f; b.promptHeight = 0.7f;
                b.cat = Child(t, "Comer"); b.cat.localPosition = new Vector3(-s * 0.47f, 0f, 0f); b.cat.localRotation = Quaternion.Euler(0f, s * 90f, 0f);   // do lado da passagem: por fora o poste aperta o caminho
                return b;
            }).ToArray();
            plaza.naps = sides.Select(s =>
            {
                var t = Child(root, "Cama de gato"); t.localPosition = new Vector3(s * 3.4f, 0.05f, 5.2f); PracaModel("Cama", t);
                var lie = t.gameObject.AddComponent<BoxCollider>(); lie.center = new Vector3(0f, 0.045f, 0f); lie.size = new Vector3(0.95f, 0.09f, 0.74f);
                var nap = Child(t, "Dormir"); nap.localPosition = new Vector3(0f, 0.09f, 0f); nap.localRotation = Quaternion.Euler(0f, 180f - s * 65f, 0f);
                return nap;
            }).ToArray();

            var quadro = Child(root, "Quadro da praca"); quadro.localPosition = new Vector3(-4.0f, 0.03f, -1.75f); quadro.localRotation = Quaternion.Euler(0f, 172f, 0f);
            PracaModel("Quadro", quadro);
            var qb = quadro.gameObject.AddComponent<BoxCollider>(); qb.center = new Vector3(0f, 0.95f, 0f); qb.size = new Vector3(1.3f, 1.9f, 0.14f);
            var board = quadro.gameObject.AddComponent<PlazaBoard>(); board.radius = 1.5f; board.promptHeight = 2.3f;

            var placa = Sign(root, "Praça dos Gatos"); placa.transform.localPosition = new Vector3(0f, 1.72f, 6.95f); placa.transform.localScale = Vector3.one * 0.6f;
            foreach (float x in sides) Cyl(root, "Placa poste", Mat("Pole", "#4A4550"), new Vector3(x * 1.45f, 0.85f, 7.0f), new Vector3(0.07f, 0.85f, 0.07f));

            // Feira de sabado a noite
            var fair = Child(root, "Feira de adocao").gameObject.AddComponent<Fair>();
            var stage = Child(fair.transform, "Montagem"); fair.stage = stage.gameObject;
            var mesa = Child(stage, "Mesa"); mesa.localPosition = new Vector3(0f, 0.06f, -4.0f); mesa.localRotation = Quaternion.Euler(0f, 180f, 0f); PracaModel("Banca", mesa);
            var mb = mesa.gameObject.AddComponent<BoxCollider>(); mb.center = new Vector3(0f, 0.55f, 0f); mb.size = new Vector3(1.8f, 1.1f, 0.62f);
            PointLight(stage, "Luz da feira", "#FFC27A", new Vector3(0f, 1.5f, -4.3f), 1.3f, 4.5f);
            var faixa = Sign(stage, "Feira de adoção", "#C9574A"); faixa.transform.localPosition = new Vector3(0f, 1.5f, -3.72f); faixa.transform.localScale = Vector3.one * 0.36f;
            foreach (float x in sides) Cyl(stage, "Faixa poste", Mat("Pole", "#4A4550"), new Vector3(x * 0.96f, 0.72f, -3.68f), new Vector3(0.045f, 0.72f, 0.045f));
            Strings(stage, 0.62f, true);
            stage.gameObject.SetActive(false);
            return plaza;
        }
    }
}
