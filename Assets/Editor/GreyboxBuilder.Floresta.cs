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
            Shape(Vector3.zero, 40f, 40f, PierHalf + 0.1f);
            var ground = Mat("Ground", "#94C47A");
            var (beach, dock) = South();
            pierStart = beach; pierDir = Vector3.back;
            Island(ground);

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

            Wildlife(map, null, (24f, -8f, 13f, 8f, 5.4f, false), (40f, 12f, 18f, 11f, 6f, false));
            Cover(new Rect(-RX, -RZ, 2f * RX, 2f * RZ), (x, z) =>
            {
                var p = new Vector3(x, 0f, z); float d = Mathf.Min(trail.Dist(p) - trail.half, fork.Dist(p) - fork.half) - 0.5f;
                return !InIsland(p, 6.5f) || (p - beach).magnitude < 8f || d < 0f ? -1f : d;
            }, true);
            // bruma fria entre as arvores, em tres alturas, sempre fora da trilha
            var mist = new List<Vector3>();
            for (int i = 0; i < 900; i++)
            {
                var p = new Vector3(R(-RX, RX), 0.3f + 0.35f * (i % 3), R(-RZ, RZ));
                if (InIsland(p, 9f) && trail.Dist(p) > 4.5f && fork.Dist(p) > 4f && (p - beach).magnitude > 13f) mist.Add(p);
            }
            Mist(map, "BrumaMata", mist, "#C6CBEA", (0.2f, 0.12f, 0.24f), new Vector2(5f, 9f), 60f);
            Place("Floresta", map, sun, ForestPier(map, beach, dock, trunk), () => ForestAtlas(end, nook));
        }

        // Pier da floresta: curto e baixo, saindo da ponta da praia. A mesma carpintaria do pier da ilha, sem guarda-corpo nem luz.
        static Ferry ForestPier(Transform map, Vector3 beach, Quaternion dock, Material trunk)
        {
            const float len = 5f, half = PierHalf;
            var root = Child(map, "Pier da floresta"); root.SetPositionAndRotation(beach, Quaternion.LookRotation(Vector3.back));
            var Y = Boardwalk(root, len, half, -2.2f, 4.4f, PierTop);
            BoardwalkEdges(root, len, half, 0f);
            const float X = half + PostOut;
            foreach (float z in new[] { 0.6f, 2.7f, len - 0.2f })
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Post(root, trunk, s * X, z, Y(z) + 0.12f, PostR, PostR);
                    if (z > 1f) { Part(root, "Mao francesa", trunk, new Vector3(s * (X - 0.36f), Y(z) - 0.52f, z), new Vector3(0.08f, 0.62f, 0.09f), false).transform.localRotation = Quaternion.Euler(0f, 0f, s * 45f); StakeFoam(root, s * X, z); }
                }
                Part(root, "Travessa", trunk, new Vector3(0f, Y(z) - 0.27f, z), new Vector3(2f * (X - PostR), 0.14f, 0.14f), false);
            }
            // o barco encosta de lado na ponta, com a proa pro leste; popa e proa amarram em duas estacas proprias
            var at = beach + Vector3.back * (len + OffDeck) + Vector3.left * 0.55f;
            Berth(root, at, dock, -0.65f, 1.75f, Mat("PisoPier", "#B88A5C"), trunk, -0.4f, 1.6f);
            var stakes = Child(root, "Estacas de amarrar"); stakes.SetPositionAndRotation(at + dock * new Vector3(-OffDeck + PostOut, 0f, 0f), dock);
            foreach (float z in new[] { -3f, 3f }) { Post(stakes, trunk, 0f, z, PierTop + 0.2f, 0.12f, 0.11f); Coil(stakes, Mat("Corda", "#D8C39A"), new Vector3(0f, PierTop - 0.05f, z), 0.135f); StakeFoam(stakes, 0f, z); }
            return Harbor(map, at, dock, new Ferry.Dock
            {
                ground = new(-1.95f, 0.85f, 0.78f), ashore = new(-3.4f, 0.85f, 0.55f),
                depart = SouthOut, arrive = SouthIn, shotOut = new(-7f, 3.6f, -5.5f), shotIn = new(9f, 4f, 7.5f),
            }, new(-OffDeck + PostOut, PierTop - 0.05f + Sink, -3f), new(-OffDeck + PostOut, PierTop - 0.05f + Sink, 3f));
        }

        // Rotas de quem atraca no sul: vem do mar aberto, encosta de lado e fica com a proa pro leste.
        static readonly Vector3[] SouthOut = { Vector3.zero, new(0.2f, 0f, 3f), new(1.7f, 0f, 7.5f), new(6.5f, 0f, 12.6f), new(14f, 0f, 16f), new(26f, 0f, 19f), new(50f, 0f, 22f), new(95f, 0f, 23f) };
        static readonly Vector3[] SouthIn = { new(9f, 0f, -20f), new(4.4f, 0f, -13f), new(1.3f, 0f, -7f), new(0.15f, 0f, -3f), Vector3.zero };

        /// <summary>Ponto mais ao sul da costa e o giro do barco atracado ali (proa pro leste, terra a esquerda).</summary>
        static (Vector3 rim, Quaternion dock) South() => (Rim(-Mathf.PI / 2f), Quaternion.LookRotation(Vector3.right));

        /// <summary>O que todo lugar de saida tem: copias dos gatos que podem vir na caixa, a Izzy no desembarque, a hora e a camera.</summary>
        static void Place(string name, Transform map, Light sun, Ferry ferry, System.Action atlas)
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
            Pollen(izzy.transform);
            if (name == "Floresta") Object.FindAnyObjectByType<Look>().haze = 1f;   // fria e lilas; as medidas ficam no Look
            atlas();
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
            var way = new Via(QuayHalf - 0.4f, QuayHalf, new(0f, rim.z + 3.2f), new(0f, -18f), new(0f, -11.9f));   // esplanada: do cais ate a rua, toda calcada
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
                if (i == 1)   // o veterinario da regiao: quem adoece ou se machuca feio vem de barco pra ca
                {
                    var v = Building("Veterinario", new Vector3(-10f, 0f, 3f), 0f, Mat("WallVet", "#E4EEF4"), Mat("RoofVet", "#5E7F9E"), true, Kind.Loja, "Veterinário", "#7FA6C9", Mat("FloorTile", "#E9E4D8"));
                    FurnishVet(v); v.SetParent(map, true); continue;
                }
                string label = hers ? "Casa da Dona Cida" : null;
                int look = hers ? 1 : i + 2;
                var b = Building(label ?? "Casa", new Vector3(-20f + i * 10f, 0f, 3f), 0f, Pick("WallCasa", HouseWalls, look), Pick("RoofCasa", HouseRoofs, look), hers, Kind.Casa, label, null, wood);
                if (hers) { FurnishHome(b); DonaCida(b); }
                b.SetParent(map, true);
            }
            foreach (float x in new[] { -10f, 10f })   // caminho de pedra ate as duas portas que abrem
            {
                var path = new Via(x < 0f ? 1.3f : 0.7f, 1f, new(x, -4.3f), new(x, -2f), new(x, 0.6f));
                Ribbon("Via Caminho", Mat("Caminho", "#D9C6A5"), path, -path.half, path.half, 0.035f, _ => false, holes: false).transform.SetParent(map, true);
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
            Wildlife(map, null, (24f, -8f, 13f, 8f, 5.4f, false), (40f, 12f, 18f, 11f, 6f, false));
            Place("Cidade", map, sun, ferry, CityAtlas);
        }

        // Cais de cidade grande: plataforma larga sobre pilares, viga de coroamento, rampa entre duas escadarias com corrimao,
        // grade de ferro, cabecos, defensas, escada de marinheiro e lampioes duplos. Tudo fixo.
        // Referencial do cais: z+ = mar, a partir da beira da ilha.
        const float QuayHalf = 9f;
        static Ferry Quay(Transform map, Vector3 rim, Quaternion dock, Material pedra)
        {
            const float top = PierTop, back = -2.6f, front = 5.4f, run = 3.4f, wide = 2.3f;   // rampa: comprimento e meia largura
            Material ferro = Mat("Pole", "#4A4550"), borda = Mat("Calcada", "#E3D9C8"), pneu = Mat("Pneu", "#3B3740"), glow = MatUnlit("Glow", "#FFD58A"), corda = Mat("Corda", "#D8C39A");
            var q = Child(map, "Cais"); q.SetPositionAndRotation(rim, Quaternion.LookRotation(Vector3.back));
            Part(q, "Cais piso", pedra, new Vector3(0f, (top - 1.9f) / 2f, (back + front) / 2f), new Vector3(2f * QuayHalf, top + 1.9f, front - back));
            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 4; j++)
                {
                    int k = Hash(i, j);
                    Part(q, "Laje", Mat("LajeCais" + k % 3, new[] { "#B5ACAA", "#A89FA2", "#BDB3AC" }[k % 3]), new Vector3(-8f + i * 2f, top + 0.004f, back + 0.98f + j * 1.88f), new Vector3(1.95f, 0.02f, 1.83f), false);
                }
            // face pro mar: pilares ate o fundo e a viga que amarra todos por cima
            Part(q, "Viga de coroamento", borda, new Vector3(0f, top - 0.14f, front + 0.05f), new Vector3(2f * QuayHalf + 0.14f, 0.3f, 0.3f), false);
            foreach (float x in new[] { -8.2f, -5.4f, -2.6f, 2.6f, 5.4f, 8.2f })
            {
                Part(q, "Pilar", Mat("Embasamento", "#C2B19B"), new Vector3(x, -0.75f, front + 0.12f), new Vector3(0.6f, 2f, 0.36f), false);
                if (Mathf.Abs(x) < 5f) continue;   // ali quem apara o barco sao as defensas
                var ring = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float a = i / 20f * Mathf.PI * 2f; ring.Add(new Vector3(x + Mathf.Cos(a) * 0.22f, 0.02f + Mathf.Sin(a) * 0.22f, front + 0.38f)); }
                Tube(q, "Pneu", pneu, ring, _ => 0.085f, 10);
                Cyl(q, "Corrente", ferro, new Vector3(x, 0.4f, front + 0.33f), new Vector3(0.03f, 0.14f, 0.03f));
            }
            Ladder(q, new Vector3(4f, 0f, front + 0.12f), Vector3.forward, top);
            // pra cidade: rampa no meio e degraus dos dois lados, ate a calcada
            var way = new Vector3(0f, -top, -run);
            Part(q, "Rampa", pedra, new Vector3(0f, top / 2f, back - run / 2f) - Vector3.Cross(way, Vector3.left).normalized * 0.15f, new Vector3(2f * wide, 0.3f, way.magnitude), true).transform.localRotation = Quaternion.LookRotation(way);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 1; i <= 2; i++) Part(q, "Degrau", i % 2 == 0 ? borda : pedra, new Vector3(s * (wide + QuayHalf) / 2f, (top - 0.2f * i - 0.6f) / 2f, back - 0.45f * i + 0.225f), new Vector3(QuayHalf - wide, top - 0.2f * i + 0.6f, 0.45f));
                Part(q, "Guia da rampa", borda, new Vector3(s * (wide + 0.02f), top / 2f - 0.03f, back - run / 2f), new Vector3(0.16f, 0.32f, way.magnitude), false).transform.localRotation = Quaternion.LookRotation(way);
            }
            void Rail(Vector3 a, Vector3 b)
            {
                var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.4f)); var turn = Quaternion.LookRotation(d);
                for (int i = 0; i <= n; i++) { var p = a + d * (i / (float)n); Cyl(q, "Grade", ferro, p + Vector3.up * 0.47f, new Vector3(0.07f, 0.47f, 0.07f)); Ball(q, "Pinha", ferro, p + Vector3.up * 0.98f, 0.12f); }
                foreach (float y in new[] { 0.9f, 0.5f, 0.16f }) Part(q, "Grade", ferro, (a + b) / 2f + Vector3.up * y, new Vector3(0.045f, 0.045f, d.magnitude), false).transform.localRotation = turn;
            }
            void Stop(Vector3 c, Vector3 size) => Part(q, "Cais limite", pedra, c, size).GetComponent<Renderer>().enabled = false;
            // o embarque fica em x = -0,78: a grade abre ali. Os cabecos ficam do lado de fora dela, na beira: a corda nao cruza a grade
            const float gapA = -1.6f, gapB = 0.1f, rz = front - 0.75f, side = QuayHalf - 0.15f;
            foreach (var (a, b) in new[] { (-side, gapA), (gapB, side) })
            {
                Rail(new Vector3(a, top, rz), new Vector3(b, top, rz));
                Stop(new Vector3((a + b) / 2f, 1.6f, rz), new Vector3(b - a, 2.4f, 0.2f));
            }
            foreach (float x in new[] { gapA, gapB }) Stop(new Vector3(x, 1.6f, (rz + front) / 2f), new Vector3(0.1f, 2.4f, front - rz));
            Stop(new Vector3((gapA + gapB) / 2f, 1.6f, front - 0.02f), new Vector3(gapB - gapA, 2.4f, 0.1f));
            foreach (float s in new[] { -1f, 1f })
            {
                Rail(new Vector3(s * side, top, back + 0.1f), new Vector3(s * side, top, rz));
                Rail(new Vector3(s * wide, 0f, back - run + 0.1f), new Vector3(s * wide, top, back));
                Stop(new Vector3(s * QuayHalf, 1.6f, (front - 1f) / 2f), new Vector3(0.2f, 2.4f, front + 1f));
                Stop(new Vector3(s * wide, 0.9f, back - run / 2f), new Vector3(0.12f, 2f, run));
            }
            foreach (float x in new[] { -3f, 3f })
            {
                Cyl(q, "Cabeco", ferro, new Vector3(x, top + 0.17f, front - 0.3f), new Vector3(0.26f, 0.17f, 0.26f), true);
                Cyl(q, "Cabeco", ferro, new Vector3(x, top + 0.36f, front - 0.3f), new Vector3(0.38f, 0.04f, 0.38f));
                Coil(q, corda, new Vector3(x, top + 0.2f, front - 0.3f), 0.15f);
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
            var at = rim + Vector3.back * (front + OffDeck);
            Berth(q, at, dock, -2.6f, 2.6f, ferro, Mat("Trunk", "#8A6A4F"), -1.7f, -0.35f, 1.75f);
            return Harbor(map, at, dock, new Ferry.Dock
            {
                ground = new(-1.95f, 0.85f, 0.78f), ashore = new(-3.7f, 0.85f, 0.7f),
                depart = SouthOut, arrive = SouthIn, shotOut = new(-6.2f, 3.6f, -5.5f), shotIn = new(9f, 4f, 7.5f),
            }, new(-OffDeck - 0.3f, top + 0.2f + Sink, -3f), new(-OffDeck - 0.3f, top + 0.2f + Sink, 3f));
        }
    }
}
