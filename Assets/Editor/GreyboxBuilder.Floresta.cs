using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Os dois lugares de saida, crus, so pra testar a navegacao: floresta (chao, trilha, arvores) e cidade. Sem itens nem viloes.
    public static partial class GreyboxBuilder
    {
        const float Wood = 32f;   // meia largura do espaco onde ela anda

        [MenuItem("Whiskers/Build Floresta")]
        public static void Floresta()
        {
            var map = Blank(90f);
            var sun = Sun();

            // Trilha principal e um desvio pro lado: da pra se perder um pouco e achar o caminho de volta
            var trail = new Via(1.3f, 1.5f, new(0f, -27f), new(1f, -18f), new(-4f, -8f), new(2f, 3f), new(-1f, 13f), new(5f, 23f));
            var fork = new Via(1f, 1.2f, new(-3f, -5f), new(-11f, -2f), new(-17f, 6f), new(-19f, 15f));
            streetVias = new[] { trail, fork };
            var dirt = Mat("Trilha", "#C49A6C");
            Ribbon("Via Trilha", dirt, trail, -trail.half, trail.half, 0.015f, holes: false).transform.SetParent(map, true);
            Ribbon("Via Desvio", dirt, fork, -fork.half, fork.half, 0.012f, holes: false).transform.SetParent(map, true);

            var trunk = Mat("Trunk", "#8A6A4F");
            var leaf = Mat("Leaf", "#8DBF7A");
            var rnd = new System.Random(7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 end = trail.p[^1], nook = fork.p[^1], start = trail.p[0];
            for (float x = -Wood - 6f; x <= Wood + 6f; x += 6.4f)
                for (float z = -Wood - 6f; z <= Wood + 6f; z += 6.4f)
                {
                    var p = new Vector3(x + R(-1.7f, 1.7f), 0f, z + R(-1.7f, 1.7f));
                    bool rim = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > Wood - 1f;
                    if (!rim && ((p - end).magnitude < 6.5f || (p - nook).magnitude < 5.5f || (p - start).magnitude < 4.5f || rnd.NextDouble() < 0.25)) continue;   // clareiras
                    var made = rnd.NextDouble() < 0.12 && !rim && trail.Dist(p) > 3f && fork.Dist(p) > 3f ? Rock(p, R(0.7f, 1.3f), rnd.Next(1000), true) : Tree(p, trunk, leaf);
                    made.transform.SetParent(map, true);
                }

            Place("Floresta", map, sun, start, Wood);
        }

        /// <summary>O que todo lugar de saida tem: borda, placa de viagem, copias dos gatos que podem vir na caixa, a Izzy, a hora e a camera.</summary>
        static void Place(string name, Transform map, Light sun, Vector3 start, float half)
        {
            foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var wall = new GameObject("Limite").AddComponent<BoxCollider>();
                wall.transform.SetParent(map, false); wall.transform.position = side * half + Vector3.up * 2f;
                wall.size = side.x != 0f ? new Vector3(1f, 6f, 2f * half) : new Vector3(2f * half, 6f, 1f);
            }

            var post = new GameObject("Placa de viagem").transform;
            post.SetParent(map, false); post.position = start + new Vector3(2.4f, 0f, 0.6f);
            Part(post, "Haste", Mat("Trunk", "#8A6A4F"), new Vector3(0f, 0.7f, 0f), new Vector3(0.14f, 1.4f, 0.14f));
            Part(post, "Tabua", Mat("Placa", "#FBF3E6"), new Vector3(0f, 1.25f, -0.1f), new Vector3(1f, 0.45f, 0.08f), false);
            var board = post.gameObject.AddComponent<Laptop>();
            board.radius = 2.4f; board.promptHeight = 1.8f;
            MarkStatic(map);

            foreach (var (cat, id, mat, hex) in new[] { ("Mel", "mel", "CatCalm", "#E39A4C"), ("Fumaça", "fumaca", "CatCurious", "#6E6E78") })
            {
                var c = Cat(cat, Mat(mat, hex, 0.012f, painted: false), start, id == "mel" ? StreetCat.Temperament.Calm : StreetCat.Temperament.Curious).GetComponent<StreetCat>();
                c.id = id; c.visitor = true;
            }
            new GameObject("Gatos devolvidos").AddComponent<HomeUpgrades>();

            var izzy = Player(start + new Vector3(0f, 0.05f, 2f), Mat("Izzy", "#F2EDE4", painted: false), Mat("Hair", "#8E2A2A", painted: false));
            new GameObject("GameTime").AddComponent<GameTime>().sun = sun;
            Eye(izzy.transform);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), $"Assets/Scenes/{name}.unity");
            TitleSceneBuilder.List();
            Debug.Log($"[Greybox] {name} crua salva");
        }

        static Transform Blank(float far)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            treeShade.Clear(); grassHoles.Clear(); taken.Clear(); LoadBoxes();
            var map = new GameObject("Mapa").transform;
            // chao passa muito da borda: a neblina e as arvores escondem o fim
            var ground = MeshObject("Ground", Mat("Ground", "#94C47A"),
                new() { new(-far, 0f, -far), new(far, 0f, -far), new(-far, 0f, far), new(far, 0f, far) }, new() { 0, 2, 1, 1, 2, 3 }, new() { default, default, default, default });
            ground.AddComponent<MeshCollider>().sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
            ground.transform.SetParent(map, true);
            return map;
        }

        // Cidade crua: uma rua reta, a casa da Dona Cida (a mesma que ficava na ilha) e vizinhas fechadas. So pra testar viagem e entrega.
        [MenuItem("Whiskers/Build Cidade")]
        public static void Cidade()
        {
            const float half = 26f;
            var map = Blank(90f);
            var sun = Sun();
            var street = new Via(2.5f, 4f, new(-half - 14f, -8f), new(0f, -8f), new(half + 14f, -8f));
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
            for (float x = -half - 8f; x <= half + 8f; x += 7f)
                foreach (float z in new[] { 14f, 21f, -20f, -27f }) Tree(new Vector3(x + z % 3f, 0f, z), trunk, leaf).transform.SetParent(map, true);
            Place("Cidade", map, sun, new Vector3(-18f, 0f, -14.5f), half);
        }
    }
}
