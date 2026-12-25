using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Cidade da Izzy: ilha pequena, comprida de norte a sul, so com o que ela precisa, numa rua so subindo em diagonal.
    // Exploracao (floresta, outras cidades, regioes) fica em mapas proprios e maiores; daqui se sai de barco pelo pier (lado leste).
    // Agua em volta (a Izzy anda na areia, nao entra no mar). No pier a camera abaixa e vira pro mar aberto: horizonte.
    // Predios dos dois lados da rua, porta pra rua mas girados um pouco pro sul: a fachada aparece pra camera (que olha pro norte).
    //   casa da Izzy (a maior, com sotao e quintal dos 4 gatos) de frente pra Praca dos Gatos; mercado,
    //   pet shop e padaria ao longo da rua; trilha de areia ate o pier. O veterinario fica na cidade (Floresta.cs).
    // So alguns lugares tem interior (Interior.cs).
    public static partial class GreyboxBuilder
    {
        enum Kind { Casa, Loja, Cafe }

        const float W = 6f, D = 5f, H = 3f, T = 0.2f, DoorW = 1.5f, DoorH = 2.3f;

        static readonly string[] HouseWalls = { "#E8C3A0", "#C9B2D6", "#A9C7A4", "#E6B8A2", "#BFD3E0", "#EDE3D6", "#D9A68C" };
        static readonly string[] HouseRoofs = { "#8E5A6E", "#5E8F9E", "#9C7A4E", "#B5654A", "#7A8F5E" };

        // Pontos que o resto do builder usa (spawn, cama, gatos), calculados a partir do traçado.
        static Transform izzyHouse;
        static Vector3 melSpawn, fumacaSpawn, plaza;
        static Bounds izzyYard, horizonZone;
        static Vector3[] sandLines = new Vector3[0];

        static void Town(Material ground, Material road, Material wall, Material roof, Material leaf, Material trunk)
        {
            var before = new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            grassHoles.Clear();
            taken.Clear();
            izzyHouse = null;

            var rimE = Rim(0.42f);   // costa leste, um pouco ao norte do meio: pier
            pierDir = new Vector3(1f, 0f, 0.15f).normalized;
            pierStart = Toward(rimE, -1.6f);   // pier nasce no meio da areia e sobe
            pierStart.y = 0f;
            Island(ground);
            var rua = new Via(1.55f, 2.65f, new(-9f, -50f), new(-7f, -36f), new(-3f, -22f), new(-2f, -8f), new(2f, 6f), new(3f, 20f), new(7f, 34f), new(9f, 50f));
            float sPier = rua.SAtZ(pierStart.z);
            // trilha de areia fina: sai da calcada (por baixo dela) e serpenteia ate o comeco do pier
            var nP = Via.Normal(rua.Tangent(sPier)); if (Vector3.Dot(nP, pierStart - rua.At(sPier)) < 0f) nP = -nP;
            var p0 = rua.At(sPier) + nP * (rua.edge - 0.3f);
            Vector2 F(Vector3 v) => new(v.x, v.z);
            var pierPath = new Via(0.75f, 1f, F(p0), F(p0 + nP * 2f), F(Vector3.Lerp(p0, pierStart, 0.45f) + Vector3.forward * 1.6f),
                                   F(Vector3.Lerp(p0, pierStart, 0.75f) - Vector3.forward * 1.2f), F(pierStart - pierDir * 1.2f), F(pierStart + pierDir * 0.3f));
            var vias = new[] { rua, pierPath };
            streetVias = vias;

            var calcada = Mat("Calcada", "#E3D9C8");
            bool Beach(Vector3 q) => !InIsland(q, 3.6f);   // rua termina onde comeca a areia
            bool Cut(Vector3 q) => Beach(q);
            Ribbon("Via Rua", road, rua, -rua.half, rua.half, 0.01f, Beach, sandFloor: true);   // nas pontas a areia da praia cobre a rua
            // calcada comeca depois do meio-fio: as duas faixas sobrepostas tinham parede no mesmo plano e piscavam
            Ribbon("Via Calcada", calcada, rua, rua.half + 0.22f, rua.edge, 0.16f, Cut, sandFloor: true);
            Ribbon("Via Calcada", calcada, rua, -rua.edge, -rua.half - 0.22f, 0.16f, Cut, sandFloor: true);
            // meio-fio: pedra clara na beira da calcada, um dedo mais alta, marca o degrau da rua
            var meioFio = Mat("MeioFio", "#D2C3A8");
            Ribbon("Via Meio-fio", meioFio, rua, rua.half, rua.half + 0.22f, 0.18f, Cut, sandFloor: true);
            Ribbon("Via Meio-fio", meioFio, rua, -rua.half - 0.22f, -rua.half, 0.18f, Cut, sandFloor: true);
            // trilha de areia: mesmo chao da ilha (areia no meio, grama nas bordas, misturando por manchas)
            Ribbon("Via Trilha do pier", ground, pierPath, -pierPath.half - 0.9f, 0f, 0.02f, null, 0f, 1.25f, false, true);
            Ribbon("Via Trilha do pier", ground, pierPath, 0f, pierPath.half + 0.9f, 0.02f, null, 1.25f, 0f, false, true);
            sandLines = pierPath.p.ToArray();
            Pier(pierStart, pierDir);
            horizonZone = new Bounds(pierStart + pierDir * 7f, new Vector3(13f, 4f, 13f));

            // Porta pra rua, girada um pouco pro sul (camera): lado +1 = oeste da rua, -1 = leste.
            (Vector3 pos, float yaw) Facing(float at, int side, float dist)
            {
                var n = Via.Normal(rua.Tangent(at)) * side;
                var door = (-n + Vector3.back * 0.3f).normalized;
                return (rua.At(at) + n * dist, Mathf.Atan2(-door.x, -door.z) * Mathf.Rad2Deg);
            }
            var wood = Mat("FloorWood", "#C99B6D");
            int h = 0;
            Transform House(Vector3 pos, float yaw, bool enterable = false, string label = null, Material wallM = null, Material roofM = null)
            {
                int i = h++;
                var t = Building(label ?? "Casa", pos, yaw, wallM ?? Mat($"WallCasa{i % HouseWalls.Length}", HouseWalls[i % HouseWalls.Length]),
                                 roofM ?? Mat($"RoofCasa{i % HouseRoofs.Length}", HouseRoofs[i % HouseRoofs.Length]), enterable, Kind.Casa, label, null, wood);
                if (enterable && label != "Casa da Izzy") FurnishHome(t);
                return t;
            }

            // Casa da Izzy no lado oeste, no comeco da subida; a Praca dos Gatos do outro lado da rua, de frente pra ela.
            float best = rua.SAtZ(-18f);
            {
                var (pos, yaw) = Facing(best, 1, rua.edge + 6.1f + IzzySetback);
                izzyHouse = House(pos, yaw, true, "Casa da Izzy", wall, roof);
                izzyHouse.localScale = Vector3.one * IzzyScale;   // a maior casa da rua
                IzzyHome(izzyHouse, wall, roof);
                IzzyFacade(izzyHouse);
                IzzyLot(izzyHouse, leaf, trunk);
                taken.Add((pos, 6.4f));
                taken.Add((izzyHouse.TransformPoint(new Vector3(0f, 0f, HomeBack - 1.5f)), 5.2f));   // a parte dos fundos
                taken.Add((YardCenter(izzyHouse), 5.2f));
            }
            var praca = rua.At(best) + Via.Normal(rua.Tangent(best)) * -(rua.edge + 4.5f);
            taken.Add((praca, 6.2f)); plaza = praca;
            Praca(praca, leaf, trunk, 0.62f);
            DecorSetup(izzyHouse, praca, 0.62f);
            CatSanctuary(praca, 0.62f);
            // gatos da praca: vivem no anel entre a fonte e os bancos, sempre fazendo alguma coisa (HouseCat)
            // shortcut: reusam modelos dos gatos da Izzy/estatua ate chegarem os modelos novos
            foreach (var (n, m) in new[] { ("Bolacha", "Rei"), ("Pipoca", "Heitor"), ("Tigrinho", "Graveto") })
            {
                var pc = HouseCatAt(n, new Bounds(praca, Vector3.one * 8f), m);
                if (pc == null) continue;
                pc.ringCenter = praca; pc.ringInner = 2.1f; pc.ringOuter = 4.0f;
                float a0 = n.Length * 1.3f;
                pc.transform.position = praca + new Vector3(Mathf.Cos(a0), 0.06f, Mathf.Sin(a0)) * 3.1f;   // em cima do piso da praca
            }
            var praRua = rua.At(best) - praca; praRua.y = 0f;
            KingStatue(praca, (praRua.normalized * 0.35f + Vector3.back).normalized);   // quase de frente pra camera

            // Lotes fixos ao longo da rua: a vizinha e as lojas que a Izzy usa, com respiro entre eles (os cantinhos moram ali).
            // O veterinario fica na cidade (Cidade()); aqui o Pet Shop vende o que resolve ferimento leve em casa.
            var tile = Mat("FloorTile", "#E9E4D8");
            var lugares = new List<(float z, int side, System.Func<Vector3, float, Transform> make)>
            {
                (3.5f, 1, (p, y) => House(p, y)),   // vizinha, fechada (a Dona Cida mora na cidade)
                (17f, 1, (p, y) => { var t = Building("Mercado", p, y, Mat("WallMercado", "#E9C99A"), roof, true, Kind.Loja, "Mercado", "#6FA86A", tile); FurnishMercado(t); return t; }),
                (-3.5f, -1, (p, y) => { var t = Building("Pet Shop", p, y, Mat("WallPetShop", "#A8D1C8"), Mat("RoofPetShop", "#5E8F9E"), true, Kind.Loja, "Pet Shop", "#5B8FC9", wood); FurnishPetShop(t); return t; }),
                (8f, -1, (p, y) => Building("Padaria", p, y, Mat("WallPadaria", "#F2D3A2"), roof, false, Kind.Loja, "Padaria", "#D98C6A")),
                (29f, 1, (p, y) => House(p, y)),
                (-30.5f, -1, (p, y) => House(p, y)),
            };
            var built = new List<Transform> { izzyHouse };
            var lojas = new List<Transform>();
            foreach (var (z, side, make) in lugares)
            {
                var (pos, yaw) = Facing(rua.SAtZ(z), side, rua.edge + 6.1f);
                if (taken.Any(tk => Vector3.Distance(tk.c, pos) < tk.r + 2.5f)) Debug.LogWarning($"[Greybox] lote em z={z} encosta noutro");
                var b = make(pos, yaw); bool loja = b.name != "Casa";
                taken.Add((pos, loja ? 5f : 6f));
                (loja ? lojas : built).Add(b);
            }
            Corners(rua, praca, trunk, leaf);
            // Caminho de pedra de cada porta ate a calcada: sai reto pela folga da cerca e curva ate a rua.
            var pedra = Mat("Caminho", "#D9C6A5");
            foreach (var b in built)
            {
                Vector2 P(Vector3 w) => new(w.x, w.z);
                var a0 = b.TransformPoint(new Vector3(0f, 0f, -D / 2 - 0.1f));
                var a1 = b.TransformPoint(new Vector3(0f, 0f, LotFront - 0.3f));
                int ni = 0;
                for (int i = 1; i < rua.p.Count; i++) if ((rua.p[i] - a1).sqrMagnitude < (rua.p[ni] - a1).sqrMagnitude) ni = i;
                float at = rua.s[ni];   // ponto da rua mais perto da saida da porta
                var n = Via.Normal(rua.Tangent(at)) * Mathf.Sign(Vector3.Dot(a1 - rua.At(at), Via.Normal(rua.Tangent(at))));
                var end = rua.At(at) + n * (rua.edge - 0.4f);   // termina sob a calcada: sem emenda aparente
                var pre = rua.At(at) + n * (rua.edge + 0.7f);   // chega reto na calcada
                var side = Vector3.Cross(Vector3.up, end - a1).normalized * (Hash(b.position.x, b.position.z) % 2 == 0 ? 1f : -1f) * Mathf.Clamp01((pre - a1).magnitude / 4f);
                var m1 = Vector3.Lerp(a1, pre, 0.3f) + side * 0.8f;   // sempre um S: vai pra um lado, volta pro outro
                var m2 = Vector3.Lerp(a1, pre, 0.7f) - side * 0.8f;
                var c = new Via(0.7f, 1f, P(a0), P(a1), P(m1), P(m2), P(pre), P(end));
                Ribbon("Via Caminho", pedra, c, -c.half, c.half, 0.035f, _ => false);
            }
            // Lojas: adro de pedra da calcada da rua ate a calcadinha da loja, com floreiras e uma bicicleta (na ilha ninguem tem carro).
            foreach (var b in lojas)
            {
                float z0 = -D / 2 - 1.4f;   // fim da calcadinha da loja
                var dir = b.TransformDirection(Vector3.back);
                // distancia, de cada ponto da frente da loja, ate entrar sob a calcada (segue a curva da rua)
                float Reach(float x)
                {
                    var o = b.TransformPoint(new Vector3(x, 0f, z0));
                    float t = 0f;
                    while (t < 20f && rua.Dist(o + dir * t) > rua.edge - 0.3f) t += 0.05f;
                    return t;
                }
                var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
                const float hw = (W + 0.6f) / 2f;
                for (int i = 0; i <= 12; i++)
                {
                    float x = Mathf.Lerp(-hw, hw, i / 12f);
                    var o = b.TransformPoint(new Vector3(x, 0f, z0)) + Vector3.up * 0.035f;
                    verts.Add(o); verts.Add(o + dir * Reach(x));
                    uvs.Add(new Vector2(x, 0f)); uvs.Add(new Vector2(x, 1f));
                    if (i > 0) { int k = verts.Count - 4; tris.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
                }
                var adro = MeshObject("Adro", pedra, verts, tris, uvs);
                adro.AddComponent<MeshCollider>().sharedMesh = adro.GetComponent<MeshFilter>().sharedMesh;
                adro.transform.SetParent(b, true);
                Vector3 L(float x, float z) => b.TransformPoint(new Vector3(x, 0.035f, z));
                FlowerBarrel(b, L(-hw + 0.35f, z0 - 0.5f), b.name.Length); FlowerBarrel(b, L(hw - 0.35f, z0 - 0.5f), b.name.Length + 1);
                if (b.name != "Mercado") Thing(b, "Bicicleta", L(b.name == "Padaria" ? -1.9f : 1.9f, z0 - 0.45f), b.eulerAngles.y + 90f, (new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 1.6f)));
            }

            // Pontos de jogo derivados do traçado
            melSpawn = Beside(rua, best + 16f, -1, 2f).pos;
            fumacaSpawn = Beside(rua, best + 30f, 1, 2f).pos;

            // Postes nas calcadas, entre as vagas e alternando o lado: acendem no fim da tarde (NightLight)
            int post = 0;
            foreach (var v in new[] { rua })
                for (float at = 10f; at < v.Length - 2f; at += 9.5f)
                {
                    // no gramado, rente a calcada: ela ficou estreita e o poste no meio fecharia a passagem
                    var (pos, _) = Beside(v, at + 4.75f, (int)(at / 9.5f) % 2 == 0 ? 1 : -1, v.edge + 0.28f);
                    if (!InIsland(pos, 4.5f) || vias.Any(o => o != v && o.Dist(pos) < o.edge + 1f)) continue;
                    if (Vector3.Distance(pos, praca) < 7.5f || taken.Any(tk => tk.r < 1.5f && Vector3.Distance(tk.c, pos) < 2.4f)) continue;   // a praca ja tem os dela; nem em cima de banco
                    StreetLight(pos, post++);
                }

            Scatter(vias, trunk, leaf);
            Palms();
            Horizon(ground, trunk, leaf);

            var mapa = new GameObject("Mapa").transform;
            var bairro = new GameObject("Regiao - Bairro residencial").transform;
            var centro = new GameObject("Regiao - Centro comercial").transform;
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (before.Contains(go) || go.transform == mapa || go.transform == bairro || go.transform == centro) continue;
                var region = go.name is "Ground" or "Mar" or "Areia" or "Limite" or "Pier" or "Detalhes" or "Horizonte" || go.name.StartsWith("Via") ? mapa
                           : go.name is "Praca" or "Praca dos Gatos" || go.transform.position.z <= -6f ? centro : bairro;
                go.transform.SetParent(region, true);
            }
            MarkStatic(mapa); MarkStatic(bairro); MarkStatic(centro);
        }

        const float IzzyScale = 1.22f, IzzySetback = 2.6f;   // recuo extra da casa da Izzy: caminho mais longo
        static Vector3 YardCenter(Transform house) => house.position + house.rotation * new Vector3(W / 2 * IzzyScale + 4.6f, 0f, 0.4f - IzzySetback * 0.5f);   // lado norte: o sul da casa ja e praia

        // Fachada da casa amarela (docs/identidade-visual.md): caixilho branco nas janelas e na porta, e o fio
        // vermelho pintado na parede, do novelo ate a patinha ao lado da porta (a marca da Izzy no mundo).
        // Some junto com a parede da frente quando a Izzy entra (doorDecor do Interior).
        // shortcut: sem portinhola de gato (a porta e um vao aberto); entra quando a casa tiver porta de verdade
        static void IzzyFacade(Transform house)
        {
            var deco = new GameObject("Fachada da Izzy").transform;
            deco.SetParent(house, false);
            var branco = Mat("Caixilho", "#F4EEE2");
            var vidro = Mat("VidroAceso", "#F6DFA8");
            var fio = Mat("FioVermelho", "#C23A33", painted: false);
            const float z = -D / 2 - 0.04f;
            foreach (float dx in new[] { -1.8f, 1.8f })
            {
                Part(deco, "Vidro", vidro, new Vector3(dx, 1.7f, z + 0.015f), new Vector3(0.96f, 0.76f, 0.02f), false);   // atras do brilho da noite
                Part(deco, "Caixilho", branco, new Vector3(dx, 2.13f, z), new Vector3(1.2f, 0.1f, 0.06f), false);
                Part(deco, "Peitoril", branco, new Vector3(dx, 1.27f, z - 0.02f), new Vector3(1.3f, 0.1f, 0.12f), false);
                foreach (float sx in new[] { -0.55f, 0.55f })
                    Part(deco, "Caixilho", branco, new Vector3(dx + sx, 1.7f, z), new Vector3(0.1f, 0.86f, 0.06f), false);
                Part(deco, "Caixilho", branco, new Vector3(dx, 1.7f, z), new Vector3(0.05f, 0.76f, 0.04f), false);
            }
            foreach (float sx in new[] { -1f, 1f })
                Part(deco, "Batente", branco, new Vector3(sx * (DoorW / 2 + 0.06f), DoorH / 2, z), new Vector3(0.12f, DoorH, 0.08f), false);
            Part(deco, "Batente", branco, new Vector3(0f, DoorH + 0.06f, z), new Vector3(DoorW + 0.24f, 0.12f, 0.08f), false);

            // fio: novelo no alto, linha ondulando parede abaixo, patinha na altura da maçaneta
            var p = new List<Vector3>();
            for (int i = 0; i <= 28; i++) p.Add(new Vector3(-1.04f + 0.08f * Mathf.Sin(i * 0.55f), 2.3f - i * 0.05f, z));
            for (int i = 1; i < p.Count; i++)
            {
                var a = p[i - 1]; var b = p[i];
                var seg = Part(deco, "Fio", fio, (a + b) / 2f, new Vector3(0.05f, (b - a).magnitude + 0.03f, 0.02f), false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.x - a.x, a.y - b.y) * Mathf.Rad2Deg);
            }
            var novelo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(novelo.GetComponent<Collider>());
            novelo.name = "Novelo";
            novelo.GetComponent<Renderer>().sharedMaterial = fio;
            novelo.transform.SetParent(deco, false);
            novelo.transform.localPosition = new Vector3(-1.04f, 2.42f, z - 0.06f);
            novelo.transform.localScale = new Vector3(0.24f, 0.24f, 0.14f);
            var pata = new Vector3(-1.04f, 0.74f, z);
            var almofada = Cyl(deco, "Patinha", fio, pata, new Vector3(0.24f, 0.01f, 0.2f));
            almofada.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (var (dx, dy) in new[] { (-0.125f, 0.15f), (-0.045f, 0.21f), (0.045f, 0.21f), (0.125f, 0.15f) })
            {
                var dedo = Cyl(deco, "Patinha", fio, pata + new Vector3(dx, dy, 0f), new Vector3(0.08f, 0.01f, 0.09f));
                dedo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // arandela entre a porta e a janela: vidro acende com as janelas (NightLight do grupo Janelas)
            var ferro = Mat("Pole", "#4A4550");
            Part(deco, "Arandela", ferro, new Vector3(1.05f, 2.1f, z - 0.05f), new Vector3(0.1f, 0.3f, 0.06f), false);
            Part(deco, "Arandela", ferro, new Vector3(1.05f, 2.22f, z - 0.17f), new Vector3(0.2f, 0.05f, 0.2f), false);
            Part(deco, "Arandela vidro", Mat("VidroLampada", "#F2E3B8"), new Vector3(1.05f, 2.08f, z - 0.17f), new Vector3(0.15f, 0.2f, 0.15f), false);
            var luz = house.Find("Janelas");
            Part(luz, "Brilho", MatUnlit("Glow", "#FFD58A"), new Vector3(1.05f, 2.08f, z - 0.17f), new Vector3(0.16f, 0.21f, 0.16f), false).GetComponent<Renderer>().enabled = false;

            Doormat(house, 0f);
            // vasos de barro dos dois lados da porta
            foreach (float sx in new[] { -1f, 1f })
            {
                Cyl(house, "Vaso", Mat("Vaso", "#C9746A"), new Vector3(sx * 1.0f, 0.22f, z - 0.35f), new Vector3(0.36f, 0.22f, 0.36f), true);
                var planta = Tree(house.TransformPoint(new Vector3(sx * 1.0f, 0.4f, z - 0.35f)), null, null, "Arbusto", Mat("Leaf", "#8DBF7A"));
                planta.transform.localScale *= 0.38f;
                planta.transform.SetParent(house, true);
            }

            // muro baixo amarelo na frente da casa, com pilares e portao de ferro aberto pra dentro; dali a cerca do lote segue (IzzyLot)
            float zm = -D / 2 - 1.55f;
            var muro = Mat("Wall", "#F4CB45");
            foreach (float sx in new[] { -1f, 1f })
            {
                float x0 = sx * 0.9f, x1 = sx * (W / 2 + 1.3f);
                Part(house, "Muro", muro, new Vector3((x0 + x1) / 2f, 0.35f, zm), new Vector3(Mathf.Abs(x1 - x0), 0.7f, 0.22f));
                Part(house, "Muro topo", Mat("Calcada", "#E3D9C8"), new Vector3((x0 + x1) / 2f, 0.73f, zm), new Vector3(Mathf.Abs(x1 - x0) + 0.06f, 0.06f, 0.3f), false);
                foreach (float x in new[] { x0, x1 })
                {
                    Part(house, "Muro pilar", muro, new Vector3(x, 0.45f, zm), new Vector3(0.32f, 0.9f, 0.32f));
                    Part(house, "Muro topo", Mat("Calcada", "#E3D9C8"), new Vector3(x, 0.93f, zm), new Vector3(0.42f, 0.07f, 0.42f), false);
                    Ball(house, "Muro bola", muro, new Vector3(x, 1.04f, zm), 0.2f);
                }
            }
            var portao = new GameObject("Portao").transform;
            portao.SetParent(house, false);
            portao.localPosition = new Vector3(0.72f, 0f, zm);
            portao.localRotation = Quaternion.Euler(0f, 100f, 0f);   // aberto, encostado no muro por dentro
            for (int i = 0; i < 7; i++)
                Part(portao, "Grade", ferro, new Vector3(-0.1f - i * 0.12f, 0.45f, 0f), new Vector3(0.03f, 0.9f, 0.03f), false);
            foreach (float y in new[] { 0.1f, 0.85f })
                Part(portao, "Grade", ferro, new Vector3(-0.46f, y, 0f), new Vector3(0.84f, 0.04f, 0.03f), false);

            var it = house.GetComponent<Interior>();
            it.doorDecor = it.doorDecor.Append(deco.gameObject).ToArray();
        }

        const string CityName = "Ninho do Farol";

        // Bronze de praca em tons chapados (patina, bronze gasto, dobra escura). Cor no vertice com 0.5 = neutro (shader Toon).
        static Color[] StatueColors(Mesh mesh)
        {
            var v = mesh.vertices; var n = mesh.normals; var t = mesh.triangles;
            var sum = new Vector3[v.Length]; var cnt = new int[v.Length];
            for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = t[i + e], b = t[i + (e + 1) % 3], c = t[i + (e + 2) % 3];
                    sum[a] += v[b] + v[c] - 2f * v[a]; cnt[a] += 2;
                }
            var patina = HexColor("#6FA894"); var bronze = HexColor("#A08453"); var escuro = HexColor("#3F5E52");
            var col = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float cav = cnt[i] > 0 ? Vector3.Dot(sum[i] / cnt[i], n[i]) : 0f;   // >0 dobra, <0 quina saliente
                // estatua de praca: patina cobre quase tudo; o bronze aparece gasto nas quinas (que a mao e o vento
                // polem), menos no alto onde a chuva assenta; dobra funda escurece pra ler a forma de longe.
                // Limites pelos percentis medidos na malha (22/12): quina = 5% mais convexa, dobra = 5% mais funda.
                var c = cav > 0.0105f ? escuro : cav < -0.0137f && n[i].y < 0.5f ? bronze : patina;
                col[i] = c.linear * 0.5f;   // cor de vertice nao passa por conversao: ja vai em linear
            }
            return col;
        }

        // Estatua do Sr. Theodoro I no meio da fonte: maine coon gordo e peludo, bronze com patina (StatueColors) e coroa de ouro.
        // Rei.fbx (Art/cat_build.py) posado sentado e assado numa malha fixa (estatua nao anima, sai mais leve);
        // assentada no pedestal pela propria malha. Placa na frente que a Izzy le (Readable).
        static void KingStatue(Vector3 c, Vector3 face)
        {
            var root = new GameObject("Estatua do Rei").transform;
            root.SetPositionAndRotation(c, Quaternion.LookRotation(face));
            var ver = root.gameObject.AddComponent<Viewable>();
            ver.title = "Sr. Theodoro I";
            ver.radius = 4.2f; ver.focusHeight = 2.7f; ver.viewDistance = 7f; ver.viewPitch = 10f;
            var stone = Mat("PedraFonte", "#B8B2AA");
            const float topY = 1.17f;
            Cyl(root, "Pedestal", stone, new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.55f, 1.5f), true);
            Cyl(root, "Pedestal topo", stone, new Vector3(0f, 1.13f, 0f), new Vector3(1.75f, 0.04f, 1.75f));
            foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (g != null && g.name == "Fonte coluna" && (g.position - c).sqrMagnitude < 4f) Object.DestroyImmediate(g.gameObject);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CatSetup.Dir}/Rei.fbx");
            if (model == null) { Debug.LogWarning("[Greybox] sem modelo do Rei (rodar Art/cat_build.py Rei)"); return; }
            const float k = 4.2f;   // tamanho: uns 2,5 m de gato
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(model);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var sit = AssetDatabase.LoadAllAssetsAtPath($"{CatSetup.Dir}/Rei.fbx").OfType<AnimationClip>().FirstOrDefault(a => a.name.EndsWith("Sit"));
            if (sit != null) sit.SampleAnimation(rig, sit.length);
            // assa a pose numa malha so, em coordenadas do rig, ja na escala da estatua
            var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
            foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                int o = verts.Count;
                var m = smr.transform.localToWorldMatrix;
                verts.AddRange(baked.vertices.Select(v => m.MultiplyPoint3x4(v) * k));
                tris.AddRange(baked.triangles.Select(t => t + o));
                Object.DestroyImmediate(baked);
            }
            Object.DestroyImmediate(rig);
            // assenta: centro em xz no pedestal, base no topo dele
            float minY = verts.Min(v => v.y), cx = (verts.Min(v => v.x) + verts.Max(v => v.x)) / 2f, cz = (verts.Min(v => v.z) + verts.Max(v => v.z)) / 2f;
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i] - new Vector3(cx, minY - topY, cz);
            var mesh = new Mesh { name = "Rei_Estatua", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh.SetColors(StatueColors(mesh));
            MeshLodUtility.GenerateMeshLods(mesh, 3);   // 27k triangulos de perto, bem menos vista de longe
            const string meshPath = "Assets/Greybox/Meshes/Rei_Estatua.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            var cat = new GameObject("Sr. Theodoro I");
            cat.transform.SetParent(root, false);
            cat.AddComponent<MeshFilter>().sharedMesh = mesh;
            var bronze = Mat("Bronze", "#FFFFFF");   // cor vem do vertice (StatueColors); sem textura de patina por cima
            bronze.EnableKeyword("_VERTEX_COLOR"); bronze.SetFloat("_VertexColor", 1f); bronze.SetFloat("_Wind", 0f);
            EditorUtility.SetDirty(bronze);
            cat.AddComponent<MeshRenderer>().sharedMaterial = bronze;

            // coroa no topo do cranio: centro em xz pelos pontos mais altos (orelhas simetricas),
            // altura pela faixa do meio da cabeca (sem as orelhas)
            float maxY = verts.Max(v => v.y);
            var topo = verts.Where(v => v.y > maxY - 0.08f * k).ToList();
            float hx = topo.Average(v => v.x), hz = topo.Average(v => v.z);
            float skull = verts.Where(v => Mathf.Abs(v.x - hx) < 0.02f * k && Mathf.Abs(v.z - hz) < 0.05f * k).Select(v => v.y).DefaultIfEmpty(maxY).Max();
            var ouro = Mat("Ouro", "#E2B64C");
            var coroa = new GameObject("Coroa").transform;
            coroa.SetParent(root, false);
            coroa.localPosition = new Vector3(hx, skull + 0.02f, hz);
            Cyl(coroa, "Aro", ouro, new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.07f, 0.5f));
            for (int i = 0; i < 5; i++)
            {
                var d = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.22f;
                var ponta = Part(coroa, "Ponta", ouro, d + Vector3.up * 0.2f, new Vector3(0.11f, 0.11f, 0.04f), false);
                ponta.transform.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, 45f);
                Part(coroa, "Joia", Mat("Rubi", "#D8475B"), d * 1.08f + Vector3.up * 0.07f, Vector3.one * 0.07f, false);
            }

            // placa num atril na frente da estatua: E pra ler
            var atril = new GameObject("Placa do Rei").transform;
            atril.SetParent(root, false);
            atril.localPosition = new Vector3(0f, 0f, 2.2f);
            Cyl(atril, "Haste", Mat("Pole", "#4A4550"), new Vector3(0f, 0.4f, 0f), new Vector3(0.1f, 0.4f, 0.1f));
            var placa = Sign(atril, "Sr. Theodoro I");
            placa.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            placa.transform.rotation = Quaternion.Euler(25f, 0f, 0f);   // texto de frente pra camera
            placa.transform.localScale = Vector3.one * 0.55f;
            var ler = atril.gameObject.AddComponent<Readable>();
            ler.title = "Sr. Theodoro I";
            ler.text = $"Aqui está o Sr. Theodoro I, primeiro morador de {CityName}.\n\nChegou antes de todo mundo, escolheu o melhor lugar ao sol e nunca mais saiu. " +
                       "Dizem que até hoje é ele quem manda na praça.";
        }

        // Praca dos Gatos: casinhas, caminhas, comedouro e bebedouro em volta da fonte, e a placa.
        static void CatSanctuary(Vector3 c, float s)
        {
            var root = new GameObject("Praca dos Gatos").transform;
            var madeira = Mat("Caixote", "#B88A5C");
            var feltro = Mat("Feltro", "#C9746A");
            string[] cores = { "#F2C14E", "#6FB58A", "#E8A0BF" };
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0f, 150f + i * 30f, 0f) * Vector3.forward;   // arco do lado sul, longe da rua
                var casa = new GameObject("Casinha de gato").transform;
                casa.SetParent(root, false);
                casa.SetPositionAndRotation(c + dir * 6.2f * s, Quaternion.LookRotation(-dir));
                Part(casa, "Casinha", Mat($"Casinha{i}", cores[i]), new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.7f));
                foreach (float sx in new[] { -1f, 1f })
                {
                    var t = Part(casa, "Casinha telhado", madeira, new Vector3(sx * 0.22f, 0.72f, 0f), new Vector3(0.55f, 0.07f, 0.8f));
                    t.transform.localRotation = Quaternion.Euler(0f, 0f, -sx * 35f);
                }
                Part(casa, "Porta", Mat("Door", "#6B4A3A"), new Vector3(0f, 0.22f, 0.351f), new Vector3(0.3f, 0.32f, 0.02f), false);
            }
            foreach (float a in new[] { 101f, 300f })   // 101: deixa livre o lado de dentro do canteiro leste
            {
                var p = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 3.2f * s;
                Part(root, "Caminha", feltro, p + new Vector3(0f, 0.08f, 0f), new Vector3(0.7f, 0.16f, 0.55f)).transform.SetParent(root, true);
            }
            var pote = c + Vector3.right * 2.4f * s + Vector3.back * 1.6f * s;
            Part(root, "Comedouro", Mat("Racao", "#6A9FD4"), pote + new Vector3(0f, 0.06f, 0f), new Vector3(0.32f, 0.12f, 0.32f), false);
            Cyl(root, "Bebedouro", Mat("Agua", "#8FD0E8"), pote + new Vector3(0.45f, 0.06f, 0f), new Vector3(0.32f, 0.06f, 0.32f));
            var placa = Sign(root, "Praça dos Gatos");
            placa.transform.localPosition = c + new Vector3(0f, 1.1f, 15f * s / 2f - 0.2f);
            placa.transform.localScale = Vector3.one * 0.6f;
            foreach (float x in new[] { -1.1f, 1.1f })
                Cyl(root, "Placa poste", Mat("Pole", "#4A4550"), c + new Vector3(x * 0.6f * (0.4f + "Praça dos Gatos".Length * 0.32f) / 2f, 0.4f, 15f * s / 2f - 0.15f), new Vector3(0.07f, 0.4f, 0.07f));
        }

        // Lote da Izzy: quintal cercado a oeste da casa (os 4 gatos moram ali), caixa de correio, placa com o nome,
        // e os enfeites que aparecem conforme ela devolve gatos aos tutores (HomeUpgrades).
        static void IzzyLot(Transform house, Material leaf, Material trunk)
        {
            var yard = new GameObject("Quintal da Izzy").transform;
            yard.SetPositionAndRotation(YardCenter(house), house.rotation);   // fora da casa: nao herda a escala dela
            float hw = 3.9f, hd = 3.6f;
            // um lote so: o muro amarelo da frente continua em cerca branca, da a volta no quintal e fecha na parede da casa.
            // Quem entra pelo portao chega no jardim e no quintal sem cruzar cerca nenhuma.
            var lote = new GameObject("Lote da Izzy").transform; lote.SetPositionAndRotation(house.position, house.rotation);
            {
                Vector3 P(float x, float z) => new(x, 0f, z);
                float front = (-D / 2 - 1.55f) * IzzyScale, end = (W / 2 + 1.3f) * IzzyScale, wall = W / 2 * IzzyScale, far = wall + 4.6f + hw, back = 0.4f - IzzySetback * 0.5f + hd;
                Fence(lote, P(end, front), P(far, front)); Fence(lote, P(far, front), P(far, back)); Fence(lote, P(far, back), P(wall + 0.08f, back));
                Fence(lote, P(-end, front), P(-end, -0.6f)); Fence(lote, P(-end, -0.6f), P(-wall - 0.08f, -0.6f));
            }
            Thing(yard, "Varal", yard.TransformPoint(new Vector3(0.9f, 0f, -2f)), yard.eulerAngles.y, (new Vector3(-1.8f, 1f, 0f), new Vector3(0.2f, 2f, 0.2f)), (new Vector3(1.8f, 1f, 0f), new Vector3(0.2f, 2f, 0.2f)), (new Vector3(-1.25f, 0.15f, 0.95f), new Vector3(0.5f, 0.3f, 0.5f)))
                .gameObject.AddComponent<Pennant>().Hang();
            Thing(yard, "Bicicleta", house.position + house.rotation * new Vector3(4f, 0f, (-D / 2 - 1.55f) * IzzyScale - 0.45f), house.eulerAngles.y + 90f, (new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 1.6f)));
            Part(yard, "Caminha", Mat("Feltro", "#C9746A"), new Vector3(2.2f, 0.08f, 2.4f), new Vector3(0.8f, 0.16f, 0.6f));
            Part(yard, "Pote", Mat("Racao", "#6A9FD4"), new Vector3(2.9f, 0.06f, 1.6f), new Vector3(0.3f, 0.12f, 0.3f), false).AddComponent<BoxCollider>().size = new Vector3(1f, 5f, 1f);   // alto: gato contorna o pote em vez de pisar nele
            var arranhador = Mat("Sisal", "#D9B98C");
            Cyl(yard, "Arranhador", arranhador, new Vector3(-3.3f, 0.5f, 1.3f), new Vector3(0.22f, 0.5f, 0.22f), true);
            Part(yard, "Arranhador topo", Mat("Feltro", "#C9746A"), new Vector3(-3.3f, 1.05f, 1.3f), new Vector3(0.6f, 0.08f, 0.6f));
            Tree(yard.TransformPoint(new Vector3(-2.4f, 0f, -0.2f)), trunk, leaf, "Arvore_Florida", Mat("LeafFlor", "#F0AFC6")).transform.SetParent(yard, true);
            // canteiros dos gatos da casa, no fundo do quintal
            foreach (var (x, id) in new[] { (-1.2f, "casa_sul"), (0.87f, "casa_norte") })
            {
                var bed = Child(yard, "Canteiro dos gatos"); bed.localPosition = new Vector3(x, 0f, 2.95f); bed.localRotation = Quaternion.Euler(0f, 180f, 0f);
                CatBed(bed, id, "casa");
            }
            izzyYard = new Bounds(yard.position + new Vector3(0.6f, 0f, 0f), new Vector3(2 * hw - 1.6f, 1f, 2 * hd - 1.4f));

            // caminho comprido ate a calcada; caixa de correio la na beira da rua
            float rua = -D / 2 - 1.55f - IzzySetback / IzzyScale;   // em coordenadas locais (a casa esta escalada)
            var correio = Mat("Correio", "#D95B5B");
            Cyl(house, "Correio poste", Mat("Pole", "#4A4550"), new Vector3(-1.4f, 0.45f, rua + 0.2f), new Vector3(0.08f, 0.45f, 0.08f), true);
            Part(house, "Correio", correio, new Vector3(-1.4f, 1f, rua + 0.2f), new Vector3(0.3f, 0.26f, 0.45f), false);
            IzzyPlaque(house);

            // casa que evolui: cada estagio liga com um gato devolvido
            var stages = new List<GameObject>();
            var jardim = new GameObject("Evolucao 1 - Jardim").transform;
            jardim.SetParent(house, false);
            // atras do muro, tres de cada lado: em linha na parede, dois nasciam em cima do capacho e tapavam a porta
            for (int i = 0; i < 6; i++) FlowerPatchLocal(jardim, new Vector3((i < 3 ? -1f : 1f) * (1.65f + i % 3 * 0.95f), 0f, -D / 2 - 1.17f), i);
            stages.Add(jardim.gameObject);
            var luzes = new GameObject("Evolucao 2 - Luzinhas").transform;
            luzes.SetParent(house, false);
            var glow = MatUnlit("Glow", "#FFD58A");
            for (int i = 0; i < 9; i++)
                Part(luzes, "Luzinha", glow, new Vector3(-2.8f + i * 0.7f, 2.65f - Mathf.Sin(i / 8f * Mathf.PI) * 0.25f, -D / 2 - 0.12f), Vector3.one * 0.12f, false);
            stages.Add(luzes.gameObject);
            var varanda = new GameObject("Evolucao 3 - Varanda").transform;
            varanda.SetParent(house, false);
            var madeira = Mat("Cerca", "#F3EBDD");
            Part(varanda, "Deck", Mat("FloorWood", "#C99B6D"), new Vector3(0f, 0.08f, -D / 2 - 0.7f), new Vector3(W, 0.16f, 1.2f));
            Doormat(varanda, 0.16f);   // o deck cobre o do chao
            Part(varanda, "Banco", Mat("Banco", "#A9714B"), new Vector3(2.1f, 0.3f, -D / 2 - 0.45f), new Vector3(1.3f, 0.1f, 0.4f), false);
            var toldo = Part(varanda, "Toldo", madeira, new Vector3(0f, 2.5f, -D / 2 - 0.45f), new Vector3(1.9f, 0.1f, 0.85f), false);   // so em cima da porta: a placa fica a vista
            stages.Add(varanda.gameObject);
            house.gameObject.AddComponent<Whiskers.HomeUpgrades>().stages = stages.ToArray();
            var it = house.GetComponent<Whiskers.Interior>();   // presos na parede da frente: somem com ela
            it.offInside = it.offInside.Concat(new[] { toldo.gameObject }).Concat(luzes.Cast<Transform>().Select(l => l.gameObject)).ToArray();
        }

        static void FlowerPatchLocal(Transform root, Vector3 at, int i)
        {
            Part(root, "Canteiro", Mat("Canteiro", "#7DB36B"), at + new Vector3(0f, 0.1f, 0f), new Vector3(0.8f, 0.2f, 0.4f));
            Flowers(root, at + new Vector3(0f, 0.2f, 0f), new Vector2(0.35f, 0.15f), 5, i * 17 + 3, i % FlowerKinds.Length, (i + 1) % FlowerKinds.Length, 0.16f);
        }

        // Moita e arvore so nascem onde nasce grama: fora da areia e de tudo que cobre o chao
        // (os mesmos retangulos que tiram a grama). Vaso/varanda (acima do chao) fica.
        static readonly List<string> exNames = new();
        static readonly List<Renderer> exRenderers = new();

        // O ponto (x, z) cai em cima da malha, ou a menos de m metros dela, vista de cima?
        static bool Covers(Renderer r, Vector3 p, float m)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return true;
            var mesh = mf.sharedMesh;
            var v = mesh.vertices; var t = mesh.triangles; var w = r.transform.localToWorldMatrix;
            var q = new Vector2(p.x, p.z);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a3 = w.MultiplyPoint3x4(v[t[i]]), b3 = w.MultiplyPoint3x4(v[t[i + 1]]), c3 = w.MultiplyPoint3x4(v[t[i + 2]]);
                Vector2 a = new(a3.x, a3.z), b = new(b3.x, b3.z), c = new(c3.x, c3.z);
                if (Mathf.Abs(Cross(b - a, c - a)) > 1e-5f)   // parede vista de cima vira linha: so a distancia conta
                {
                    float d1 = Cross(b - a, q - a), d2 = Cross(c - b, q - b), d3 = Cross(a - c, q - c);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) return true;
                }
                if (SegDist(q, a, b) < m || SegDist(q, b, c) < m || SegDist(q, c, a) < m) return true;
            }
            return false;
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static float SegDist(Vector2 q, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(q, a + ab * k);
        }
        static void PlantsOnlyOnGrass(List<Vector4> ex)
        {
            var plants = new List<GameObject>();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name is "Arbusto" or "Arvore" && t.parent != null && t.parent.name != t.name) plants.Add(t.gameObject);
            int gone = 0;
            foreach (var g in plants)
            {
                var p = g.transform.position;
                if (p.y > 0.2f) continue;
                float m = g.name == "Arbusto" ? 0.35f : 0.2f;
                // caixa so filtra; quem decide e a peca de verdade (peca girada tem caixa bem maior que ela)
                int hit = -1;
                for (int i = 0; i < ex.Count && hit < 0; i++)
                {
                    var e = ex[i];
                    if (!(p.x > e.x - m && p.x < e.z + m && p.z > e.y - m && p.z < e.w + m)) continue;
                    if (i >= exRenderers.Count || Covers(exRenderers[i], p, m)) hit = i;
                }
                bool paved = hit >= 0;
                if (!paved && SandAt(p) <= 0.3f) continue;
                treeShade.RemoveAll(s => (new Vector2(s.x, s.y) - new Vector2(p.x, p.z)).sqrMagnitude < 0.01f);
                Object.DestroyImmediate(g);
                gone++;
            }
            Debug.Log($"[Greybox] plantas fora da grama removidas: {gone}");
        }

        // Grama viva (GrassField): sem grama onde qualquer peca do mapa encosta no chao
        // (rua, calcada, caminho, casa, canteiro, fonte). Arvore e arbusto ficam no meio da grama.
        static void Grass(Transform izzy)
        {
            var ex = new List<Vector4>();
            exNames.Clear();
            exRenderers.Clear();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "Mapa" && !root.name.StartsWith("Regiao")) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetComponent<TextMesh>() != null || r.name is "Ground" or "Cerca" or "Letras" or "Grama" or "Limite" or "Arvore" or "Arbusto" or "Flor" or "Mar" or "Areia" or "Folhas caidas" or "Folhas caindo" or "Palmeira" || r.name.StartsWith("Via")) continue;
                    var b = r.bounds;
                    if (b.min.y > 0.3f || b.max.y < -0.1f) continue;
                    ex.Add(new Vector4(b.min.x - 0.15f, b.min.z - 0.15f, b.max.x + 0.15f, b.max.z + 0.15f));
                    exNames.Add(r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name);
                    exRenderers.Add(r);
                }
            }
            ex.AddRange(grassHoles);
            PlantsOnlyOnGrass(ex);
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
            g.area = new Vector4(-26f, -50f, 26f, 52f);
            g.inside = islandGrass;   // so na ilha; rareia chegando na areia
            g.sandPath = sandLines.Select(p => new Vector2(p.x, p.z)).ToArray();
            g.sandHalf = 0.9f;
            g.shade = treeShade.ToArray();
        }

        // Static batching: a Unity junta paredes, moveis e arvores em poucos lotes de desenho.
        // Fora: telhado/fachada dos interiores (trocam de material ao sumir) e textos das placas.
        static void MarkStatic(Transform region)
        {
            var swaps = new HashSet<Renderer>(region.GetComponentsInChildren<Interior>().SelectMany(i => i.roof.Concat(i.walls).Concat(i.upperWalls)));
            foreach (var r in region.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                bool meshLod = mf != null && mf.sharedMesh != null && mf.sharedMesh.lodCount > 1;   // lote estatico prenderia no LOD 0
                bool moves = r.GetComponentInParent<Drift>() != null || r.GetComponentInParent<Ferry>() != null || r.GetComponentInParent<Pennant>() != null || r.GetComponentInParent<Vessel>() != null || r.GetComponentInParent<FishingRod>() != null || r.GetComponentInParent<Gull>() != null || r.GetComponentInParent<Dolphin>() != null || r.GetComponentsInParent<Transform>(true).Any(x => x.name == "Peixe da gaivota") || r.name == "Mar" || r.name is "Mouse" or "Tampa" || r.transform.parent != null && r.transform.parent.name == "Tampa" || r.name.StartsWith("Espuma");   // barco, boia, feixe do farol; em casa, o que mexe com o uso
                if (!swaps.Contains(r) && r.GetComponent<TextMesh>() == null && !meshLod && !moves)
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
                // miudeza (flor, pedrinha, prego, placa pequena) nao lanca sombra: some da passada de sombra, ninguem nota
                if (r is ParticleSystemRenderer) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); continue; }
                if (r is not SkinnedMeshRenderer && r.bounds.size.magnitude < 0.7f) r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Construcao. Coordenadas locais: porta em z = -D/2; yaw gira pra porta olhar a rua.
        static Transform Building(string name, Vector3 pos, float yaw, Material wall, Material roof, bool enterable, Kind kind,
                                  string label = null, string awningHex = null, Material floor = null)
        {
            var root = new GameObject(name).transform;
            root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            root.gameObject.AddComponent<HouseShell>().shell = new Bounds(new Vector3(0f, (H + 1f) / 2f, 0f), new Vector3(W + 0.3f, H + 1f, D + 0.3f));
            bool izzy = label == "Casa da Izzy";   // a dela tem casca propria (IzzyHome, IzzyFacade); as outras ganham o acabamento do Finish
            var pedra = Mat("Embasamento", "#C2B19B");
            var telhado = izzy ? Part(root, "Telhado", roof, new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 0.4f, 0.5f, D + 0.4f)) : null;

            var offInside = new List<GameObject>();
            var doorDecor = new List<GameObject>();
            if (izzy)
            {
                var janelas = new GameObject("Janelas").transform;
                janelas.SetParent(root, false);
                janelas.gameObject.AddComponent<NightLight>();
                foreach (float dx in new[] { -1.8f, 1.8f })
                    Part(janelas, "Brilho", MatUnlit("Glow", "#FFD58A"), new Vector3(dx, 1.7f, -D / 2 - 0.03f), new Vector3(1f, 0.8f, 0.05f), false).GetComponent<Renderer>().enabled = false;
                doorDecor.Add(janelas.gameObject);
            }
            if (kind != Kind.Casa && label != null) offInside.Add(Sign(root, label, awningHex, name == "Padaria" ? 0.47f : 0.52f));
            if (kind != Kind.Casa)
            {
                // calcadinha da loja ate a calcada da rua, caixotes e um vaso na fachada
                // (material proprio: o da rua vira areia conforme a UV, e a calcada da loja saia metade praia)
                Part(root, "Calcada", Mat("CalcadaLoja", "#E3D9C8"), new Vector3(0f, 0f, -D / 2 - 0.7f), new Vector3(W + 0.6f, 0.24f, 1.4f));
                var crate = Mat("Caixote", "#B88A5C");
                Part(root, "Caixote", crate, new Vector3(2.25f, 0.4f, -D / 2 - 0.4f), new Vector3(0.55f, 0.55f, 0.55f));
                if (name.Length % 2 == 0) Part(root, "Caixote", crate, new Vector3(2.3f, 0.9f, -D / 2 - 0.4f), new Vector3(0.42f, 0.42f, 0.42f), false);
                Cyl(root, "Vaso", Mat("Vaso", "#C9746A"), new Vector3(-2.3f, 0.35f, -D / 2 - 0.4f), new Vector3(0.5f, 0.22f, 0.5f), true);
                var plant = Tree(root.TransformPoint(new Vector3(-2.3f, 0.5f, -D / 2 - 0.4f)), null, null, "Arbusto", Mat("Leaf", "#8DBF7A"));
                plant.transform.localScale *= 0.45f;
                plant.transform.SetParent(root, true);
            }
            if (kind == Kind.Casa)
            {
                Flowerbeds(root);
                if (!izzy) Lot(root);   // o dela tem muro e quintal: IzzyFacade e IzzyLot
                foreach (float sx in new[] { -1f, 1f })
                {
                    Tree(root.TransformPoint(new Vector3(sx * (W / 2 + 0.7f), 0f, -D / 2 + 0.6f)), null, null, "Arbusto",
                         Mat(sx < 0 ? "LeafEscura" : "Leaf", sx < 0 ? "#6FA36E" : "#8DBF7A")).transform.SetParent(root, true);
                }
            }

            if (!enterable)
            {
                Part(root, "Corpo", wall, new Vector3(0f, H / 2, 0f), new Vector3(W, H, D));
                Part(root, "Embasamento", pedra, new Vector3(0f, 0.15f, 0f), new Vector3(W + 0.08f, 0.3f, D + 0.08f), false);
                var shell = new List<GameObject>();
                shell.AddRange(Finish(root, name, kind, wall, roof, label, awningHex, false, shell));
                Merge(root, shell, false);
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
                    var c = g.transform.localPosition; var s = g.transform.localScale;
                    Part(root, "Rodape", izzy ? wall : pedra, new Vector3(c.x, 0.15f, c.z), new Vector3(s.x + (izzy ? 0.02f : 0.07f), 0.3f, s.z + (izzy ? 0.02f : 0.07f)), false);
                }

            var extra = new List<GameObject>();
            var tops = izzy ? new List<GameObject> { telhado } : Finish(root, name, kind, wall, roof, label, awningHex, true, extra);

            if (!izzy) { extra = Merge(root, extra, true); tops = Merge(root, tops, false); }

            var it = root.gameObject.AddComponent<Interior>();
            it.displayName = label;
            it.roof = tops.Select(g => g.GetComponent<Renderer>()).ToArray();
            it.walls = walls.Concat(front).Concat(extra).Select(g => g.GetComponent<Renderer>()).ToArray();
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
                    PointLight(root, "Luz da loja", "#FFF1DC", new Vector3(x, 2.6f, 0.3f), 1.9f, 5.5f);   // 3,2 estourava a parede clara do veterinario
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

        static GameObject Sign(Transform root, string text, string hex = "#A9714B", float up = 0.5f)
        {
            var g = new GameObject("Placa").transform;
            g.SetParent(root, false);
            g.localPosition = new Vector3(0f, H + up, -D / 2 - 0.13f);
            g.localRotation = Quaternion.Euler(9f, 0f, 0f);   // presa na fachada, deitada um dedo pra tras: a camera olha de cima
            Part(g, "Moldura", Mat("Toldo" + hex.TrimStart('#'), hex), new Vector3(0f, 0f, 0.03f), new Vector3(text.Length * 0.32f + 0.76f, 0.8f, 0.05f), false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var board = Part(g, "Fundo", Mat("Placa", "#FBF3E6"), Vector3.zero, new Vector3(text.Length * 0.32f + 0.6f, 0.64f, 0.06f), false);
            board.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var t = new GameObject("Texto").AddComponent<TextMesh>();
            t.transform.SetParent(g, false);
            t.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            t.text = text.ToUpperInvariant();
            t.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/Fredoka.ttf");   // a mesma letra da interface
            t.GetComponent<MeshRenderer>().sharedMaterial = SignText(t.font);
            t.fontSize = 64;
            t.characterSize = 0.062f;
            t.fontStyle = FontStyle.Bold;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = HexColor("#4A3530");
            return g.gameObject;
        }

        static Material SignText(Font font)
        {
            string path = $"{MatDir}/Letreiro.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Whiskers/Sign")), path);
            m.mainTexture = font.material.mainTexture; EditorUtility.SetDirty(m);
            return m;
        }

        static void Flowerbeds(Transform root)
        {
            var bed = Mat("Canteiro", "#7DB36B");
            foreach (float sx in new[] { -1f, 1f })
            {
                var c = new Vector3(sx * 1.75f, 0f, -D / 2 - 0.4f);
                Part(root, "Canteiro", bed, c + new Vector3(0f, 0.15f, 0f), new Vector3(1.1f, 0.3f, 0.45f));
                Flowers(root, c + Vector3.up * 0.3f, new Vector2(0.5f, 0.16f), 8, (int)(sx * 3f) + 40, sx < 0f ? 0 : 1, 2 % FlowerKinds.Length, 0.2f);
            }
        }

        // Praca redonda: piso de pedra, fonte no meio, canteiros, bancos virados pra fonte, postes e arvores em volta.
        static void Praca(Vector3 c, Material leaf, Material trunk, float s = 1f)
        {
            var root = new GameObject("Praca").transform;
            var stone = Mat("PedraFonte", "#B8B2AA");   // nao o piso: com a mesma textura a fonte sumia no chao
            Cyl(root, "Piso", Mat("Caminho", "#D9C6A5"), c + new Vector3(0f, 0.03f, 0f), new Vector3(15f * s, 0.03f, 15f * s), true);
            Cyl(root, "Fonte base", stone, c + new Vector3(0f, 0.25f, 0f), new Vector3(3.2f, 0.25f, 3.2f), true);
            Cyl(root, "Fonte agua", Mat("Agua", "#8FD0E8"), c + new Vector3(0f, 0.46f, 0f), new Vector3(2.8f, 0.03f, 2.8f));
            Cyl(root, "Fonte coluna", stone, c + new Vector3(0f, 0.9f, 0f), new Vector3(0.4f, 0.6f, 0.4f));
            var bench = Mat("Banco", "#A9714B");
            var bed = Mat("Canteiro", "#7DB36B");
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, 22.5f + i * 45f, 0f) * Vector3.forward;
                var spot = new GameObject(i % 2 == 0 ? "Banco" : "Canteiro").transform;
                spot.SetParent(root, false);
                spot.SetPositionAndRotation(c + dir * (i % 2 == 0 ? 5.6f : 3.6f) * Mathf.Max(s, 0.8f), Quaternion.LookRotation(-dir));
                if (i is 1 or 7) { CatBed(spot, i == 1 ? "praca_leste" : "praca_norte", "praça"); continue; }   // duas das quatro floreiras sao dos gatos: a Izzy planta
                if (i % 2 == 0)
                {
                    Part(spot, "Banco", bench, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.12f, 0.5f));
                    Part(spot, "Banco encosto", bench, new Vector3(0f, 0.55f, -0.22f), new Vector3(1.6f, 0.45f, 0.08f));
                    spot.gameObject.AddComponent<Bench>();
                }
                else
                {
                    Part(spot, "Canteiro", bed, new Vector3(0f, 0.15f, 0f), new Vector3(1.8f, 0.3f, 0.8f));
                    Flowers(spot, new Vector3(0f, 0.3f, 0f), new Vector2(0.8f, 0.3f), 9, i * 31 + 5, i % FlowerKinds.Length, (i + 2) % FlowerKinds.Length, 0.2f);
                }
            }
            for (int i = 0; i < 4; i++)
                StreetLight(c + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 7f * s, 1000 + i);
            foreach (float ang in new[] { 60f, 90f, 120f, 240f, 270f, 300f })   // leste e oeste; norte e sul sao as ruas
            {
                var tp = c + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * 9.3f * s;
                if (streetVias.Min(v => v.Dist(tp) - v.edge) < 2.3f) continue;   // lado da rua: empurrar jogaria a arvore no piso da praca
                Tree(tp, trunk, leaf).transform.SetParent(root, true);
            }
            foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (g.name.StartsWith("Poste_100")) g.transform.SetParent(root, true);
        }

        static void StreetLight(Vector3 pos, int i)
        {
            var poste = new GameObject($"Poste_{i + 1}");
            poste.transform.position = pos;
            poste.AddComponent<NightLight>();
            // lampiao: base, haste, anel e lanterna (4 colunas, vidro, telhadinho). Apagado = vidro fosco;
            // aceso = "Brilho*" (vidro quente + lampada) ligados pelo NightLight, que pisca ao acender.
            var t = poste.transform;
            var ferro = Mat("Pole", "#3E3B47");
            Cyl(t, "Base", ferro, new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.15f, 0.34f));
            Cyl(t, "Base topo", ferro, new Vector3(0f, 0.36f, 0f), new Vector3(0.22f, 0.06f, 0.22f));
            Cyl(t, "Haste", ferro, new Vector3(0f, 1.65f, 0f), new Vector3(0.12f, 1.3f, 0.12f), true);
            Cyl(t, "Anel", ferro, new Vector3(0f, 2.95f, 0f), new Vector3(0.22f, 0.04f, 0.22f));
            Cyl(t, "Prato", ferro, new Vector3(0f, 3.04f, 0f), new Vector3(0.4f, 0.03f, 0.4f));
            PostShadow(t);
            foreach (var (x, z) in new[] { (-0.17f, -0.17f), (0.17f, -0.17f), (-0.17f, 0.17f), (0.17f, 0.17f) })
                Part(t, "Coluna", ferro, new Vector3(x, 3.33f, z), new Vector3(0.045f, 0.56f, 0.045f), false);
            // lampada apagada la dentro, vista pelo vidro de dia (a acesa "Brilho" cobre de noite)
            var apagada = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            apagada.name = "Lampada";
            Object.DestroyImmediate(apagada.GetComponent<Collider>());
            apagada.GetComponent<Renderer>().sharedMaterial = Mat("LampadaApagada", "#E6E1D6");
            apagada.transform.SetParent(t, false);
            apagada.transform.localPosition = new Vector3(0f, 3.28f, 0f);
            apagada.transform.localScale = Vector3.one * 0.17f;
            var vidro = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/VidroLampiao.mat");
            if (vidro == null || vidro.shader.name != "Whiskers/Glass")
            {
                if (vidro != null) AssetDatabase.DeleteAsset($"{MatDir}/VidroLampiao.mat");
                vidro = new Material(Shader.Find("Whiskers/Glass"));
                AssetDatabase.CreateAsset(vidro, $"{MatDir}/VidroLampiao.mat");
            }
            var vg = Part(t, "Vidro", vidro, new Vector3(0f, 3.33f, 0f), new Vector3(0.32f, 0.52f, 0.32f), false);
            vg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(t, "Brilho vidro", MatUnlit("GlowVidro", "#FFDA94"), new Vector3(0f, 3.33f, 0f), new Vector3(0.33f, 0.53f, 0.33f), false);
            var bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbo.name = "Brilho";
            Object.DestroyImmediate(bulbo.GetComponent<Collider>());
            bulbo.GetComponent<Renderer>().sharedMaterial = MatUnlit("Glow", "#FFF2CF");
            bulbo.transform.SetParent(t, false);
            bulbo.transform.localPosition = new Vector3(0f, 3.3f, 0f);
            bulbo.transform.localScale = Vector3.one * 0.36f;   // fura o vidro aceso: lampada mais clara no miolo
            Part(t, "Tampa", ferro, new Vector3(0f, 3.62f, 0f), new Vector3(0.44f, 0.05f, 0.44f), false);
            Cone(t, "Telhado", ferro, new Vector3(0f, 3.64f, 0f), 0.33f, 0.3f, 4).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var ponta = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ponta.name = "Ponteira";
            Object.DestroyImmediate(ponta.GetComponent<Collider>());
            ponta.GetComponent<Renderer>().sharedMaterial = ferro;
            ponta.transform.SetParent(t, false);
            ponta.transform.localPosition = new Vector3(0f, 3.98f, 0f);
            ponta.transform.localScale = Vector3.one * 0.09f;
            // alcance curto: poca redonda bem embaixo de cada poste, sem virar mancha emendada com o vizinho (pedido 21/12)
            var luz = PointLight(t, "Luz", "#FFC978", new Vector3(0f, 3.0f, 0f), 12f, 4.5f);
            luz.enabled = false;
        }

        // Peca local (caixa) de uma construcao ou movel.
        static GameObject Flat(string name, Material m, Vector3 pos, Vector3 size)
        {
            var g = Box(name, m, pos, size);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        // Sombra do poste numa forma so: a haste de 12 cm some no filtro, e base e colunas nem lancam (MarkStatic).
        static void PostShadow(Transform poste)
        {
            const UnityEngine.Rendering.ShadowCastingMode only = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var ferro = Mat("Pole", "#3E3B47");
            poste.Find("Haste").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Cyl(poste, "Sombra haste", ferro, new Vector3(0f, 1.52f, 0f), new Vector3(0.18f, 1.52f, 0.18f)).GetComponent<Renderer>().shadowCastingMode = only;
            Part(poste, "Sombra lanterna", ferro, new Vector3(0f, 3.33f, 0f), new Vector3(0.36f, 0.6f, 0.36f), false).GetComponent<Renderer>().shadowCastingMode = only;
        }

        static GameObject Part(Transform root, string name, Material m, Vector3 local, Vector3 size, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.SetParent(root, false);
            g.transform.localPosition = local;
            g.transform.localScale = size;
            Soften(g, size);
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
            Object.DestroyImmediate(g.GetComponent<Collider>());   // capsula do Unity: num disco baixo vira uma cupula invisivel
            if (collider) g.AddComponent<MeshCollider>().convex = true;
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
            Care(Sell(Part(p, "Balcao", Mat("Counter", "#8C5A3C"), new Vector3(-1.85f, 0.5f, -0.6f), new Vector3(1.3f, 1f, 0.8f)), "Pet Shop", "caixa", "racao", "sache", "semente_trigo", "semente_aveia", "semente_milho", "semente_catnip", "bolinha", "ratinho", "varinha", "curativo"), CareMenu.Place.PetShop);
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
