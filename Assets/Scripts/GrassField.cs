using System.Collections.Generic;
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
        public float density = 16f;               // tufos por m2 antes das clareiras
        public float chunk = 8f;
        public int seed = 1234;

        struct Chunk { public Bounds bounds; public Matrix4x4[] tufts; }

        readonly List<Chunk> chunks = new();
        readonly Plane[] planes = new Plane[6];
        Mesh mesh;
        RenderParams rp;
        static readonly int PusherId = Shader.PropertyToID("_GrassPusher");

        void Awake()
        {
            mesh = TuftMesh();
            rp = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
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
                        // clareiras: menos tufos onde o ruido e baixo (campo natural, nao tapete)
                        if (R() > Mathf.PerlinNoise(x * 0.09f + 31f, z * 0.09f + 17f) * 1.9f) continue;
                        float patch = Mathf.PerlinNoise(x * 0.13f + 100f, z * 0.13f + 100f);
                        float s = Mathf.Lerp(0.55f, 1.6f, patch * patch) * (0.75f + 0.5f * R());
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

        static bool Inside(List<Vector4> rects, float x, float z)
        {
            foreach (var e in rects)
                if (x > e.x && x < e.z && z > e.y && z < e.w) return true;
            return false;
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || material == null) return;
            if (pusher != null) Shader.SetGlobalVector(PusherId, new Vector4(pusher.position.x, pusher.position.y, pusher.position.z, pushRadius));
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            foreach (var c in chunks)
                if (GeometryUtility.TestPlanesAABB(planes, c.bounds))
                {
                    rp.worldBounds = c.bounds;
                    Graphics.RenderMeshInstanced(rp, mesh, 0, c.tufts);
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
    }
}
