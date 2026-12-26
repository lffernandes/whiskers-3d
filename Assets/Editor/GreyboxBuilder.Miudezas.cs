using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Miudezas do chao (GroundCover): onde nascem, malhas e cores. Semente fixa: o mesmo jardim a cada geracao.
    public static partial class GreyboxBuilder
    {
        /// <summary>Quanto o lugar pede miudeza: cheio encostado em muro, calcada e canteiro, ralo no gramado aberto.</summary>
        public static float CoverWeight(float edge) => Mathf.Lerp(1f, 0.06f, Mathf.SmoothStep(0f, 1f, (edge - 0.1f) / 1.5f));

        /// <summary>Distancia ate o retangulo (x0, z0, x1, z1); 0 dentro dele.</summary>
        public static float RectDist(Vector4 e, float x, float z) =>
            new Vector2(Mathf.Max(e.x - x, 0f, x - e.z), Mathf.Max(e.y - z, 0f, z - e.w)).magnitude;

        // edge(x, z): metros ate a beira mais perto (parede, calcada, trilha); negativo = proibido.
        static void Cover(Rect area, System.Func<float, float, float> edge, bool forest)
        {
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var keepOut = Object.FindObjectsByType<StreetCat>(FindObjectsInactive.Include).Select(c => c.transform.position)
                .Concat(Object.FindObjectsByType<HouseCat>(FindObjectsInactive.Include).Select(c => c.transform.position)).ToArray();   // o gato se le contra chao limpo
            List<Vector4> clover = new(), white = new(), lilac = new(), stones = new();
            const float cell = 0.36f;
            for (float gx = area.xMin; gx < area.xMax; gx += cell)
                for (float gz = area.yMin; gz < area.yMax; gz += cell)
                {
                    float x = gx + R(0f, cell), z = gz + R(0f, cell), roll = R(0f, 1f), size = R(0.75f, 1.25f), turn = R(0f, 360f);
                    float d = edge(x, z);
                    if (d < 0f) continue;
                    float w = CoverWeight(d);
                    foreach (var t in treeShade) w = Mathf.Max(w, 0.8f * (1f - Mathf.SmoothStep(0f, 1f, (Vector2.Distance(new(x, z), new(t.x, t.y)) - 0.4f) / 1.3f)));
                    if (System.Array.Exists(keepOut, p => new Vector2(p.x - x, p.z - z).sqrMagnitude < 1.44f)) continue;
                    float patch = Mathf.PerlinNoise(x * 0.5f + 40f, z * 0.5f + 70f), hue = Mathf.PerlinNoise(x * 0.21f + 9f, z * 0.21f + 3f);
                    var at = new Vector4(x, z, turn, size);
                    if (d < 0.45f && roll < 0.10f) stones.Add(at);
                    else if (roll < 0.62f * w * Mathf.InverseLerp(0.35f, 0.6f, patch)) clover.Add(at);
                    else if (roll > 1f - 0.34f * w * Mathf.InverseLerp(0.5f, 0.72f, patch)) (hue > 0.5f ? lilac : white).Add(at);
                }
            // sorteados em ordem de varredura: embaralha pra densidade menor rarear por igual
            Vector4[] Mix(List<Vector4> l) => l.OrderBy(_ => rnd.Next()).ToArray();
            string leaf = forest ? "#3F6B4E" : "#4F8A4A", tip = forest ? "#7FB08A" : "#A5CF7C";
            var g = new GameObject("Miudezas do chao").AddComponent<GroundCover>();
            g.kinds = new[]
            {
                new GroundCover.Kind { name = "Trevo", mesh = CoverMesh("Trevo", Clover), material = CoverMat("Trevo" + (forest ? "Mata" : ""), leaf, tip, 0.04f), at = Mix(clover) },
                new GroundCover.Kind { name = "Florzinha branca", mesh = CoverMesh("Florzinha", Daisies), material = CoverMat("FlorzinhaBranca", "#5F9450", "#F6EFDC", 0.1f), at = Mix(white) },
                new GroundCover.Kind { name = "Florzinha lilas", mesh = CoverMesh("Florzinha", Daisies), material = CoverMat("FlorzinhaLilas", "#5F9450", "#B9A0DA", 0.1f), at = Mix(lilac) },
                new GroundCover.Kind { name = "Pedrinha", mesh = CoverMesh("Pedrinha", Pebbles), material = CoverMat("Pedrinha", "#8F8593", "#D6CCC0", 0f), at = Mix(stones) },
            };
            Debug.Log($"[Greybox] miudezas: {clover.Count} trevos, {white.Count + lilac.Count} florzinhas, {stones.Count} pedrinhas");
        }

        static Material CoverMat(string name, string low, string high, float wind)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Grass")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Grass");
            m.SetColor("_BaseColor", HexColor(low)); m.SetColor("_TipColor", HexColor(high));
            m.SetFloat("_ColorFromX", 1f); m.SetFloat("_WindStrength", wind);
            m.SetFloat("_ShrinkFrom", 20f); m.SetFloat("_ShrinkTo", 30f);
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }

        // uv.x = cor (0 base, 1 ponta), uv.y = quanto o vento mexe
        sealed class CoverShape
        {
            public readonly List<Vector3> v = new(); public readonly List<Vector2> uv = new(); public readonly List<int> t = new();
            public int Add(Vector3 p, float color, float sway) { v.Add(p); uv.Add(new Vector2(color, sway)); return v.Count - 1; }
            // petala ou foliolo: losango arredondado saindo do miolo
            public void Petal(Vector3 from, float angle, float len, float wide, float lift, float c0, float c1, float sway)
            {
                var o = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)); var s = new Vector3(-o.z, 0f, o.x) * wide;
                int a = Add(from, c0, sway), b = Add(from + o * len * 0.6f + s + Vector3.up * lift, c1, sway), c = Add(from + o * len + Vector3.up * lift * 0.7f, c1, sway), d = Add(from + o * len * 0.6f - s + Vector3.up * lift, c1, sway);
                t.AddRange(new[] { a, b, c, a, c, d });
            }
        }
        static Mesh CoverMesh(string name, System.Action<CoverShape, System.Random> make)
        {
            string path = $"Assets/Greybox/Meshes/{name}.asset";
            var s = new CoverShape(); make(s, new System.Random(5));
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = m == null; if (fresh) m = new Mesh { name = name }; else m.Clear();
            m.SetVertices(s.v); m.SetUVs(0, s.uv); m.SetTriangles(s.t, 0); m.SetNormals(s.v.ConvertAll(_ => Vector3.up)); m.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }
        static void Clover(CoverShape s, System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, far = 0.05f + 0.022f * i, turn = R(0f, 2f);
                var c = new Vector3(Mathf.Cos(a) * far, R(0.05f, 0.12f), Mathf.Sin(a) * far);
                for (int k = 0; k < 3; k++) s.Petal(c, turn + k * 2.094f, R(0.05f, 0.065f), 0.028f, 0.012f, 0.15f, R(0.6f, 1f), 0.4f);
            }
        }
        static void Daisies(CoverShape s, System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + R(0f, 0.5f), h = R(0.2f, 0.36f);
                var foot = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(0.05f, 0.15f); var top = foot * 1.25f + Vector3.up * h; var side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.008f;
                int p = s.Add(foot - side, 0f, 0f), q = s.Add(foot + side, 0f, 0f), u = s.Add(top, 0.1f, 1f); s.t.AddRange(new[] { p, u, q });
                for (int k = 0; k < 6; k++) s.Petal(top, a + k * 1.0472f, 0.058f, 0.02f, 0.012f, 0.62f, 1f, 1f);
                s.Petal(foot + Vector3.up * 0.02f, a, 0.11f, 0.018f, 0.05f, 0f, 0.1f, 0.2f); s.Petal(foot + Vector3.up * 0.02f, a + 2.2f, 0.1f, 0.018f, 0.04f, 0f, 0.1f, 0.2f);
            }
        }
        static void Pebbles(CoverShape s, System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f, rad = R(0.035f, 0.075f), sx = R(0.8f, 1.25f); var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.11f; const int n = 7;
                int top = s.Add(c + Vector3.up * rad * 0.75f, 1f, 0f), first = s.v.Count;
                for (int k = 0; k < n; k++)
                {
                    float b = k * Mathf.PI * 2f / n, j = R(0.88f, 1.1f); var o = new Vector3(Mathf.Cos(b) * sx, 0f, Mathf.Sin(b)) * rad * j;
                    s.Add(c + o * 0.72f + Vector3.up * rad * 0.55f, 0.75f, 0f); s.Add(c + o - Vector3.up * 0.01f, 0.1f, 0f);
                }
                for (int k = 0; k < n; k++)
                {
                    int u = first + k * 2, w = first + (k + 1) % n * 2;
                    s.t.AddRange(new[] { top, w, u, u, w, u + 1, w, w + 1, u + 1 });
                }
            }
        }
    }
}
