using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Mapa da cidade: bairro residencial na rua da Izzy, avenida descendo pro centro comercial,
    // rua do comercio com lojas e uma praca. So alguns lugares tem interior (Interior.cs).
    //
    //   z  +6  casas (portas pro sul)      ... Izzy -13.5 ... Dona Cida 13.5 ...
    //   z  -2  Rua residencial  ==========================================
    //   z -10  casas (portas pro norte)    ... vizinho -22.5 ...   | avenida x=22
    //   z -25  lojas (portas pro sul)      Mercado, Veterinario, Pet Shop
    //   z -32  Rua do comercio  ==========================================
    //   z -39  lojas (portas pro norte)    ... [ praca x -9..9 ] Cafe 13.5 ...
    public static partial class GreyboxBuilder
    {
        enum Kind { Casa, Loja, Cafe }

        const float W = 6f, D = 5f, H = 3f, T = 0.2f, DoorW = 1.5f, DoorH = 2.3f;

        static readonly string[] HouseWalls = { "#E8C3A0", "#C9B2D6", "#A9C7A4", "#E6B8A2", "#BFD3E0", "#F0D9A8", "#D9A68C" };
        static readonly string[] HouseRoofs = { "#8E5A6E", "#5E8F9E", "#9C7A4E", "#B5654A", "#7A8F5E" };

        static void Town(Material ground, Material road, Material wall, Material roof, Material leaf, Material trunk)
        {
            var before = new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            Box("Ground", ground, new Vector3(0f, -0.5f, -8f), new Vector3(92f, 1f, 84f));
            Box("Rua residencial", road, new Vector3(0f, 0.01f, -2f), new Vector3(92f, 0.02f, 5f));
            Box("Rua do comercio", road, new Vector3(0f, 0.01f, -32f), new Vector3(92f, 0.02f, 5f));
            Box("Avenida", Mat("RoadAv", "#B3ABA0"), new Vector3(22f, 0.012f, -17f), new Vector3(5f, 0.02f, 25f));
            // Calcadas com meio-fio (so visual: o chao embaixo ja tem colisao). A avenida corta as calcadas do meio.
            var calcada = Mat("Calcada", "#E3D9C8");
            void Walk(float x0, float x1, float z0, float z1) =>
                Flat("Calcada", calcada, new Vector3((x0 + x1) / 2, 0.06f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.12f, z1 - z0));
            Walk(-46f, 46f, 0.5f, 2f);
            Walk(-46f, 19.5f, -6f, -4.5f); Walk(24.5f, 46f, -6f, -4.5f);
            Walk(-46f, 19.5f, -29.5f, -27.5f); Walk(24.5f, 46f, -29.5f, -27.5f);
            Walk(-46f, 46f, -36.5f, -34.5f);
            Walk(18f, 19.5f, -27.5f, -6f); Walk(24.5f, 26f, -27.5f, -6f);
            // limites invisiveis do mapa
            foreach (var (c, s) in new[] { (new Vector3(-46f, 1.5f, -8f), new Vector3(1f, 3f, 84f)), (new Vector3(46f, 1.5f, -8f), new Vector3(1f, 3f, 84f)),
                                           (new Vector3(0f, 1.5f, 34f), new Vector3(92f, 3f, 1f)), (new Vector3(0f, 1.5f, -50f), new Vector3(92f, 3f, 1f)) })
                Box("Limite", ground, c, s).GetComponent<Renderer>().enabled = false;

            var wood = Mat("FloorWood", "#C99B6D");
            int h = 0;
            Transform House(float x, float z, bool north, bool enterable = false, string label = null)
            {
                int i = h++;
                var t = Building(label ?? "Casa", new Vector3(x, 0f, z), north, Mat($"WallCasa{i % HouseWalls.Length}", HouseWalls[i % HouseWalls.Length]),
                                 Mat($"RoofCasa{i % HouseRoofs.Length}", HouseRoofs[i % HouseRoofs.Length]), enterable, Kind.Casa, label, null, wood);
                if (enterable) FurnishHome(t);
                return t;
            }

            // Bairro residencial (rua da Izzy)
            foreach (float x in new[] { -31.5f, -22.5f, -4.5f, 4.5f, 22.5f, 31.5f }) House(x, 6f, false);
            Building("Casa da Izzy", new Vector3(-13.5f, 0f, 6f), false, wall, roof, false, Kind.Casa);
            House(13.5f, 6f, false, true, "Casa da Dona Cida");
            foreach (float x in new[] { -31.5f, -13.5f, -4.5f, 4.5f, 13.5f, 31.5f }) House(x, -10f, true);
            House(-22.5f, -10f, true, true, "Casa do vizinho");

            // Centro comercial: lado norte da rua do comercio (portas pro sul)
            Building("Padaria", new Vector3(-31.5f, 0f, -25f), false, Mat("WallPadaria", "#F2D3A2"), roof, false, Kind.Loja, "Padaria", "#D98C6A");
            Building("Farmacia", new Vector3(-22.5f, 0f, -25f), false, Mat("WallFarmacia", "#DCEBE4"), Mat("RoofFarmacia", "#6FA88F"), false, Kind.Loja, "Farmácia", "#6FA88F");
            FurnishMercado(Building("Mercado", new Vector3(-13.5f, 0f, -25f), false, Mat("WallMercado", "#E9C99A"), roof, true, Kind.Loja, "Mercado", "#6FA86A", Mat("FloorTile", "#E9E4D8")));
            Building("Floricultura", new Vector3(-4.5f, 0f, -25f), false, Mat("WallFlores", "#F3C6D3"), Mat("RoofFlores", "#9C6A8A"), false, Kind.Loja, "Flores", "#E58FB0");
            FurnishVet(Building("Veterinario", new Vector3(4.5f, 0f, -25f), false, Mat("WallVet", "#E4EEF4"), Mat("RoofVet", "#5E7F9E"), true, Kind.Loja, "Veterinário", "#7FA6C9", Mat("FloorTile", "#E9E4D8")));
            FurnishPetShop(Building("Pet Shop", new Vector3(13.5f, 0f, -25f), false, Mat("WallPetShop", "#A8D1C8"), Mat("RoofPetShop", "#5E8F9E"), true, Kind.Loja, "Pet Shop", "#5B8FC9", wood));
            Building("Papelaria", new Vector3(31.5f, 0f, -25f), false, Mat("WallPapelaria", "#F0E2B6"), roof, false, Kind.Loja, "Papelaria", "#E0B44C");

            // Lado sul da rua do comercio (portas pro norte) com a praca no meio
            Building("Livraria", new Vector3(-31.5f, 0f, -39f), true, Mat("WallLivraria", "#C9B2D6"), Mat("RoofLivraria", "#6E5A8E"), false, Kind.Loja, "Livraria", "#8E6AB5");
            Building("Lavanderia", new Vector3(-22.5f, 0f, -39f), true, Mat("WallLavanderia", "#CFE3F0"), Mat("RoofLavanderia", "#5E8F9E"), false, Kind.Loja, "Lavanderia", "#7FB6D9");
            Building("Sorveteria", new Vector3(-13.5f, 0f, -39f), true, Mat("WallSorvete", "#FBE0E6"), Mat("RoofSorvete", "#D97A93"), false, Kind.Loja, "Sorvetes", "#F2A5C0");
            FurnishCafe(Building("Cafe", new Vector3(13.5f, 0f, -39f), true, Mat("WallCafe", "#E6C9A8"), Mat("RoofCafe", "#7A5440"), true, Kind.Cafe, "Café", "#A86F4C", wood));
            Building("Loja de roupas", new Vector3(22.5f, 0f, -39f), true, Mat("WallRoupas", "#F0D9A8"), roof, false, Kind.Loja, "Roupas", "#C9746A");
            Building("Barbearia", new Vector3(31.5f, 0f, -39f), true, Mat("WallBarbearia", "#DCE6F0"), Mat("RoofBarbearia", "#4E6A8E"), false, Kind.Loja, "Barbearia", "#D95B5B");
            Praca(leaf, trunk);

            // Arvores: quintais do bairro e o miolo entre as casas e as lojas
            foreach (float x in new[] { -36f, -27f, -18f, -9f, 0f, 9f, 18f, 27f, 36f }) Tree(new Vector3(x, 0f, 11.5f), trunk, leaf);
            foreach (float x in new[] { -36f, -27f, -18f, -9f, 0f, 9f, 16f, 28f, 36f }) Tree(new Vector3(x, 0f, -17.5f), trunk, leaf);
            foreach (float z in new[] { -8f, -14f, -21f }) Tree(new Vector3(28.5f, 0f, z), trunk, leaf);

            var car = Mat("Carro1", "#B5654A");
            Box("Carro", car, new Vector3(6f, 0.6f, -1f), new Vector3(3.6f, 1.2f, 1.7f));
            Box("Carro", Mat("Carro2", "#7FA6C9"), new Vector3(-9f, 0.6f, -33f), new Vector3(3.6f, 1.2f, 1.7f));

            // Postes nas calcadas: acendem no fim da tarde (NightLight)
            var posts = new List<Vector3>();
            foreach (float x in new[] { -36f, -27f, -18f, -9f, 0f, 9f, 18f, 27f, 36f })
            {
                posts.Add(new Vector3(x, 0f, 1.2f));
                posts.Add(new Vector3(x, 0f, -5.4f));
                posts.Add(new Vector3(x, 0f, -28.6f));
                posts.Add(new Vector3(x, 0f, -35.4f));
            }
            foreach (float z in new[] { -12f, -22f }) { posts.Add(new Vector3(19f, 0f, z)); posts.Add(new Vector3(25f, 0f, z)); }
            for (int i = 0; i < posts.Count; i++) StreetLight(posts[i], i);

            // Regioes no mesmo mapa (organiza a cena e permite carregar por regiao no futuro).
            var mapa = new GameObject("Mapa").transform;
            var bairro = new GameObject("Regiao - Bairro residencial").transform;
            var centro = new GameObject("Regiao - Centro comercial").transform;
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (before.Contains(go) || go.transform == mapa || go.transform == bairro || go.transform == centro) continue;
                var region = go.name is "Ground" or "Limite" ? mapa : go.name == "Praca" || go.transform.position.z <= -13.5f ? centro : bairro;
                go.transform.SetParent(region, true);
            }
            MarkStatic(mapa); MarkStatic(bairro); MarkStatic(centro);
        }

        // Grama viva (GrassField): sem grama onde qualquer peca do mapa encosta no chao
        // (rua, calcada, caminho, casa, canteiro, fonte). Arvore e arbusto ficam no meio da grama.
        static void Grass(Transform izzy)
        {
            var ex = new List<Vector4>();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "Mapa" && !root.name.StartsWith("Regiao")) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetComponent<TextMesh>() != null || r.name is "Ground" or "Grama" or "Limite" or "Arvore" or "Arbusto" or "Flor") continue;
                    var b = r.bounds;
                    if (b.min.y > 0.3f || b.max.y < -0.1f) continue;
                    ex.Add(new Vector4(b.min.x - 0.15f, b.min.z - 0.15f, b.max.x + 0.15f, b.max.z + 0.15f));
                }
            }
            string path = $"{MatDir}/GrassBlades.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Whiskers/Grass"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Whiskers/Grass");
            m.SetColor("_BaseColor", HexColor("#6A9A52"));
            m.SetColor("_TipColor", HexColor("#C6E291"));
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            var g = new GameObject("Grama viva").AddComponent<GrassField>();
            g.material = m;
            g.pusher = izzy;
            g.exclude = ex.ToArray();
        }

        // Static batching: a Unity junta paredes, moveis e arvores em poucos lotes de desenho.
        // Fora: telhado/fachada dos interiores (trocam de material ao sumir) e textos das placas.
        static void MarkStatic(Transform region)
        {
            var swaps = new HashSet<Renderer>(region.GetComponentsInChildren<Interior>().SelectMany(i => i.roof.Concat(i.walls)));
            foreach (var r in region.GetComponentsInChildren<Renderer>(true))
                if (!swaps.Contains(r) && r.GetComponent<TextMesh>() == null)
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // Construcao. Coordenadas locais: porta em z = -D/2. facesNorth gira 180 graus.
        static Transform Building(string name, Vector3 pos, bool facesNorth, Material wall, Material roof, bool enterable, Kind kind,
                                  string label = null, string awningHex = null, Material floor = null)
        {
            var root = new GameObject(name).transform;
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, facesNorth ? 180f : 0f, 0f));
            var telhado = Part(root, "Telhado", roof, new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 0.4f, 0.5f, D + 0.4f));

            var offInside = new List<GameObject>();
            var doorDecor = new List<GameObject>();
            var janelas = new GameObject("Janelas").transform;
            janelas.SetParent(root, false);
            janelas.gameObject.AddComponent<NightLight>();
            var glow = MatUnlit("Glow", "#FFD58A");
            foreach (float dx in new[] { -1.8f, 1.8f })
                Part(janelas, "Brilho", glow, new Vector3(dx, 1.7f, -D / 2 - 0.03f), new Vector3(1f, 0.8f, 0.05f), false).GetComponent<Renderer>().enabled = false;
            doorDecor.Add(janelas.gameObject);
            if (awningHex != null)
                Part(root, "Toldo", Mat("Toldo" + awningHex.TrimStart('#'), awningHex), new Vector3(0f, 2.55f, -D / 2 - 0.45f), new Vector3(2.4f, 0.1f, 0.9f), false);
            if (kind != Kind.Casa && label != null) offInside.Add(Sign(root, label));
            if (kind == Kind.Casa)
            {
                Flowerbeds(root);
                var path = Flat("Caminho", Mat("Caminho", "#D9C6A5"), Vector3.zero, new Vector3(1.4f, 0.08f, 1.6f));
                path.transform.SetParent(root, false);
                path.transform.localPosition = new Vector3(0f, 0.04f, -D / 2 - 0.8f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    Tree(root.TransformPoint(new Vector3(sx * (W / 2 + 0.7f), 0f, -D / 2 + 0.6f)), null, null, "Arbusto",
                         Mat(sx < 0 ? "LeafEscura" : "Leaf", sx < 0 ? "#6FA36E" : "#8DBF7A"));
                }
            }

            if (!enterable)
            {
                Part(root, "Corpo", wall, new Vector3(0f, H / 2, 0f), new Vector3(W, H, D));
                Part(root, "Porta", Mat("Door", "#6B4A3A"), new Vector3(0f, 1f, -D / 2 - 0.05f), new Vector3(1.2f, 2f, 0.1f));
                return root;
            }

            Part(root, "Piso", floor, new Vector3(0f, 0.03f, 0f), new Vector3(W - 2 * T, 0.06f, D - 2 * T));
            var walls = new List<GameObject>
            {
                Part(root, "Parede_Fundo", wall, new Vector3(0f, H / 2, D / 2 - T / 2), new Vector3(W, H, T)),
                Part(root, "Parede_Esq", wall, new Vector3(-W / 2 + T / 2, H / 2, 0f), new Vector3(T, H, D)),
                Part(root, "Parede_Dir", wall, new Vector3(W / 2 - T / 2, H / 2, 0f), new Vector3(T, H, D)),
            };
            float side = (W - DoorW) / 2f, zf = -D / 2 + T / 2;
            var front = new[]
            {
                Part(root, "Frente_Esq", wall, new Vector3(-DoorW / 2 - side / 2, H / 2, zf), new Vector3(side, H, T)),
                Part(root, "Frente_Dir", wall, new Vector3(DoorW / 2 + side / 2, H / 2, zf), new Vector3(side, H, T)),
                Part(root, "Frente_Topo", wall, new Vector3(0f, (DoorH + H) / 2, zf), new Vector3(DoorW, H - DoorH, T)),
            };
            // rodape em todas as paredes: fica quando qualquer uma some e marca o limite visto de cima
            foreach (var g in walls.Concat(front))
                if (g.name != "Frente_Topo")
                {
                    var rp = Part(root, "Rodape", wall, g.transform.localPosition, g.transform.localScale + new Vector3(0.02f, 0f, 0.02f), false);
                    rp.transform.localPosition = new Vector3(rp.transform.localPosition.x, 0.15f, rp.transform.localPosition.z);
                    rp.transform.localScale = new Vector3(rp.transform.localScale.x, 0.3f, rp.transform.localScale.z);
                }

            var it = root.gameObject.AddComponent<Interior>();
            it.displayName = label;
            it.roof = new[] { telhado.GetComponent<Renderer>() };
            it.walls = walls.Concat(front).Select(g => g.GetComponent<Renderer>()).ToArray();
            it.doorDecor = doorDecor.ToArray();
            it.offInside = offInside.ToArray();
            it.area = new Bounds(new Vector3(0f, H / 2, 0f), new Vector3(W - 2 * T, H, D - 2 * T));
            RoomLights(root, kind);
            return root;
        }

        // Lojas: luz branca forte cobrindo tudo. Casas e cafe: luz amarelada de fundo; os abajures vem dos moveis.
        static void RoomLights(Transform root, Kind kind)
        {
            if (kind == Kind.Loja)
            {
                foreach (float x in new[] { -1.4f, 1.4f })
                    PointLight(root, "Luz da loja", "#EEF3FF", new Vector3(x, 2.6f, 0.3f), 3.2f, 5.5f);
                return;
            }
            PointLight(root, "Luz ambiente", "#FFC27A", new Vector3(0f, 2.5f, 0.3f), kind == Kind.Cafe ? 1.4f : 1f, 5f);
        }

        static Light PointLight(Transform root, string name, string hex, Vector3 local, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.color = HexColor(hex);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.transform.SetParent(root, false);
            l.transform.localPosition = local;
            return l;
        }

        // Abajur: haste, cupula que brilha e uma luz quente curta. "at" e onde a base apoia.
        static void Lamp(Transform p, Vector3 at, float height = 0.45f)
        {
            Part(p, "Abajur haste", Mat("LampBase", "#6B4A3A"), at + new Vector3(0f, height / 2, 0f), new Vector3(0.06f, height, 0.06f), false);
            var cupula = Cyl(p, "Abajur cupula", MatUnlit("Cupula", "#FFE2A8"), at + new Vector3(0f, height + 0.08f, 0f), new Vector3(0.34f, 0.1f, 0.34f));
            cupula.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(p, "Luz do abajur", "#FFB566", at + new Vector3(0f, height + 0.05f, 0f), 1.5f, 3f);
        }

        static GameObject Sign(Transform root, string text)
        {
            var g = new GameObject("Placa").transform;
            g.SetParent(root, false);
            g.localPosition = new Vector3(0f, H + 0.95f, -D / 2 + 0.3f);
            g.rotation = Quaternion.Euler(65f, 0f, 0f);   // de frente pra camera alta, mesmo nas lojas viradas pro norte
            var board = Part(g, "Fundo", Mat("Placa", "#FBF3E6"), Vector3.zero, new Vector3(text.Length * 0.32f + 0.6f, 0.75f, 0.06f), false);
            board.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var t = new GameObject("Texto").AddComponent<TextMesh>();
            t.transform.SetParent(g, false);
            t.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            t.text = text.ToUpperInvariant();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
            t.fontSize = 64;
            t.characterSize = 0.07f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = HexColor("#4A3530");
            return g.gameObject;
        }

        static void Flowerbeds(Transform root)
        {
            var bed = Mat("Canteiro", "#7DB36B");
            string[] flowers = { "#F2A5C0", "#F7D26B", "#FFFFFF" };
            foreach (float sx in new[] { -1f, 1f })
            {
                var c = new Vector3(sx * 1.75f, 0f, -D / 2 - 0.4f);
                Part(root, "Canteiro", bed, c + new Vector3(0f, 0.15f, 0f), new Vector3(1.1f, 0.3f, 0.45f), false);
                for (int k = 0; k < 3; k++)
                    Part(root, "Flor", Mat($"Flor{k}", flowers[k]), c + new Vector3(-0.35f + k * 0.35f, 0.36f, 0f), Vector3.one * 0.14f, false);
            }
        }

        static void Praca(Material leaf, Material trunk)
        {
            var root = new GameObject("Praca").transform;
            Part(root, "Grama", Mat("Grama", "#9CCB7E"), new Vector3(0f, 0.02f, -41f), new Vector3(18f, 0.04f, 9f), false);
            var stone = Mat("Pedra", "#CFC6B8");
            Part(root, "Caminho", Mat("Caminho", "#D9C6A5"), new Vector3(0f, 0.05f, -37.9f), new Vector3(1.8f, 0.06f, 2.8f), false);
            Cyl(root, "Fonte base", stone, new Vector3(0f, 0.25f, -41f), new Vector3(3.2f, 0.25f, 3.2f), true);
            Cyl(root, "Fonte agua", Mat("Agua", "#8FD0E8"), new Vector3(0f, 0.46f, -41f), new Vector3(2.8f, 0.03f, 2.8f));
            Cyl(root, "Fonte coluna", stone, new Vector3(0f, 0.9f, -41f), new Vector3(0.4f, 0.6f, 0.4f));
            var bench = Mat("Banco", "#A9714B");
            foreach (float x in new[] { -5f, 5f })
                foreach (float z in new[] { -38.2f, -43.8f })
                {
                    Part(root, "Banco", bench, new Vector3(x, 0.25f, z), new Vector3(1.6f, 0.12f, 0.5f));
                    Part(root, "Banco encosto", bench, new Vector3(x, 0.55f, z + (z > -41f ? 0.22f : -0.22f)), new Vector3(1.6f, 0.45f, 0.08f));
                }
            var bed = Mat("Canteiro", "#7DB36B");
            foreach (float x in new[] { -2.9f, 2.9f })
            {
                Part(root, "Canteiro", bed, new Vector3(x, 0.15f, -41f), new Vector3(0.8f, 0.3f, 2.2f));
                for (int k = 0; k < 4; k++)
                    Part(root, "Flor", Mat($"Flor{k % 3}", new[] { "#F2A5C0", "#F7D26B", "#FFFFFF" }[k % 3]), new Vector3(x, 0.36f, -41.8f + k * 0.55f), Vector3.one * 0.16f, false);
            }
            foreach (float x in new[] { -7.5f, 7.5f })
                foreach (float z in new[] { -38f, -44f })
                    Tree(new Vector3(x, 0f, z), trunk, leaf);
        }

        static void StreetLight(Vector3 pos, int i)
        {
            var poste = new GameObject($"Poste_{i + 1}");
            poste.transform.position = pos;
            poste.AddComponent<NightLight>();
            var haste = Cyl(poste.transform, "Haste", Mat("Pole", "#4A4550"), new Vector3(0f, 1.6f, 0f), new Vector3(0.15f, 1.6f, 0.15f), true);
            var bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbo.name = "Brilho";
            Object.DestroyImmediate(bulbo.GetComponent<Collider>());
            bulbo.GetComponent<Renderer>().sharedMaterial = MatUnlit("Glow", "#FFD58A");
            bulbo.transform.SetParent(poste.transform, false);
            bulbo.transform.localPosition = new Vector3(0f, 3.3f, 0f);
            bulbo.transform.localScale = Vector3.one * 0.4f;
            var luz = PointLight(poste.transform, "Luz", "#FFC978", new Vector3(0f, 3f, 0f), 4f, 7f);
            luz.enabled = false;
        }

        // Peca local (caixa) de uma construcao ou movel.
        static GameObject Flat(string name, Material m, Vector3 pos, Vector3 size)
        {
            var g = Box(name, m, pos, size);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        static GameObject Part(Transform root, string name, Material m, Vector3 local, Vector3 size, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.SetParent(root, false);
            g.transform.localPosition = local;
            g.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        // Cilindro local; size.y e a meia altura (padrao do primitivo da Unity).
        static GameObject Cyl(Transform root, string name, Material m, Vector3 local, Vector3 size, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.SetParent(root, false);
            g.transform.localPosition = local;
            g.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        // ---------- moveis (coordenadas locais; corredor da porta, x -0.8..0.8 na frente, livre) ----------

        static readonly string[] ProductHex = { "#E36B5B", "#F2C14E", "#6FB58A", "#6A9FD4", "#E8A0BF" };

        static void Shelf(Transform p, Vector3 at, float width, float height)
        {
            Part(p, "Prateleira", Mat("Shelf", "#A9714B"), at + new Vector3(0f, height / 2, 0f), new Vector3(width, height, 0.5f));
            int n = Mathf.RoundToInt(width / 0.35f);
            for (int k = 0; k < n; k++)
            {
                var m = Mat($"Produto{k % ProductHex.Length}", ProductHex[k % ProductHex.Length]);
                float px = -width / 2 + 0.175f + k * (width - 0.35f) / Mathf.Max(1, n - 1);
                Part(p, "Produto", m, at + new Vector3(px, height + 0.14f, 0f), new Vector3(0.24f, 0.28f, 0.3f), false);
            }
        }

        // Balcao vira ponto de compra (Shop.cs).
        static Shop Sell(GameObject counter, string shopName, params string[] stock)
        {
            var shop = counter.AddComponent<Shop>();
            shop.shopName = shopName;
            shop.stock = stock;
            return shop;
        }

        // Balcao que tambem atende gato no colo.
        static void Care(Shop shop, CareMenu.Place at) { shop.offersCare = true; shop.careAt = at; }

        static void FurnishMercado(Transform p)
        {
            Shelf(p, new Vector3(-1.2f, 0f, 2.0f), 2.6f, 1.5f);
            Shelf(p, new Vector3(1.6f, 0f, 2.0f), 1.8f, 1.5f);
            Shelf(p, new Vector3(-1.75f, 0f, 0.3f), 1.5f, 1.0f);
            Sell(Part(p, "Balcao do caixa", Mat("Counter", "#8C5A3C"), new Vector3(1.85f, 0.5f, -0.9f), new Vector3(1.3f, 1f, 0.7f)), "Mercado", "racao");
            Part(p, "Caixa registradora", Mat("Register", "#5B5F6B"), new Vector3(1.85f, 1.12f, -0.9f), new Vector3(0.45f, 0.25f, 0.35f), false);
            Part(p, "Cesto de frutas", Mat("Produto0", ProductHex[0]), new Vector3(1.6f, 0.35f, 0.6f), new Vector3(0.9f, 0.7f, 0.9f));
        }

        static void FurnishPetShop(Transform p)
        {
            var sack = Mat("Racao", "#D9B26F");
            for (int k = 0; k < 3; k++)
                Part(p, "Saco de racao", sack, new Vector3(-2.2f + k * 0.55f, 0.4f, 2.0f), new Vector3(0.45f, 0.8f, 0.35f));
            Shelf(p, new Vector3(0.2f, 0f, 2.0f), 1.4f, 1.3f);
            var sisal = Mat("Sisal", "#C8A27A"); var felt = Mat("Feltro", "#B9A3D6");
            Part(p, "Arranhador base", felt, new Vector3(1.9f, 0.08f, 1.6f), new Vector3(0.9f, 0.16f, 0.9f));
            Part(p, "Arranhador poste", sisal, new Vector3(1.9f, 0.8f, 1.6f), new Vector3(0.2f, 1.4f, 0.2f));
            Part(p, "Arranhador plataforma", felt, new Vector3(1.9f, 1.55f, 1.6f), new Vector3(0.7f, 0.12f, 0.7f), false);
            Care(Sell(Part(p, "Balcao", Mat("Counter", "#8C5A3C"), new Vector3(-1.85f, 0.5f, -0.6f), new Vector3(1.3f, 1f, 0.8f)), "Pet Shop", "caixa", "racao", "sache", "varinha"), CareMenu.Place.PetShop);
            Part(p, "Aquario", Mat("Aquario", "#8FD0E8"), new Vector3(-1.85f, 1.25f, -0.6f), new Vector3(0.9f, 0.5f, 0.45f), false);
            Part(p, "Potes", Mat("Produto3", ProductHex[3]), new Vector3(1.7f, 0.08f, -0.4f), new Vector3(0.6f, 0.16f, 0.3f), false);
        }

        static void FurnishVet(Transform p)
        {
            var white = Mat("Armario", "#E8EEF0");
            Part(p, "Mesa de exame", Mat("MesaExame", "#BFD3E0"), new Vector3(1.2f, 0.45f, 0.9f), new Vector3(1.4f, 0.9f, 0.7f));
            Part(p, "Armario", white, new Vector3(-1.4f, 0.9f, 2.05f), new Vector3(2.2f, 1.8f, 0.45f));
            Care(Sell(Part(p, "Balcao", Mat("Counter", "#8C5A3C"), new Vector3(-1.85f, 0.5f, -0.9f), new Vector3(1.3f, 1f, 0.7f)), "Veterinário", "curativo"), CareMenu.Place.Veterinario);
            Part(p, "Computador", Mat("Register", "#5B5F6B"), new Vector3(-1.85f, 1.2f, -0.8f), new Vector3(0.5f, 0.4f, 0.1f), false);
            var chair = Mat("CadeiraVet", "#6FA8C9");
            for (int k = 0; k < 3; k++)
                Part(p, "Cadeira de espera", chair, new Vector3(2.4f, 0.25f, -1.7f + k * 0.6f), new Vector3(0.5f, 0.5f, 0.5f));
            Part(p, "Caixa de transporte", Mat("Transporte", "#E3B5C4"), new Vector3(1.2f, 1.05f, 0.9f), new Vector3(0.5f, 0.3f, 0.35f), false);
        }

        static void FurnishCafe(Transform p)
        {
            Part(p, "Balcao", Mat("Counter", "#8C5A3C"), new Vector3(0.3f, 0.5f, 1.95f), new Vector3(3.6f, 1f, 0.6f));
            Part(p, "Vitrine de doces", Mat("Vitrine", "#F3E3C3"), new Vector3(1.2f, 1.2f, 1.95f), new Vector3(1.2f, 0.4f, 0.5f), false);
            Part(p, "Cafeteira", Mat("Register", "#5B5F6B"), new Vector3(-0.8f, 1.2f, 2.0f), new Vector3(0.4f, 0.4f, 0.35f), false);
            var table = Mat("MesaCafe", "#A9714B"); var chair = Mat("CadeiraCafe", "#C9746A");
            foreach (var c in new[] { new Vector3(-1.8f, 0f, 0.2f), new Vector3(1.8f, 0f, 0.2f), new Vector3(-1.9f, 0f, -1.5f), new Vector3(1.9f, 0f, -1.5f) })
            {
                Cyl(p, "Mesa", table, c + new Vector3(0f, 0.36f, 0f), new Vector3(0.75f, 0.36f, 0.75f), true);
                foreach (float sx in new[] { -0.6f, 0.6f })
                    Part(p, "Cadeira", chair, c + new Vector3(sx, 0.22f, 0f), new Vector3(0.38f, 0.44f, 0.38f));
            }
            Lamp(p, new Vector3(-1.8f, 0.72f, 0.2f), 0.3f);
            Lamp(p, new Vector3(1.8f, 0.72f, 0.2f), 0.3f);
            Lamp(p, new Vector3(-2.5f, 0.06f, 1.95f), 1.3f);
        }

        static void FurnishHome(Transform p)
        {
            Part(p, "Tapete", Mat("Rug", "#D98C6A"), new Vector3(-0.6f, 0.07f, 0.6f), new Vector3(2.2f, 0.02f, 1.6f), false);
            var sofa = Mat("Sofa", "#7FA6C9");
            Part(p, "Sofa", sofa, new Vector3(-1.9f, 0.25f, 0.6f), new Vector3(0.8f, 0.5f, 1.8f));
            Part(p, "Sofa encosto", sofa, new Vector3(-2.25f, 0.6f, 0.6f), new Vector3(0.2f, 0.7f, 1.8f));
            Part(p, "Mesinha", Mat("Shelf", "#A9714B"), new Vector3(-0.6f, 0.22f, 0.6f), new Vector3(0.8f, 0.44f, 0.6f));
            Part(p, "Cama", Mat("Lencol", "#EDE3D2"), new Vector3(1.8f, 0.25f, 1.6f), new Vector3(1.4f, 0.5f, 2.0f));
            Part(p, "Coberta", Mat("Coberta", "#E3B5C4"), new Vector3(1.8f, 0.52f, 1.3f), new Vector3(1.42f, 0.06f, 1.3f), false);
            Part(p, "Criado-mudo", Mat("Shelf", "#A9714B"), new Vector3(0.75f, 0.25f, 2.25f), new Vector3(0.45f, 0.5f, 0.4f));
            Part(p, "Pia", Mat("Counter", "#8C5A3C"), new Vector3(-1.4f, 0.45f, 2.05f), new Vector3(2.0f, 0.9f, 0.6f));
            Part(p, "Vaso", Mat("Vaso", "#B5654A"), new Vector3(2.4f, 0.2f, -1.9f), new Vector3(0.35f, 0.4f, 0.35f));
            Part(p, "Planta", Mat("Leaf", "#8DBF7A"), new Vector3(2.4f, 0.65f, -1.9f), new Vector3(0.55f, 0.55f, 0.55f), false);
            // abajures espalhados: ao lado do sofa (de chao), no criado-mudo e no canto da planta
            Lamp(p, new Vector3(-2.4f, 0.06f, -0.6f), 1.3f);
            Lamp(p, new Vector3(0.75f, 0.5f, 2.25f), 0.3f);
            Lamp(p, new Vector3(1.6f, 0.06f, -1.9f), 1.1f);
        }
    }
}
