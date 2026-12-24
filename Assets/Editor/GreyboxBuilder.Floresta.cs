using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Os dois lugares de saida, crus: floresta (praia, trilha, arvores) e cidade (cais de pedra, uma rua). Sem itens nem viloes.
    // Os dois sao ilhas com o desembarque na costa sul: a camera do jogo olha pro norte, entao quem chega ja ve o lugar.
    public static partial class GreyboxBuilder
    {
        [MenuItem("Whiskers/Build Floresta")]
        public static void Floresta()
        {
            var map = Blank();
            var sun = Sun();
            Shape(Vector3.zero, 40f, 40f, 0f);
            pierStart = pierDir = Vector3.forward * 9999f;   // praia fechada: so se sai pela prancha
            var ground = Mat("Ground", "#94C47A");
            Island(ground);
            var (beach, dock) = South();

            // Trilha principal, que nasce na praia, e um desvio pro lado: da pra se perder um pouco e achar o caminho de volta
            var trail = new Via(1.3f, 1.5f, new(-0.6f, -37.4f), new(0.6f, -31f), new(1f, -18f), new(-4f, -8f), new(2f, 3f), new(-1f, 13f), new(5f, 23f));
            var fork = new Via(1f, 1.2f, new(-3f, -5f), new(-11f, -2f), new(-17f, 6f), new(-19f, 15f));
            streetVias = new[] { trail, fork };
            foreach (var (v, y) in new[] { (trail, 0.015f), (fork, 0.012f) })   // o chao da ilha, com terra no meio e grama entrando pelas bordas: nasce da areia sem emenda
            {
                Ribbon("Via Trilha", ground, v, -v.half - 0.7f, 0f, y, null, 0f, 1.25f, false, true);
                Ribbon("Via Trilha", ground, v, 0f, v.half + 0.7f, y, null, 1.25f, 0f, false, true);
            }

            var trunk = Mat("Trunk", "#8A6A4F");
            var leaf = Mat("Leaf", "#8DBF7A");
            var rnd = new System.Random(7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 end = trail.p[^1], nook = fork.p[^1];
            for (float x = -RX; x <= RX; x += 5.3f)
                for (float z = -RZ; z <= RZ; z += 5.3f)
                {
                    var p = new Vector3(x + R(-1.4f, 1.4f), 0f, z + R(-1.4f, 1.4f));
                    if (!InIsland(p, 7.5f) || (p - beach).magnitude < 10.5f) continue;   // a praia do desembarque fica aberta
                    bool rim = !InIsland(p, 13f);
                    if (trail.Dist(p) < 2.6f || fork.Dist(p) < 2.2f || !rim && ((p - end).magnitude < 6.5f || (p - nook).magnitude < 5.5f || rnd.NextDouble() < 0.25)) continue;   // clareiras
                    var made = rnd.NextDouble() < 0.12 && !rim && trail.Dist(p) > 3f && fork.Dist(p) > 3f ? Rock(p, R(0.7f, 1.3f), rnd.Next(1000), true) : Tree(p, trunk, leaf);
                    made.transform.SetParent(map, true);
                }
            foreach (var (x, z, size) in new[] { (-6.2f, 2.6f, 1.2f), (-7.1f, 1.9f, 0.7f), (7.4f, 3.4f, 1.5f), (8.6f, 2.8f, 0.8f) })   // pedras marcam a boca da praia
                Rock(beach + new Vector3(x, 0f, z), size, Hash(x, z), true).transform.SetParent(map, true);

            // desembarque: prancha apoiada num cavalete, barco amarrado em duas estacas na areia
            var at = beach - Vector3.forward * 3.6f;
            var ferry = Harbor(map, at, dock, new Ferry.Dock
            {
                plankEnd = new(-3.7f, 0.30f, 0.78f), ground = new(-4.1f, 0.25f, 0.78f), ashore = new(-7.2f, 0.25f, 0.4f),
                depart = SouthOut, arrive = SouthIn, shotOut = new(-7f, 3.2f, -5.5f), shotIn = new(10f, 4f, 6.5f),
            }, new(-4.4f, 0.72f, -3f), new(-4.4f, 0.72f, 3f));
            var cais = Child(ferry.transform, "Estacas"); cais.SetPositionAndRotation(at + Vector3.down * 0.25f, dock);
            foreach (float z in new[] { -3f, 3f }) { Post(cais, trunk, -4.4f, z, 0.95f, 0.1f, 0.09f); Coil(cais, Mat("Corda", "#D8C39A"), new Vector3(-4.4f, 0.72f, z), 0.115f); }
            foreach (float z in new[] { 0.46f, 1.1f }) Post(cais, trunk, -2.3f, z, 0.46f, 0.06f, 0.06f);
            Part(cais, "Travessa", trunk, new Vector3(-2.3f, 0.44f, 0.78f), new Vector3(0.1f, 0.08f, 0.86f), false);

            Place("Floresta", map, sun, ferry);
        }

        // Rotas de quem atraca no sul: vem do mar aberto, encosta de lado e fica com a proa pro leste.
        static readonly Vector3[] SouthOut = { Vector3.zero, new(0.5f, 0f, 2.5f), new(3f, 0f, 9f), new(10f, 0f, 18f), new(22f, 0f, 28f), new(40f, 0f, 38f) };
        static readonly Vector3[] SouthIn = { new(16f, 0f, -34f), new(8f, 0f, -20f), new(2f, 0f, -10f), new(0f, 0f, -4f), Vector3.zero };

        /// <summary>Ponto mais ao sul da costa e o giro do barco atracado ali (proa pro leste, terra a esquerda).</summary>
        static (Vector3 rim, Quaternion dock) South() => (Rim(-Mathf.PI / 2f), Quaternion.LookRotation(Vector3.right));

        /// <summary>O que todo lugar de saida tem: copias dos gatos que podem vir na caixa, a Izzy no desembarque, a hora e a camera.</summary>
        static void Place(string name, Transform map, Light sun, Ferry ferry)
        {
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.transform != map && go.GetComponent<Light>() == null) go.transform.SetParent(map, true);
            MarkStatic(map);

            var start = ferry.boat.TransformPoint(ferry.dock.ashore);
            foreach (var (cat, id, mat, hex) in new[] { ("Mel", "mel", "CatCalm", "#E39A4C"), ("Fumaça", "fumaca", "CatCurious", "#6E6E78") })
            {
                var c = Cat(cat, Mat(mat, hex, 0.012f, painted: false), start, id == "mel" ? StreetCat.Temperament.Calm : StreetCat.Temperament.Curious).GetComponent<StreetCat>();
                c.id = id; c.visitor = true;
            }
            new GameObject("Gatos devolvidos").AddComponent<HomeUpgrades>();

            var izzy = Player(start + Vector3.up * 0.02f, Mat("Izzy", "#F2EDE4", painted: false), Mat("Hair", "#8E2A2A", painted: false), ferry.boat.eulerAngles.y - 90f);
            new GameObject("GameTime").AddComponent<GameTime>().sun = sun;
            Eye(izzy.transform);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"Assets/Scenes/{name}.unity");
            TitleSceneBuilder.List();
            Debug.Log($"[Greybox] {name} crua salva");
        }

        static Transform Blank()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            treeShade.Clear(); grassHoles.Clear(); taken.Clear(); LoadBoxes();
            return new GameObject("Mapa").transform;
        }

        // Cidade crua: uma rua reta, a casa da Dona Cida (a mesma que ficava na ilha) e vizinhas fechadas. So pra testar viagem e entrega.
        [MenuItem("Whiskers/Build Cidade")]
        public static void Cidade()
        {
            const float half = 34f;
            var map = Blank();
            var sun = Sun();
            var pedra = Mat("PedraCais", "#A79FA0");
            Shape(Vector3.zero, 46f, 30f, QuayHalf);
            var (rim, dock) = South();
            pierStart = rim; pierDir = Vector3.back;
            Island(Mat("Ground", "#94C47A"), pedra);
            var ferry = Quay(map, rim, dock, pedra);
            var way = new Via(QuayHalf - 0.4f, QuayHalf, new(0f, rim.z + 2.4f), new(0f, -18f), new(0f, -11.9f));   // esplanada: do cais ate a rua, toda calcada
            Ribbon("Via Calcada", Mat("Calcada", "#E3D9C8"), way, -way.half, way.half, 0.012f, holes: false).transform.SetParent(map, true);
            var street = new Via(2.5f, 4f, new(-half, -8f), new(0f, -8f), new(half, -8f));
            streetVias = new[] { street };
            Ribbon("Via Rua", Mat("Road", "#B3ABA0"), street, -street.half, street.half, 0.01f, holes: false).transform.SetParent(map, true);
            foreach (int s in new[] { 1, -1 })
                Ribbon("Via Calcada", Mat("Calcada", "#E3D9C8"), street, s * (street.half + (s > 0 ? 0f : 1.5f)), s * (street.half + (s > 0 ? 1.5f : 0f)), 0.16f).transform.SetParent(map, true);

            var wood = Mat("FloorWood", "#C99B6D");
            Material Pick(string kind, string[] hex, int i) => Mat($"{kind}{i % hex.Length}", hex[i % hex.Length]);
            for (int i = 0; i < 5; i++)
            {
                bool hers = i == 3;
                string label = hers ? "Casa da Dona Cida" : null;
                int look = hers ? 1 : i + 2;
                var b = Building(label ?? "Casa", new Vector3(-20f + i * 10f, 0f, 3f), 0f, Pick("WallCasa", HouseWalls, look), Pick("RoofCasa", HouseRoofs, look), hers, Kind.Casa, label, null, wood);
                if (hers) { FurnishHome(b); DonaCida(b); }
                b.SetParent(map, true);
            }
            var trunk = Mat("Trunk", "#8A6A4F"); var leaf = Mat("Leaf", "#8DBF7A");
            // atras das casas, os predios altos: e uma cidade grande. Ali nao se anda
            string[] torre = { "#8E9DB5", "#B98A7E", "#A7A2BC", "#C2A583", "#7F9A98", "#A6838F", "#95A3AE" };
            for (int i = 0; i < 9; i++)
            {
                float w = 5.4f + Hash(i, 3f) % 3 * 0.8f, h = 11f + Hash(i, 9f) % 5 * 2f;
                var t = Child(map, "Predio"); t.position = new Vector3(-27f + i * 6.7f, 0f, 14.5f + i % 2 * 2.6f);
                Part(t, "Predio", Mat("Torre" + i % torre.Length, torre[i % torre.Length]), new Vector3(0f, h / 2f, 0f), new Vector3(w, h, 5f), false);
                Part(t, "Cornija", Mat("Caixilho", "#F4EEE2"), new Vector3(0f, h, 0f), new Vector3(w + 0.35f, 0.35f, 5.35f), false);
                int n = Mathf.FloorToInt(w / 1.35f);
                for (float y = 3.9f; y < h - 0.9f; y += 1.7f)
                    for (int k = 0; k < n; k++)
                        Part(t, "Janela", Mat((k * 7 + i * 3 + (int)y) % 4 == 0 ? "JanelaAcesa" : "MarVidro", (k * 7 + i * 3 + (int)y) % 4 == 0 ? "#F7D79A" : "#35566B"), new Vector3((k - (n - 1) / 2f) * 1.25f, y, -2.5f), new Vector3(0.66f, 0.95f, 0.08f), false);
            }
            foreach (var (c, size) in new[] { (new Vector3(0f, 2f, 8.2f), new Vector3(2f * half, 5f, 0.5f)), (new Vector3(-half, 2f, 0f), new Vector3(0.5f, 5f, 60f)), (new Vector3(half, 2f, 0f), new Vector3(0.5f, 5f, 60f)) })
            {
                var wall = new GameObject("Limite").AddComponent<BoxCollider>();
                wall.transform.SetParent(map, false); wall.transform.position = c; wall.size = size;
            }
            for (float x = -31f; x <= 31f; x += 6.2f)   // arvores de rua entre a calcada e a agua, longe da camera do desembarque
                if (Mathf.Abs(x) > 10f && InIsland(new Vector3(x, 0f, -15f), 4f)) Tree(new Vector3(x, 0f, -14.5f), trunk, leaf).transform.SetParent(map, true);
            Place("Cidade", map, sun, ferry);
        }

        // Cais de cidade grande: pedra talhada, escadaria larga, grade de ferro, cabecos, pneus na face e lampioes duplos.
        // Referencial do cais: z+ = mar, a partir da beira.
        const float QuayHalf = 9f;
        static Ferry Quay(Transform map, Vector3 rim, Quaternion dock, Material pedra)
        {
            const float top = 0.35f, back = -2.6f, front = 5.4f;
            Material ferro = Mat("Pole", "#4A4550"), borda = Mat("Calcada", "#E3D9C8"), pneu = Mat("Pneu", "#3B3740"), glow = MatUnlit("Glow", "#FFD58A");
            var q = Child(map, "Cais"); q.SetPositionAndRotation(rim, Quaternion.LookRotation(Vector3.back));
            Part(q, "Cais piso", pedra, new Vector3(0f, (top - 1.9f) / 2f, (back + front) / 2f), new Vector3(2f * QuayHalf, top + 1.9f, front - back));
            Part(q, "Degrau", pedra, new Vector3(0f, top / 4f - 0.1f, back - 0.25f), new Vector3(2f * QuayHalf, top / 2f + 0.2f, 0.5f));
            // lajes do piso, fiadas da face e a borda clara
            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 4; j++)
                {
                    int k = Hash(i, j);
                    Part(q, "Laje", Mat("LajeCais" + k % 3, new[] { "#B5ACAA", "#A89FA2", "#BDB3AC" }[k % 3]), new Vector3(-8f + i * 2f, top + 0.004f, back + 0.98f + j * 1.88f), new Vector3(1.95f, 0.02f, 1.83f), false);
                }
            Part(q, "Borda", borda, new Vector3(0f, top - 0.07f, front), new Vector3(2f * QuayHalf + 0.12f, 0.2f, 0.16f), false);
            foreach (float y in new[] { -0.05f, -0.4f }) Part(q, "Fiada", Mat("Embasamento", "#C2B19B"), new Vector3(0f, y, front + 0.01f), new Vector3(2f * QuayHalf, 0.03f, 0.03f), false);
            // o embarque fica em x = -0,78: a grade abre ali
            const float gapA = -1.6f, gapB = 0.1f, rz = front - 0.22f;
            void Rail(Vector3 a, Vector3 b)
            {
                var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.4f)); var turn = Quaternion.LookRotation(d);
                for (int i = 0; i <= n; i++) { var p = a + d * (i / (float)n); Cyl(q, "Grade", ferro, p + Vector3.up * 0.47f, new Vector3(0.07f, 0.47f, 0.07f)); Ball(q, "Pinha", ferro, p + Vector3.up * 0.98f, 0.12f); }
                foreach (float y in new[] { 0.9f, 0.5f, 0.16f }) Part(q, "Grade", ferro, (a + b) / 2f + Vector3.up * y, new Vector3(0.045f, 0.045f, d.magnitude), false).transform.localRotation = turn;
            }
            Rail(new Vector3(-QuayHalf + 0.15f, top, rz), new Vector3(gapA, top, rz)); Rail(new Vector3(gapB, top, rz), new Vector3(QuayHalf - 0.15f, top, rz));
            foreach (float s in new[] { -1f, 1f }) Rail(new Vector3(s * (QuayHalf - 0.15f), top, back + 0.3f), new Vector3(s * (QuayHalf - 0.15f), top, rz));
            void Stop(Vector3 c, Vector3 size) => Part(q, "Cais limite", pedra, c, size).GetComponent<Renderer>().enabled = false;
            Stop(new Vector3(0f, 1.4f, front - 0.1f), new Vector3(2f * QuayHalf, 2.6f, 0.2f));
            foreach (float s in new[] { -1f, 1f }) Stop(new Vector3(s * QuayHalf, 1.4f, (front - 1f) / 2f), new Vector3(0.2f, 2.6f, front + 1f));
            // pneus de defensa e cabecos de amarrar
            for (float x = -7.5f; x <= 7.6f; x += 3f)
            {
                var ring = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float a = i / 20f * Mathf.PI * 2f; ring.Add(new Vector3(x + Mathf.Cos(a) * 0.24f, -0.12f + Mathf.Sin(a) * 0.24f, front + 0.1f)); }
                Tube(q, "Pneu", pneu, ring, _ => 0.09f, 10);
            }
            foreach (float x in new[] { -3f, 3f })
            {
                Cyl(q, "Cabeco", ferro, new Vector3(x, top + 0.17f, front - 0.6f), new Vector3(0.26f, 0.17f, 0.26f), true);
                Cyl(q, "Cabeco", ferro, new Vector3(x, top + 0.36f, front - 0.6f), new Vector3(0.38f, 0.04f, 0.38f));
                Coil(q, Mat("Corda", "#D8C39A"), new Vector3(x, top + 0.2f, front - 0.6f), 0.15f);
            }
            // lampioes duplos, dos dois lados da escadaria
            foreach (float x in new[] { -5.4f, 5.4f })
            {
                var l = Child(q, "Lampiao duplo"); l.localPosition = new Vector3(x, top, 0.4f);
                Cyl(l, "Base", ferro, new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.12f, 0.42f), true); Cyl(l, "Haste", ferro, new Vector3(0f, 1.55f, 0f), new Vector3(0.11f, 1.45f, 0.11f), true);
                Part(l, "Braco", ferro, new Vector3(0f, 2.85f, 0f), new Vector3(1.15f, 0.07f, 0.07f), false); Ball(l, "Pinha", ferro, new Vector3(0f, 3.05f, 0f), 0.16f);
                var luz = Child(l, "Luzes"); luz.gameObject.AddComponent<NightLight>();
                foreach (float s in new[] { -0.5f, 0.5f })
                {
                    Ball(l, "Globo", Mat("LampadaFria", "#F3E6C4"), new Vector3(s, 3.08f, 0f), 0.34f); Cyl(l, "Copo", ferro, new Vector3(s, 2.92f, 0f), new Vector3(0.2f, 0.04f, 0.2f));
                    Ball(luz, "Brilho", glow, new Vector3(s, 3.08f, 0f), 0.36f).GetComponent<Renderer>().enabled = false;
                }
                PointLight(luz, "Luz", "#FFC978", new Vector3(0f, 3f, 0f), 2.6f, 8f).enabled = false;
            }
            return Harbor(map, rim + Vector3.back * (front + 1.35f), dock, new Ferry.Dock
            {
                plankEnd = new(-1.65f, 0.64f, 0.78f), ground = new(-2.0f, 0.60f, 0.78f), ashore = new(-6.4f, 0.60f, 0.4f),
                depart = SouthOut, arrive = SouthIn, shotOut = new(-5.6f, 3.0f, -5.5f), shotIn = new(10f, 4f, 6.5f),
            }, new(-1.8f, 0.80f, -3f), new(-1.8f, 0.80f, 3f));
        }
    }
}
