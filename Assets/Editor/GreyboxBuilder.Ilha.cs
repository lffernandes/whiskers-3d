using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // O que preenche o Ninho do Farol: lotes fechados das casas e os cantinhos (mirante, fogueira, horta, piquenique, praia).
    // Modelos em Art/ilha_build.py -> Assets/Art/Ilha. Cada canto e uma cena pequena com motivo; nada de enfeite sorteado.
    public static partial class GreyboxBuilder
    {
        const float IslandRX = 25.5f, IslandRZ = 42f;   // raios da ilha: os mesmos do Sound.Island

        static readonly Dictionary<string, string> IslandColors = new()
        {
            ["IlhaMadeira"] = "#B98A5E", ["IlhaEscura"] = "#7A5640", ["IlhaClara"] = "#E9D9BC", ["IlhaFerro"] = "#4A4550", ["IlhaVermelho"] = "#C9574A", ["IlhaAzul"] = "#5F8FB4", ["IlhaVerde"] = "#6F9C74", ["IlhaCreme"] = "#F6EEDF",
            ["IlhaMostarda"] = "#E3A92F", ["IlhaTerra"] = "#7B5A45", ["IlhaFolha"] = "#7FB069", ["IlhaFolhaEscura"] = "#5B8C57", ["IlhaTomate"] = "#D9523F", ["IlhaAbobora"] = "#E58A3A", ["IlhaCorda"] = "#D8C39A", ["IlhaPalha"] = "#E2C27A", ["IlhaRosa"] = "#E59AAE",
            ["IlhaPedra"] = "#A9A29A", ["IlhaCinza"] = "#5E5660", ["IlhaBorracha"] = "#3B3740",
        };

        // Modelo da ilha no lugar, com caixas de colisao simples (centro, tamanho) no referencial dele.
        static Transform Thing(Transform parent, string model, Vector3 pos, float yaw, params (Vector3 c, Vector3 size)[] blocks)
        {
            var t = Child(parent, model); t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Model($"Assets/Art/Ilha/{model}.fbx", t, IslandColors);
            foreach (var (c, size) in blocks) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = size; }
            return t;
        }

        // ---------- cercas e lotes ----------

        // Cerca de ripas entre dois pontos locais, em qualquer direcao: moirao com pinha nas pontas e a cada 2 m, ripas de topo cortado e duas travessas.
        // Uma malha por trecho; colisao numa caixa so.
        static void Fence(Transform root, Vector3 from, Vector3 to)
        {
            var m = Mat("Cerca", "#F3EBDD"); var d = to - from; float len = d.magnitude;
            var run = Child(root, "Cerca"); run.localPosition = from; run.localRotation = Quaternion.LookRotation(d);
            var parts = new List<GameObject>(); void Add(GameObject g) => parts.Add(g);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / 2f)); float bay = len / bays;
            for (int b = 0; b <= bays; b++)
            {
                Add(Part(run, "Ripa", m, new Vector3(0f, 0.4f, b * bay), new Vector3(0.12f, 0.8f, 0.12f), false));
                Add(Part(run, "Ripa", m, new Vector3(0f, 0.82f, b * bay), new Vector3(0.17f, 0.05f, 0.17f), false));
                Add(Ball(run, "Ripa", m, new Vector3(0f, 0.89f, b * bay), 0.12f));
                if (b == bays) break;
                int n = Mathf.Max(1, Mathf.RoundToInt(bay / 0.21f));
                for (int i = 1; i < n; i++)
                {
                    float z = (b + i / (float)n) * bay;
                    Add(Part(run, "Ripa", m, new Vector3(0.035f, 0.35f, z), new Vector3(0.03f, 0.6f, 0.1f), false));
                    Add(Tilt(Part(run, "Ripa", m, new Vector3(0.035f, 0.65f, z), new Vector3(0.03f, 0.07f, 0.07f), false), 45f, 0f, 0f));   // ponta em losango
                }
                foreach (float y in new[] { 0.2f, 0.5f }) Add(Part(run, "Ripa", m, new Vector3(-0.005f, y, (b + 0.5f) * bay), new Vector3(0.045f, 0.07f, bay), false));
            }
            foreach (var g in Merge(run, parts, false)) { g.name = "Cerca"; g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On; }
            var stop = run.gameObject.AddComponent<BoxCollider>(); stop.center = new Vector3(0f, 0.5f, len / 2f); stop.size = new Vector3(0.2f, 1f, len + 0.12f);
        }

        // Folha do portao de madeira, aberta pra dentro. Local: dobradica na origem, folha pra -x.
        static void Gate(Transform root, Vector3 at, float open)
        {
            var m = Mat("Cerca", "#F3EBDD"); var g = Child(root, "Cerca portao"); g.localPosition = at; g.localRotation = Quaternion.Euler(0f, open, 0f);
            var parts = new List<GameObject>();
            for (int i = 0; i < 7; i++) parts.Add(Part(g, "Ripa", m, new Vector3(-0.12f - i * 0.2f, 0.37f + 0.1f * Mathf.Sin(i / 6f * Mathf.PI), 0f), new Vector3(0.1f, 0.62f + 0.2f * Mathf.Sin(i / 6f * Mathf.PI), 0.03f), false));
            foreach (float y in new[] { 0.2f, 0.52f }) parts.Add(Part(g, "Ripa", m, new Vector3(-0.72f, y, 0.03f), new Vector3(1.36f, 0.07f, 0.035f), false));
            parts.Add(Tilt(Part(g, "Ripa", m, new Vector3(-0.72f, 0.36f, 0.03f), new Vector3(1.32f, 0.06f, 0.03f), false), 0f, 0f, 14f));
            foreach (var p in Merge(g, parts, false)) p.name = "Cerca";
        }

        const float LotHalf = W / 2 + 1.75f, LotFront = -D / 2 - 1.7f, LotBack = D / 2 + 2f, GateHalf = 0.8f;
        // Lote de casa comum: cerca nos quatro lados, portao aberto na direcao da porta.
        static void Lot(Transform house)
        {
            Vector3 P(float x, float z) => new(x, 0f, z);
            Fence(house, P(-LotHalf, LotFront), P(-GateHalf, LotFront)); Fence(house, P(GateHalf, LotFront), P(LotHalf, LotFront));
            Fence(house, P(LotHalf, LotFront), P(LotHalf, LotBack)); Fence(house, P(LotHalf, LotBack), P(-LotHalf, LotBack)); Fence(house, P(-LotHalf, LotBack), P(-LotHalf, LotFront));
            Gate(house, P(GateHalf, LotFront), 98f);
        }

        // ---------- cantinhos ----------

        static void Seat(Transform parent, Vector3 pos, float yaw)
        {
            var s = Child(parent, "Banco"); s.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Material wood = Mat("Banco", "#A9714B"), iron = Mat("Pole", "#4A4550");
            for (int i = 0; i < 3; i++) Part(s, "Banco", wood, new Vector3(0f, 0.31f, -0.15f + i * 0.17f), new Vector3(1.5f, 0.05f, 0.145f), false);
            for (int i = 0; i < 2; i++) Tilt(Part(s, "Banco encosto", wood, new Vector3(0f, 0.55f + i * 0.17f, -0.27f - i * 0.035f), new Vector3(1.5f, 0.14f, 0.04f), false), -12f, 0f, 0f);
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                Part(s, "Pe", iron, new Vector3(x, 0.15f, 0.17f), new Vector3(0.06f, 0.3f, 0.06f), false); Part(s, "Pe", iron, new Vector3(x, 0.28f, 0f), new Vector3(0.06f, 0.04f, 0.48f), false);
                Tilt(Part(s, "Pe", iron, new Vector3(x, 0.4f, -0.24f), new Vector3(0.06f, 0.82f, 0.05f), false), -12f, 0f, 0f);
            }
            var c = s.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, 0.17f, 0f); c.size = new Vector3(1.6f, 0.34f, 0.5f);
            var e = s.gameObject.AddComponent<BoxCollider>(); e.center = new Vector3(0f, 0.55f, -0.27f); e.size = new Vector3(1.6f, 0.5f, 0.1f);
            s.gameObject.AddComponent<Bench>();
        }

        static void FlowerBarrel(Transform parent, Vector3 pos, int seed)
        {
            var b = Thing(parent, "Barril", pos, seed * 47 % 360, (new Vector3(0f, 0.23f, 0f), new Vector3(0.6f, 0.46f, 0.6f)));
            Flowers(b, new Vector3(0f, 0.4f, 0f), new Vector2(0.22f, 0.22f), 13, seed * 19 + 3, seed % FlowerKinds.Length, (seed + 2) % FlowerKinds.Length, 0.26f);
        }

        const float SignSlant = 45f;   // a camera olha sempre pro norte: tabua mais virada que isso ficaria de quina e a palavra sumiria

        // Tabuas do poste de rumos, cada uma virada pro lugar que indica e escrita dos dois lados.
        // As que vao pro fundo ficam em cima e as que vem pra camera embaixo: uma nao tapa a outra.
        static void Boards(Transform post, params (string word, string color, Vector3 at)[] places)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/Fredoka.ttf"); float y = 2.75f; post.gameObject.AddComponent<FadesWhole>();   // a de baixo passa por cima da cabeca da Izzy
            foreach (var (word, color, at) in places.OrderByDescending(p => (p.at - post.position).normalized.z))
            {
                var d = at - post.position; float side = d.x < 0f ? -1f : 1f, slant = Mathf.Clamp(Mathf.Atan2(d.z, Mathf.Abs(d.x)) * Mathf.Rad2Deg, -SignSlant, SignSlant);
                var board = Child(post, "Rumo " + word); board.position = post.position + Vector3.up * y; board.rotation = Quaternion.Euler(0f, -slant * side, 0f) * Quaternion.Euler(14f, 0f, 0f);   // um dedo deitada pra tras, como os letreiros
                var wood = Child(board, "Tabua"); wood.localRotation = Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f); Model($"Assets/Art/Ilha/Rumo{color}.fbx", wood, IslandColors);
                foreach (float face in new[] { -1f, 1f })
                {
                    var t = new GameObject("Letras").AddComponent<TextMesh>(); t.transform.SetParent(board, false);
                    t.transform.localPosition = new Vector3(side * 0.74f, 0f, face * 0.05f); t.transform.localRotation = Quaternion.Euler(0f, face > 0f ? 180f : 0f, 0f);
                    t.text = word; t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = SignText(font); t.fontSize = 64; t.characterSize = 0.044f; t.fontStyle = FontStyle.Bold;
                    t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = HexColor(color is "Azul" or "Vermelho" ? "#FFF8EA" : "#4A3530");
                }
                y -= 0.4f;
            }
        }

        // Os cantos de fora dos lotes. Reserva o lugar em "taken" antes: arvore e pedra sorteadas nao nascem em cima.
        static void Corners(Via rua, Vector3 praca, Material trunk, Material leaf)
        {
            var root = new GameObject("Cantinhos").transform;
            Vector3 At(float x, float z, float r) { var p = new Vector3(x, 0f, z); taken.Add((p, r)); return p; }
            (Vector3, Vector3) B(float x, float y, float z, float w, float h, float d) => (new Vector3(x, y, z), new Vector3(w, h, d));

            // fim da rua, ao norte: mirante com luneta, dois bancos olhando o mar e barris
            var end = rua.At(rua.SAtZ(IslandCenter.z + RZ - 8.5f)); var m = At(end.x, end.z + 1.4f, 4f);
            Cyl(root, "Mirante", Mat("Caminho", "#D9C6A5"), m + Vector3.up * 0.02f, new Vector3(5.6f, 0.03f, 5.6f), true);
            Thing(root, "Luneta", m + new Vector3(0f, 0.05f, 1.7f), 0f, B(0f, 0.6f, 0f, 0.3f, 1.2f, 0.3f));
            foreach (float s in new[] { -1f, 1f }) { Seat(root, m + new Vector3(s * 1.75f, 0.05f, 0.1f), s * -14f); FlowerBarrel(root, m + new Vector3(s * 2.35f, 0.05f, 1.45f), s < 0f ? 1 : 3); }

            // praia do leste, ao lado do pier: fogueira com troncos e a canoa virada
            var side = Vector3.Cross(Vector3.up, pierDir).normalized; var fire = pierStart - pierDir * 4.9f + Vector3.forward * 7.5f;   // o tronco de fora fica acima da linha da onda
            At(fire.x, fire.z, 2.6f);
            var fogueira = Thing(root, "Fogueira", fire, 20f, B(0f, 0.2f, 0f, 1f, 0.4f, 1f), B(0f, 0.17f, -1.35f, 1.5f, 0.34f, 0.34f), B(-1.3f, 0.17f, 0.35f, 0.6f, 0.34f, 1.2f), B(1.3f, 0.17f, 0.3f, 0.6f, 0.34f, 1.2f));
            Fire(fogueira);
            var boat = pierStart - pierDir * 2.2f - Vector3.forward * 5.5f; At(boat.x, boat.z, 2.4f);
            Thing(root, "Canoa", boat, 24f, B(0f, 0.35f, 0f, 1.2f, 0.7f, 3.4f));

            // praia do sul: guarda-sol, espreguicadeira e toalha. Le como lugar de ficar, nao como deposito
            var sun = Toward(Rim(Mathf.PI * 1.36f), -4.6f); At(sun.x, sun.z, 2.3f);
            Thing(root, "GuardaSol", sun, 200f, B(0f, 1f, 0f, 0.2f, 2f, 0.2f), B(-0.95f, 0.35f, 0f, 0.7f, 0.7f, 1.1f));

            // gramado do sudeste, atras da praca: mesa de piquenique debaixo da arvore
            var pic = At(praca.x + 3.6f, praca.z - 8.4f, 2.8f);
            Thing(root, "Piquenique", pic, 24f, B(0f, 0.4f, 0f, 1.8f, 0.8f, 0.8f), B(0f, 0.22f, 0.73f, 1.8f, 0.44f, 0.3f), B(0f, 0.22f, -0.73f, 1.8f, 0.44f, 0.3f));
            Tree(pic + new Vector3(2.4f, 0f, 1.9f), trunk, leaf, "Arvore_Redonda").transform.SetParent(root, true);

            // horta da ilha, entre a Izzy e a vizinha: dois canteiros altos e o carrinho
            var h = rua.At(rua.SAtZ(-5.6f)) + Via.Normal(rua.Tangent(rua.SAtZ(-5.6f))) * 9.4f; At(h.x, h.z, 3f);
            Cyl(root, "Horta piso", Mat("Caminho", "#D9C6A5"), h + Vector3.up * 0.01f, new Vector3(4.9f, 0.02f, 4.3f), true);
            Thing(root, "Horta0", h + new Vector3(-0.1f, 0f, 0.85f), 0f, B(0f, 0.2f, 0f, 2.1f, 0.4f, 1.1f));
            Thing(root, "Horta1", h + new Vector3(0.1f, 0f, -0.85f), 0f, B(0f, 0.2f, 0f, 2.1f, 0.4f, 1.1f));
            Thing(root, "Carrinho", h + new Vector3(1.75f, 0f, 0.1f), 35f, B(0f, 0.3f, 0f, 0.6f, 0.6f, 1.5f));

            // gramado do noroeste, atras do mercado: laguinho com vitoria-regia e um banco
            Pond(root, At(-14.5f, 26.5f, 4.4f));
            Seat(root, new Vector3(-10.9f, 0f, 27.4f), 256f);

            // gramado do nordeste: pomar de quatro macieiras com os caixotes da colheita
            var o = At(10.6f, 28.6f, 4.6f);
            foreach (var (x, z, k) in new[] { (-0.9f, -2.6f, 1), (2.4f, -2.2f, 2), (-0.6f, 1.6f, 3) })
            {
                var p = o + new Vector3(x, 0f, z); var a = Tree(p, trunk, leaf, "Arvore_Redonda", Mat("Leaf", "#8DBF7A")); a.transform.SetParent(root, true); a.transform.localScale *= 0.82f;
                // maca presa na folhagem de verdade: o ponto mais de fora da copa em cada direcao
                var fruit = Child(root, "Macas"); fruit.position = a.transform.position; var parts = new List<GameObject>();
                var crown = a.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v) - fruit.position)).Where(v => v.y > 1.5f).ToList();
                var mid = new Vector3(crown.Average(v => v.x), crown.Average(v => v.y), crown.Average(v => v.z));
                for (int i = 0; i < 16; i++)
                {
                    float t = i * 2.4f + k; var dir = new Vector3(Mathf.Cos(t), i % 4 * 0.3f - 0.45f, Mathf.Sin(t)).normalized;
                    var tip = crown.OrderByDescending(v => Vector3.Dot((v - mid).normalized, dir)).Take(12).OrderByDescending(v => (v - mid).sqrMagnitude).First();
                    parts.Add(Ball(fruit, "Maca", Mat("Maca", "#D2473C"), mid + (tip - mid) * 0.8f, 0.14f));
                }
                Merge(fruit, parts, false); fruit.SetParent(a.transform, true);   // some junto se a arvore for retirada
            }
            foreach (var (x, z, turn) in new[] { (0.1f, 0.1f, 12f), (0.75f, -0.35f, -20f) })
            {
                var c = Child(root, "Caixote de macas"); c.SetPositionAndRotation(o + new Vector3(x, 0f, z), Quaternion.Euler(0f, turn, 0f)); var parts = new List<GameObject>(); var wood = Mat("Caixote", "#B88A5C");
                for (int i = 0; i < 3; i++) foreach (float s in new[] { -1f, 1f }) { parts.Add(Part(c, "Ripa", wood, new Vector3(0f, 0.07f + i * 0.12f, s * 0.2f), new Vector3(0.6f, 0.095f, 0.025f), false)); parts.Add(Part(c, "Ripa", wood, new Vector3(s * 0.29f, 0.07f + i * 0.12f, 0f), new Vector3(0.025f, 0.095f, 0.4f), false)); }
                for (int i = 0; i < 12; i++) parts.Add(Ball(c, "Maca", Mat("Maca", "#D2473C"), new Vector3(-0.21f + i % 4 * 0.14f, 0.32f + i % 3 * 0.02f, -0.12f + i / 4 * 0.12f), 0.135f));
                Merge(c, parts, false); var b = c.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.2f, 0f); b.size = new Vector3(0.62f, 0.4f, 0.44f);
            }

            // na rua: placa de rumos na entrada da trilha do pier e bancos fora da calcada, onde sobra gramado
            var (sign, _) = Beside(rua, rua.SAtZ(pierStart.z) - 2.4f, -1, rua.edge + 0.45f);
            // o pet shop fica quase reto pro sul: a tabua segue a rua, que e o caminho ate la
            Boards(Thing(root, "Rumos", sign, 0f, B(0f, 1.5f, 0f, 0.3f, 3f, 0.3f)), ("Píer", "Azul", pierStart), ("Mercado", "Mostarda", GameObject.Find("Mercado").transform.position),
                ("Pet shop", "Vermelho", rua.At(rua.SAtZ(sign.z - 6f))));
            foreach (var (z, s) in new[] { (-27f, 1), (-10.5f, -1), (24f, -1) })
            {
                var (p, yaw) = Beside(rua, rua.SAtZ(z), s, rua.edge + 0.5f);
                Seat(root, p, yaw + 180f); taken.Add((p, 1.2f));
                FlowerBarrel(root, p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(1.2f, 0f, 0f), (int)Mathf.Abs(z));
            }
        }

        // Lago pequeno: agua numa forma irregular, beira de pedras, folhas de vitoria-regia com flor e taboas.
        static void Pond(Transform parent, Vector3 c)
        {
            var root = Child(parent, "Laguinho"); root.position = c; const int n = 40;
            float R(float a) => 2.5f * (1f + 0.13f * Mathf.Sin(2f * a + 0.6f) + 0.07f * Mathf.Sin(3f * a + 2f));
            Vector3 P(float a, float k, float y) => new(Mathf.Cos(a) * R(a) * k * 1.15f, y, Mathf.Sin(a) * R(a) * k * 0.85f);
            void Sheet(string name, Material m, float k, float y)
            {
                var v = new List<Vector3> { c + Vector3.up * y }; var t = new List<int>(); var uv = new List<Vector2> { Vector2.zero };
                for (int i = 0; i < n; i++) { v.Add(c + P(i * Mathf.PI * 2f / n, k, y)); uv.Add(Vector2.zero); t.AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i }); }
                var g = MeshObject(name, m, v, t, uv); g.transform.SetParent(root, true); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Sheet("Lago beira", Mat("LagoBeira", "#A98F6E"), 1.06f, 0.012f); Sheet("Lago raso", Mat("LagoRaso", "#8CCBC6", painted: false), 0.97f, 0.022f); Sheet("Lago fundo", Mat("LagoFundo", "#5FA9B5", painted: false), 0.66f, 0.03f);
            for (int i = 0; i < 19; i++) { int h = Hash(i, 7f); if (i % 6 == 4) continue; Rock(c + P(i * Mathf.PI * 2f / 19f, 1.04f, 0f), 0.34f + h % 4 * 0.09f, h, false).transform.SetParent(root, true); }
            var pad = Mat("VitoriaRegia", "#6FA25C"); var parts = new List<GameObject>();
            foreach (var (a, k, d) in new[] { (0.5f, 0.55f, 0.62f), (0.95f, 0.72f, 0.42f), (2.6f, 0.5f, 0.56f), (3.1f, 0.74f, 0.4f), (4.5f, 0.6f, 0.5f), (5.3f, 0.35f, 0.36f) })
            {
                parts.Add(Cyl(root, "Folha", pad, P(a, k, 0.045f), new Vector3(d, 0.012f, d)));
                parts.Add(Cyl(root, "Folha", Mat("VitoriaClara", "#8DBB72"), P(a, k, 0.058f), new Vector3(d * 0.8f, 0.004f, d * 0.8f)));
            }
            foreach (var (a, k) in new[] { (0.5f, 0.55f), (2.6f, 0.5f), (4.5f, 0.6f) })
                for (int i = 0; i < 9; i++) { float t = i * 0.7f, r = i < 6 ? 0.075f : 0.035f; var b = Ball(root, "Petala", Mat(i < 6 ? "NinfeiaRosa" : "NinfeiaMiolo", i < 6 ? "#F2B6C8" : "#F6DE9A"), P(a, k, i < 6 ? 0.1f : 0.14f) + new Vector3(Mathf.Cos(t * 1.5f) * r, 0f, Mathf.Sin(t * 1.5f) * r), 0.1f); b.transform.localScale = new Vector3(0.09f, 0.1f, 0.09f); parts.Add(b); }
            foreach (float a0 in new[] { 1.7f, 5.9f })
                for (int i = 0; i < 8; i++)
                {
                    float a = a0 + (i - 4) * 0.075f, h = 0.75f + i * 37 % 5 * 0.12f; var p = P(a, 0.92f + i % 3 * 0.04f, 0f);
                    parts.Add(Tilt(Cyl(root, "Taboa", Mat("TaboaHaste", "#7E9E5B"), p + Vector3.up * h / 2f, new Vector3(0.028f, h / 2f, 0.028f)), i % 3 * 4f - 4f, 0f, i % 2 * 6f - 3f));
                    if (i % 2 == 0) parts.Add(Cyl(root, "Taboa", Mat("TaboaPonta", "#7A4F35"), p + Vector3.up * h, new Vector3(0.075f, 0.11f, 0.075f)));
                }
            Merge(root, parts, false);
            var stop = new GameObject("Lago limite").AddComponent<CapsuleCollider>(); stop.transform.SetParent(root, false); stop.radius = 2.25f; stop.height = 5.5f; stop.direction = 0;
        }

        // ---------- poeira e areia dos passos ----------

        static Material PuffMat(string name, Texture2D tex)
        {
            string path = $"{MatDir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(m);
            return m;
        }
        // Bolinha macia de sopro: miolo cheio, borda sumindo, com um pouco de relevo pra nao parecer disco.
        static Texture2D PuffTex()
        {
            const string path = "Assets/Greybox/Meshes/Sopro.asset"; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (t != null) return t;
            const int n = 64; t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Sopro", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v) + (Mathf.PerlinNoise(x * 0.11f, y * 0.11f) - 0.5f) * 0.35f;
                    float a = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(r)); t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply(true); AssetDatabase.CreateAsset(t, path); return t;
        }
        static ParticleSystem Kicked(Transform izzy, string name, string hex, float alpha, Vector2 size, Vector2 life, float grow, float gravity, int max)
        {
            var go = Child(izzy, name).gameObject; var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max; main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y); main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); main.gravityModifier = gravity;
            var c = HexColor(hex); c.a = alpha; main.startColor = new ParticleSystem.MinMaxGradient(c * 0.94f, c);
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, grow)));
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(gravity > 0f ? 1f : 0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(gravity > 0f ? 1f : 0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (gravity <= 0f) { var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 0.05f; drag.dampen = 0.12f; }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = PuffMat("Sopro", PuffTex()); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }
        static void KickUp(GameObject izzy)
        {
            var f = izzy.GetComponent<Footsteps>(); var t = izzy.transform;
            f.dust = Kicked(t, "Poeira", "#F6E4C2", 0.8f, new Vector2(0.26f, 0.42f), new Vector2(0.6f, 1.05f), 2.4f, 0f, 90);
            f.sand = Kicked(t, "Sopro de areia", "#DDB273", 0.6f, new Vector2(0.22f, 0.36f), new Vector2(0.5f, 0.85f), 2.2f, 0f, 60);
            f.grains = Kicked(t, "Graos de areia", "#B5894E", 1f, new Vector2(0.055f, 0.1f), new Vector2(0.45f, 0.75f), 0.8f, 0.9f, 220);
        }
    }
}
