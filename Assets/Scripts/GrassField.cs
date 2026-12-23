using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Grama viva: milhares de tufos 3D desenhados direto na GPU (instancing), sem GameObject por tufo.
    // O mapa vira blocos de chunk x chunk metros; so os blocos que a camera ve sao desenhados.
    // Posicoes saem de uma semente fixa: o mesmo campo a cada partida, nada salvo na cena.
    // Tamanho varia por manchas (capim mais alto em umas areas, baixinho em outras) e tufo a tufo.
    public class GrassField : MonoBehaviour
    {
        public Material material;
        public Transform pusher;                 // Izzy: a grama abre quando ela passa
        public float pushRadius = 0.7f;
        public Vector4 area = new(-46f, -50f, 46f, 34f);   // xMin, zMin, xMax, zMax
        public Vector4[] exclude;                // retangulos sem grama (rua, calcada, casa...), mesmo formato
        public Vector2[] inside;                 // contorno (x, z) onde pode ter grama; vazio = area toda
        public float edgeFade = 3.2f;            // metros pra dentro do contorno em que a grama vai rareando ate sumir
        public Vector2[] sandPath;               // trilha de areia (pontos em sequencia): grama rareia chegando nela
        public float sandHalf = 0.9f;
        public Vector3[] shade;                  // (x, z, raio) embaixo das copas: grama rala, folhas caidas aparecem
        public float density = 16f;               // tufos por m2 antes das clareiras
        public float chunk = 8f;
        public float fullRange = 22f;            // ate aqui (da beira do bloco ao alvo da camera) todos os tufos; rareia aos poucos ate 1/4
        public float halfRange = 40f;   // shortcut: tela inteira em densidade cheia no PC; no Switch/celular baixar se o custo da grama pesar
        public int seed = 1234;

        struct Chunk { public Bounds bounds; public Matrix4x4[] tufts; }

        readonly List<Chunk> chunks = new();
        Task planting;
        /// <summary>Todos os tufos no lugar: o Loading espera isso pra mostrar a cidade.</summary>
        public bool Ready => planting == null || planting.IsCompleted;
        readonly Plane[] planes = new Plane[6];
        Mesh mesh;
        RenderParams rp;
        static readonly int PushersId = Shader.PropertyToID("_Pushers"), PusherCountId = Shader.PropertyToID("_PusherCount");
        public float catRadius = 0.45f;
        readonly Vector4[] pushers = new Vector4[8];
        readonly List<Transform> cats = new();
        float catScan;

        Vector3 sortFocus;
        System.Comparison<Transform> byDistance;   // criado uma vez: lambda com captura alocava a cada quadro

        void Awake()
        {
            mesh = TuftMesh();
            // Switch/celular (qualidade Mobile): campo menos denso; os tufos maiores seguram o visual
            if (QualitySettings.names[QualitySettings.GetQualityLevel()] == "Mobile") density *= 0.6f;
            rp = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
            planting = Task.Run(Plant);   // so conta, sem tocar na cena: fora do quadro, o gatinho do carregamento nao para
        }

        void Plant()
        {
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            for (float cx = area.x; cx < area.z; cx += chunk)
                for (float cz = area.y; cz < area.w; cz += chunk)
                {
                    var near = new List<Vector4>();
                    foreach (var e in exclude)
                        if (e.x < cx + chunk && e.z > cx && e.y < cz + chunk && e.w > cz) near.Add(e);
                    var list = new List<Matrix4x4>();
                    int n = Mathf.RoundToInt(chunk * chunk * density);
                    for (int i = 0; i < n; i++)
                    {
                        float x = cx + R() * chunk, z = cz + R() * chunk;
                        if (x > area.z || z > area.w || Inside(near, x, z)) continue;
                        if (inside != null && inside.Length > 2 && !InPolygon(inside, x, z)) continue;
                        // chegando na areia (beira da ilha, trilha): cada vez menos tufos e mais baixos
                        float keep = Thin(x, z);
                        if (keep <= 0f || R() > keep) continue;
                        // clareiras: menos tufos onde o ruido e baixo (campo natural, nao tapete)
                        if (R() > Mathf.PerlinNoise(x * 0.09f + 31f, z * 0.09f + 17f) * 1.9f) continue;
                        float patch = Mathf.PerlinNoise(x * 0.13f + 100f, z * 0.13f + 100f);
                        float s = Mathf.Lerp(0.55f, 1.6f, patch * patch) * (0.75f + 0.5f * R()) * Mathf.Lerp(0.45f, 1f, keep);
                        list.Add(Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(s, s * (0.8f + 0.4f * R()), s)));
                    }
                    // RenderMeshInstanced: ate 1023 por chamada
                    for (int k = 0; k < list.Count; k += 1023)
                        chunks.Add(new Chunk
                        {
                            bounds = new Bounds(new Vector3(cx + chunk / 2, 0.5f, cz + chunk / 2), new Vector3(chunk + 1f, 1.5f, chunk + 1f)),
                            tufts = list.GetRange(k, Mathf.Min(1023, list.Count - k)).ToArray(),
                        });
                }
        }

        // Quem abre grama, moita e flor ao passar: a Izzy e os gatos mais perto dela (ate 8 no total).
        void UpdatePushers(Camera cam)
        {
            if (Time.time >= catScan)   // gato nasce e some (resgate, entrega): relista de vez em quando, nao todo quadro
            {
                catScan = Time.time + 1f;
                cats.Clear();
                foreach (var c in FindObjectsByType<HouseCat>()) cats.Add(c.transform);
                foreach (var c in FindObjectsByType<StreetCat>()) cats.Add(c.transform);
            }
            var focus = pusher != null ? pusher.position : cam.transform.position;
            int n = 0;
            if (pusher != null) pushers[n++] = new Vector4(focus.x, focus.y, focus.z, pushRadius);
            cats.RemoveAll(c => c == null);
            sortFocus = focus;
            cats.Sort(byDistance ??= (a, b) => (a.position - sortFocus).sqrMagnitude.CompareTo((b.position - sortFocus).sqrMagnitude));
            foreach (var c in cats)
            {
                if (n == pushers.Length) break;
                if (!c.gameObject.activeInHierarchy) continue;
                var p = c.position;
                pushers[n++] = new Vector4(p.x, p.y, p.z, catRadius);
            }
            Shader.SetGlobalVectorArray(PushersId, pushers);
            Shader.SetGlobalFloat(PusherCountId, n);
        }

        // 0 = areia (sem grama), 1 = grama cheia
        float Thin(float x, float z)
        {
            float k = 1f;
            if (inside != null && inside.Length > 2) k = Mathf.SmoothStep(0f, 1f, EdgeDist(x, z) / edgeFade);
            if (sandPath != null && sandPath.Length > 1 && k > 0f)
            {
                float m = float.MaxValue;
                foreach (var p in sandPath) m = Mathf.Min(m, (p.x - x) * (p.x - x) + (p.y - z) * (p.y - z));
                k = Mathf.Min(k, Mathf.SmoothStep(0f, 1f, (Mathf.Sqrt(m) - sandHalf * 0.45f) / 1.8f));
            }
            if (shade != null)
                foreach (var s in shade)
                {
                    float d = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.y));
                    if (d < s.z) k = Mathf.Min(k, Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, d / s.z)));
                }
            return k;
        }

        // distancia ate a borda do contorno, em grade de 1 m (o contorno tem centenas de lados)
        readonly Dictionary<(int, int), float> edgeCache = new();
        float EdgeDist(float x, float z)
        {
            var key = (Mathf.FloorToInt(x), Mathf.FloorToInt(z));
            if (edgeCache.TryGetValue(key, out var d)) return d;
            var q = new Vector2(key.Item1 + 0.5f, key.Item2 + 0.5f);
            d = float.MaxValue;
            for (int i = 0, j = inside.Length - 1; i < inside.Length; j = i++)
            {
                var a = inside[j]; var ab = inside[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(q, a + ab * t));
            }
            return edgeCache[key] = d;
        }

        static bool Inside(List<Vector4> rects, float x, float z)
        {
            foreach (var e in rects)
                if (x > e.x && x < e.z && z > e.y && z < e.w) return true;
            return false;
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || material == null || !Ready) return;
            if (planting != null && planting.IsFaulted) { Debug.LogException(planting.Exception); planting = null; }
            UpdatePushers(cam);
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            var focus = pusher != null ? pusher.position : cam.transform.position;
            foreach (var c in chunks)
                if (GeometryUtility.TestPlanesAABB(planes, c.bounds))
                {
                    // tufos sorteados em ordem aleatoria: desenhar so o comeco da lista rareia por igual
                    // distancia ate a beira do bloco (nao o centro) e rareio gradual: sem tufos pipocando perto da Izzy
                    float d = Mathf.Sqrt(c.bounds.SqrDistance(new Vector3(focus.x, c.bounds.center.y, focus.z)));
                    int n = Mathf.CeilToInt(c.tufts.Length * Mathf.Lerp(1f, 0.25f, Mathf.InverseLerp(fullRange, halfRange, d)));
                    if (n == 0) continue;
                    rp.worldBounds = c.bounds;
                    Graphics.RenderMeshInstanced(rp, mesh, 0, c.tufts, n);
                }
        }

        // Tufo: 9 fios afinados, 2 segmentos cada (dobra suave), abertos em leque e cruzados.
        // uv.y = altura no fio (o shader so mexe da metade pra cima).
        static Mesh TuftMesh()
        {
            var rnd = new System.Random(7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            const int blades = 9;
            for (int b = 0; b < blades; b++)
            {
                float a = b * Mathf.PI * 2f / blades + R(-0.3f, 0.3f);
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var root = outward * R(0.03f, 0.2f);   // raizes espalhadas: touceira, nao estrela
                float h = R(0.24f, 0.5f), w = R(0.07f, 0.11f);   // largo e aberto: da camera alta o fio precisa ter area
                float face = a + R(0.6f, 2.5f);
                var side = new Vector3(-Mathf.Sin(face), 0f, Mathf.Cos(face)) * (w / 2f);
                var lean = outward * R(0.05f, 0.16f);
                var mid = root + Vector3.up * (h * 0.55f) + lean * 0.2f;   // curva: a ponta tomba mais que o meio
                int i0 = v.Count;
                v.AddRange(new[] { root - side, root + side, mid - side * 0.6f, mid + side * 0.6f, root + Vector3.up * h + lean });
                uv.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.55f), new Vector2(1f, 0.55f), new Vector2(0.5f, 1f) });
                t.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0 + 4, i0 + 3 });
            }
            var m = new Mesh { name = "Tufo de grama" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.SetNormals(v.ConvertAll(_ => Vector3.up));
            m.bounds = new Bounds(new Vector3(0f, 0.3f, 0f), new Vector3(1.2f, 1f, 1.2f));   // folga pro vento
            return m;
        }

        static bool InPolygon(Vector2[] poly, float x, float z)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > z) != (poly[j].y > z) && x < (poly[j].x - poly[i].x) * (z - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }
    }
}
