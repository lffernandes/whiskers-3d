using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // O que da pra escolher na casa e na praca (Decor). So cores da paleta e texturas que o projeto ja tinha.
    // level = gatos devolvidos ao tutor pra liberar (os mesmos da casa que evolui, HomeUpgrades).
    public static partial class GreyboxBuilder
    {
        static Decor.Option Opt(string name, int level, string hex, string tex = null, float scale = 0.5f, float strength = 0.7f, GameObject thing = null)
        {
            Texture2D T(string kind)
            {
                if (tex == null) return null;
                foreach (var dir in new[] { "Assets/Art/Textures/Painted/", "Assets/Art/Environment/Textures/" })
                    if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}{tex}_{kind}.png") is { } t) return t;
                throw new System.InvalidOperationException($"[Decor] textura {tex}_{kind} nao existe");
            }
            return new Decor.Option { name = name, level = level, color = HexColor(hex), detail = T("Detail"), normal = T("Normal"), scale = scale, strength = strength, thing = thing };
        }

        static void DecorSetup(Transform house, Vector3 plaza, float s)
        {
            var list = new List<Decor.Surface>();
            void Surface(string area, string id, string label, Transform root, string mat, params Decor.Option[] o) =>
                list.Add(new Decor.Surface { area = area, id = id, label = label, root = root, options = o, source = mat == null ? null : AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{mat}.mat") });

            // a primeira opcao de cada lista e a casa como ela nasce
            Surface("terreo", "sala_parede", "Paredes", house, "ParedeSala", Opt("Creme", 0, "#F3E4C6", "Reboco", 0.5f, 0.45f), Opt("Menta", 0, "#CFE3D2", "Reboco", 0.5f, 0.45f),
                Opt("Tijolinho", 1, "#F1D6D0", "Tijolo", 0.45f, 0.6f), Opt("Tábuas", 2, "#EFE4D0", "Madeira", 0.5f, 0.6f), Opt("Azul calmo", 3, "#B9CFE0", "Reboco", 0.5f, 0.45f));
            Surface("terreo", "sala_piso", "Piso", house, "FloorTerreo", Opt("Madeira mel", 0, "#BF8C5C", "Assoalho", 0.5f, 0.8f), Opt("Madeira clara", 0, "#D1B992", "Assoalho", 0.5f, 0.8f),
                Opt("Cerâmica", 1, "#B47C68", "Ceramica", 0.55f, 0.7f), Opt("Madeira café", 2, "#93684C", "Assoalho", 0.5f, 0.8f), Opt("Ladrilho verde", 3, "#7FA897", "Ceramica", 0.55f, 0.7f));
            Surface("terreo", "sala_tapete", "Tapete da sala", house, "TapeteSala", Opt("Terracota", 0, "#C05A43"), Opt("Verde folha", 0, "#5F9468"), Opt("Lilás", 1, "#B48FB5"), Opt("Azul mar", 2, "#7FA6C9"));
            Surface("terreo", "sala_sofa", "Sofá", house, "SofaCasa", Opt("Azul", 0, "#7FA6C9"), Opt("Rosa", 0, "#DE9AA6"), Opt("Verde", 1, "#8FB08A"), Opt("Mostarda", 2, "#DDA544"));
            var down = house.Find("Terreo");
            Surface("terreo", "sala_quadro", "Quadro", null, null, Opt("Paisagem", 0, "#6A9FD4", thing: Picture(down, 0)), Opt("Farol", 0, "#F2C89B", thing: Picture(down, 1)), Opt("Gatinho", 1, "#B9A3D6", thing: Picture(down, 2)));

            Surface("quarto", "quarto_parede", "Paredes", house, "ParedeQuarto", Opt("Rosa claro", 0, "#E9D3DA", "Reboco", 0.5f, 0.45f), Opt("Creme", 0, "#F3E4C6", "Reboco", 0.5f, 0.45f),
                Opt("Lavanda", 1, "#D3C6E4", "Reboco", 0.5f, 0.45f), Opt("Tábuas", 2, "#EFE3D3", "Madeira", 0.5f, 0.6f), Opt("Verde água", 3, "#C2DEDA", "Reboco", 0.5f, 0.45f));
            Surface("quarto", "quarto_piso", "Piso", house, "FloorQuarto", Opt("Madeira clara", 0, "#D1B992", "Assoalho", 0.5f, 0.8f), Opt("Madeira mel", 0, "#BC8656", "Assoalho", 0.5f, 0.8f), Opt("Madeira café", 2, "#93684C", "Assoalho", 0.5f, 0.8f));
            Surface("quarto", "quarto_colcha", "Colcha", house, "ColchaIzzy", Opt("Rosa antigo", 0, "#C9788A"), Opt("Azul", 0, "#7FA6C9"), Opt("Verde", 1, "#8FB08A"), Opt("Lilás", 2, "#A98BC0"));
            Surface("quarto", "quarto_tapete", "Tapete", house, "TapeteQuarto", Opt("Lilás", 0, "#B48FB5"), Opt("Menta", 0, "#9CC7B4"), Opt("Terracota", 1, "#C05A43"));

            var praca = GameObject.Find("Praca").transform;
            Surface("praca", "praca_piso", "Piso", praca, "Caminho", Opt("Pedra clara", 0, "#D9C6A5", "Caminho", 0.6f, 0.9f), Opt("Pedra rosada", 0, "#DDB9A6", "Caminho", 0.6f, 0.9f),
                Opt("Lajota", 1, "#CDBFAE", "Calcada", 0.45f, 0.8f), Opt("Paralelepípedo", 2, "#B9B4AE", "Paralelepipedo", 0.3f, 0.75f), Opt("Tijolo", 3, "#CF9C80", "Tijolo", 0.45f, 0.7f));
            Surface("praca", "praca_banco", "Bancos", praca, "Banco", Opt("Madeira", 0, "#A9714B"), Opt("Azul", 0, "#6A93B8"), Opt("Verde", 1, "#6F9C74"), Opt("Vermelho", 2, "#B9584C"));
            Surface("praca", "praca_fonte", "Fonte", praca, "PedraFonte", Opt("Pedra", 0, "#B8B2AA", "Reboco", 0.8f, 0.7f), Opt("Areia", 1, "#D8C3A0", "Reboco", 0.8f, 0.7f), Opt("Pátina", 2, "#8FB5A6", "Patina", 1.2f, 0.8f));
            var feira = Child(praca, "Enfeites da praca"); feira.position = plaza;
            Surface("praca", "praca_enfeite", "Enfeite", null, null, Opt("Nenhum", 0, "#FBF3E6"), Opt("Vasos", 0, "#C9746A", thing: Pots(feira, s)), Opt("Bandeirinhas", 1, "#EEA324", thing: Strings(feira, s, false)), Opt("Luzinhas", 2, "#FFD58A", thing: Strings(feira, s, true)));

            foreach (var x in list)
            {
                if (x.source == null && x.options.All(o => o.thing == null)) throw new System.InvalidOperationException($"[Decor] {x.id} sem material");
                for (int i = 0; i < x.options.Length; i++) if (x.options[i].thing != null) x.options[i].thing.SetActive(i == 0);
            }
            var decor = new GameObject("Decoracao").AddComponent<Decor>();
            decor.surfaces = list.ToArray();

            // bancadas: uma em cada lugar, e cada uma so muda o lugar dela
            Station(house, new Vector3(-2.15f, Ground2, 0.35f), "terreo", "Decorar o térreo");
            Station(house, new Vector3(-1.95f, Floor2, 1.35f), "quarto", "Decorar o quarto");
            var at = plaza + Quaternion.Euler(0f, 88f, 0f) * Vector3.forward * 6.6f * s;
            var banca = Child(praca, "Bancada da praca"); banca.SetPositionAndRotation(at, Quaternion.Euler(0f, 90f, 0f));
            Paints(banca, 0.55f);
            var st = Station(banca, new Vector3(0f, 0.06f, -0.45f), "praca", "Decorar a praça");
            st.radius = 1.3f;
        }

        static DecorStation Station(Transform p, Vector3 at, string area, string title)
        {
            var d = Place<DecorStation>(p, "Decorar " + area, at, 1.1f);
            d.area = area; d.title = title;
            return d;
        }

        // Mesinha com latas de tinta (praca e quarto). O z dela e o comprido.
        static void Paints(Transform t, float h)
        {
            Part(t, "Mesinha", Mat("CasaMadeiraClara", "#C99B6D"), new Vector3(0f, h, 0f), new Vector3(0.9f, 0.05f, 0.4f));
            foreach (float x in new[] { -0.38f, 0.38f }) Part(t, "Perna", Mat("CasaMadeira", "#A9714B"), new Vector3(x, h / 2, 0f), new Vector3(0.05f, h, 0.34f), false);
            string[] tintas = { "#EEA324", "#C9463D", "#8DBF7A", "#7FA6C9" };
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector3(-0.3f + i * 0.2f, h + 0.1f, i % 2 * 0.1f - 0.05f);
                Cyl(t, "Lata", Mat("Caixilho", "#F4EEE2"), c, new Vector3(0.15f, 0.075f, 0.15f));
                Cyl(t, "Tinta", Mat("Tinta" + i, tintas[i]), c + Vector3.up * 0.08f, new Vector3(0.125f, 0.008f, 0.125f));
            }
        }

        // Quadros da sala, formas chapadas: 0 paisagem, 1 farol, 2 gato.
        static GameObject Picture(Transform p, int kind)
        {
            var t = Child(p, "Quadro " + kind); t.localPosition = new Vector3(2.76f, 1.72f, -1.35f); t.localRotation = Quaternion.Euler(0f, 90f, 0f);   // -z dele = pra sala
            GameObject P(string mat, string hex, float x, float y, float w, float h, float z, float ang = 0f) => Tilt(Part(t, "Quadro", Mat(mat, hex), new Vector3(x, y, z), new Vector3(w, h, 0.01f), false), 0f, 0f, ang);
            GameObject O(string mat, string hex, float x, float y, float d, float z) => Tilt(Cyl(t, "Quadro", Mat(mat, hex), new Vector3(x, y, z), new Vector3(d, 0.005f, d)), 90f, 0f, 0f);
            Part(t, "Quadro", Mat("CasaMadeira", "#A9714B"), Vector3.zero, new Vector3(1f, 0.65f, 0.04f), false);
            P("QuadroFundo" + kind, new[] { "#9CC8E8", "#F2C89B", "#D9CDEB" }[kind], 0f, 0f, 0.9f, 0.55f, -0.022f);
            if (kind == 0) { P("QuadroMorro", "#8DBF7A", 0f, -0.16f, 0.9f, 0.23f, -0.03f); O("AlmofadaMostarda", "#EEA324", 0.2f, 0.1f, 0.15f, -0.03f); }
            else if (kind == 1)
            {
                P("QuadroMar", "#6A9FD4", 0f, -0.2f, 0.9f, 0.15f, -0.03f);
                P("Caixilho", "#F4EEE2", -0.12f, -0.02f, 0.13f, 0.32f, -0.036f); P("AlmofadaVinho", "#C9463D", -0.12f, 0f, 0.132f, 0.08f, -0.042f); P("AlmofadaVinho", "#C9463D", -0.12f, 0.17f, 0.17f, 0.06f, -0.042f);
                O("AlmofadaMostarda", "#EEA324", 0.24f, 0.08f, 0.16f, -0.03f);
            }
            else
            {
                O("QuadroGato", "#4A3F55", 0f, -0.05f, 0.32f, -0.036f);
                foreach (float x in new[] { -1f, 1f }) { P("QuadroGato", "#4A3F55", x * 0.095f, 0.09f, 0.11f, 0.11f, -0.034f, 45f + x * 12f); O("AlmofadaMostarda", "#EEA324", x * 0.065f, -0.03f, 0.05f, -0.044f); }
                P("AlmofadaVinho", "#C9463D", 0f, -0.09f, 0.03f, 0.022f, -0.046f);
            }
            return t.gameObject;
        }

        static GameObject Pots(Transform p, float s)
        {
            var t = Child(p, "Vasos");
            foreach (float a in new[] { 20f, 70f, 250f, 340f }) Plant(t, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 6.9f * s, 1.25f, true);
            return t.gameObject;
        }

        // Cordao de poste a poste em volta da praca: bandeirinhas de pano ou luzinhas que acendem a noite.
        static GameObject Strings(Transform p, float s, bool lights)
        {
            var t = Child(p, lights ? "Luzinhas" : "Bandeirinhas");
            if (lights) t.gameObject.AddComponent<NightLight>();
            var fio = Mat("FioVermelho", "#C23A33", painted: false);
            string[] pano = { "#EEA324", "#C9463D", "#8DBF7A", "#7FA6C9", "#F4EEE2" };
            for (int side = 0; side < 4; side++)
            {
                Vector3 P(float k)
                {
                    Vector3 A(int i) => Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 7f * s;
                    return Vector3.Lerp(A(side), A(side + 1), k) + Vector3.up * (2.95f - Mathf.Sin(k * Mathf.PI) * 0.45f);
                }
                for (int i = 0; i < 10; i++)
                {
                    Vector3 a = P(i / 10f), b = P((i + 1) / 10f), mid = (a + b) / 2f;
                    var rot = Quaternion.LookRotation(b - a);
                    Part(t, "Fio", fio, mid, new Vector3(0.018f, 0.018f, (b - a).magnitude), false).transform.localRotation = rot;
                    if (lights)
                    {
                        Ball(t, "Lampadinha", Mat("LampadaApagada", "#E9DDC0"), mid - Vector3.up * 0.07f, 0.11f);
                        Ball(t, "Brilho", MatUnlit("Glow", "#FFD58A"), mid - Vector3.up * 0.07f, 0.125f).GetComponent<Renderer>().enabled = false;
                    }
                    else Part(t, "Bandeirinha", Mat("Pano" + i % 5, pano[i % 5]), mid - Vector3.up * 0.13f, new Vector3(0.02f, 0.22f, 0.2f), false).transform.localRotation = rot;
                }
            }
            return t.gameObject;
        }
    }
}
