using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Pecas da vila organica (referencia de genero: Cozy Grove): ruas em curva, coisas viradas pra rua,
    // mata fechando as bordas e detalhe pequeno espalhado (pedra, flor, arbusto, cerca, caixote).
    public static partial class GreyboxBuilder
    {
        // Rua como curva suave (Catmull-Rom, passa pelos pontos dados) amostrada a cada 0.5 m; s = metros ao longo dela.
        class Via
        {
            public readonly List<Vector3> p = new();
            public readonly List<float> s = new();
            public readonly float half, edge;   // meia largura do leito; ate onde vai a calcada

            public Via(float half, float edge, params Vector2[] ctrl)
            {
                this.half = half;
                this.edge = edge;
                for (int i = 0; i < ctrl.Length - 1; i++)
                {
                    Vector2 a = ctrl[Mathf.Max(i - 1, 0)], b = ctrl[i], c = ctrl[i + 1], d = ctrl[Mathf.Min(i + 2, ctrl.Length - 1)];
                    int n = Mathf.CeilToInt(Vector2.Distance(b, c) / 0.5f);
                    for (int k = 0; k < n; k++)
                    {
                        float t = k / (float)n;
                        var q = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                        Add(new Vector3(q.x, 0f, q.y));
                    }
                }
                Add(new Vector3(ctrl[^1].x, 0f, ctrl[^1].y));
            }

            void Add(Vector3 v) { s.Add(p.Count == 0 ? 0f : s[^1] + Vector3.Distance(p[^1], v)); p.Add(v); }
            public float Length => s[^1];
            int Seg(float at) { int i = s.BinarySearch(at); if (i < 0) i = ~i - 1; return Mathf.Clamp(i, 0, p.Count - 2); }
            public Vector3 At(float at) { int i = Seg(at); return Vector3.Lerp(p[i], p[i + 1], Mathf.InverseLerp(s[i], s[i + 1], at)); }
            public Vector3 Tangent(float at) { int i = Seg(at); return (p[i + 1] - p[i]).normalized; }
            public Vector3 TangentAt(int i) => (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
            public static Vector3 Normal(Vector3 t) => new(-t.z, 0f, t.x);   // lado +1: esquerda de quem anda (norte numa rua leste-oeste)
            public float Dist(Vector3 q) { float m = float.MaxValue; foreach (var v in p) m = Mathf.Min(m, (v.x - q.x) * (v.x - q.x) + (v.z - q.z) * (v.z - q.z)); return Mathf.Sqrt(m); }
            public float SAtZ(float z) { int best = 0; for (int i = 1; i < p.Count; i++) if (Mathf.Abs(p[i].z - z) < Mathf.Abs(p[best].z - z)) best = i; return s[best]; }
            public float SAtX(float x) { int best = 0; for (int i = 1; i < p.Count; i++) if (Mathf.Abs(p[i].x - x) < Mathf.Abs(p[best].x - x)) best = i; return s[best]; }
        }

        // Grama nao nasce em rua/calcada: retangulos por trecho (o AABB da curva inteira apagaria grama demais).
        static readonly List<Vector4> grassHoles = new();
        // Areas ocupadas (predio, praca): o espalhador de detalhe nao poe nada ali.
        static readonly List<(Vector3 c, float r)> taken = new();

        // Faixa ao longo da via entre os afastamentos a e b (metros, com sinal). Com altura ganha meio-fio dos dois lados.
        // skip corta trechos (cruzamento com outra rua).
        // ua/ub: uv.x no lado a e no lado b (chao que vira areia usa como peso). holes: tira a grama viva por baixo.
        static GameObject Ribbon(string name, Material m, Via v, float a, float b, float y, System.Func<Vector3, bool> skip = null,
                                 float ua = 0f, float ub = 0f, bool holes = true, bool sandFloor = false)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Tri(Vector3 p, Vector3 q, Vector3 r, Vector3 n, float up, float uq, float ur)
            {
                if (Vector3.Dot(Vector3.Cross(q - p, r - p), n) < 0f) { (q, r) = (r, q); (uq, ur) = (ur, uq); }
                if (sandFloor)   // calcada afunda na areia ate ficar rente: areia por cima, sem degrau na praia
                {
                    Vector3 Sink(Vector3 x) { if (x.y > 0.03f) x.y = Mathf.Lerp(x.y, 0.025f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.9f, SandAt(x)))); return x; }
                    p = Sink(p); q = Sink(q); r = Sink(r);
                }
                tris.Add(verts.Count); tris.Add(verts.Count + 1); tris.Add(verts.Count + 2);
                verts.Add(p); verts.Add(q); verts.Add(r);
                norms.Add(n); norms.Add(n); norms.Add(n);
                if (sandFloor) { up = Mathf.Max(up, SandAt(p)); uq = Mathf.Max(uq, SandAt(q)); ur = Mathf.Max(ur, SandAt(r)); }   // nao vira grama em cima da praia
                uvs.Add(new Vector2(up, 0f)); uvs.Add(new Vector2(uq, 0f)); uvs.Add(new Vector2(ur, 0f));
            }
            // p0, p2 no lado a; p1, p3 no lado b
            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n) { Tri(p0, p1, p2, n, ua, ub, ua); Tri(p1, p3, p2, n, ub, ub, ua); }

            var up = Vector3.up * y;
            for (int i = 0; i < v.p.Count - 1; i++)
            {
                Vector3 n0 = Via.Normal(v.TangentAt(i)), n1 = Via.Normal(v.TangentAt(i + 1));
                Vector3 a0 = v.p[i] + n0 * a, b0 = v.p[i] + n0 * b, a1 = v.p[i + 1] + n1 * a, b1 = v.p[i + 1] + n1 * b;
                if (skip != null && skip((a0 + b1) * 0.5f)) continue;
                Quad(a0 + up, b0 + up, a1 + up, b1 + up, Vector3.up);
                if (!holes) continue;
                if (y > 0.05f)
                {
                    Quad(a0, a0 + up, a1, a1 + up, -n0);
                    Quad(b0, b0 + up, b1, b1 + up, n0);
                }
                float x0 = Mathf.Min(Mathf.Min(a0.x, b0.x), Mathf.Min(a1.x, b1.x)), x1 = Mathf.Max(Mathf.Max(a0.x, b0.x), Mathf.Max(a1.x, b1.x));
                float z0 = Mathf.Min(Mathf.Min(a0.z, b0.z), Mathf.Min(a1.z, b1.z)), z1 = Mathf.Max(Mathf.Max(a0.z, b0.z), Mathf.Max(a1.z, b1.z));
                grassHoles.Add(new Vector4(x0 - 0.15f, z0 - 0.15f, x1 + 0.15f, z1 + 0.15f));
            }
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (y > 0.03f) g.AddComponent<MeshCollider>().sharedMesh = mesh;   // calcada e meio-fio: pisa em cima, nao dentro
            return g;
        }

        // Ponto a "dist" metros do eixo, no lado side (+1/-1), e o giro que vira a porta (z local negativo) pra rua.
        static (Vector3 pos, float yaw) Beside(Via v, float at, int side, float dist)
        {
            var n = Via.Normal(v.Tangent(at)) * side;
            return (v.At(at) + n * dist, Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg);
        }

        static int Hash(float x, float z) { unchecked { return (((int)(x * 100f) * 73856093) ^ ((int)(z * 100f) * 19349663)) & 0x7fffffff; } }

        // Distancia livre ate a rua (com calcada) ou ate uma area ocupada.
        static float Clearance(Vector3 q, IEnumerable<Via> vias)
        {
            float c = float.MaxValue;
            foreach (var v in vias) c = Mathf.Min(c, v.Dist(q) - v.edge);
            foreach (var (tc, r) in taken) c = Mathf.Min(c, Vector3.Distance(new Vector3(q.x, 0f, q.z), new Vector3(tc.x, 0f, tc.z)) - r);
            return c;
        }

        // Pedra low-poly: icosaedro com vertices sorteados e base achatada, sombreado chapado. 4 variantes salvas como asset.
        // Pedra: icosaedro subdividido, relevo de ruido, base achatada e duas lascas (faces planas cortadas).
        // Sombreado chapado por face; no vertice: tom por face, base escura (enterrada) e musgo no que olha pra cima.
        static Mesh RockMesh(int variant)
        {
            string path = $"Assets/Greybox/Meshes/Rocha{variant}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            if (!AssetDatabase.IsValidFolder("Assets/Greybox/Meshes")) AssetDatabase.CreateFolder("Assets/Greybox", "Meshes");
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
                                        new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            for (int level = 0; level < 2; level++)   // 2 subdivisoes: 320 faces
            {
                var mid = new Dictionary<(int, int), int>();
                int Mid(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    if (mid.TryGetValue(key, out int m)) return m;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    return mid[key] = v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var rng = new System.Random(variant * 7919 + 3);
            float R() => (float)rng.NextDouble();
            float sx = R() * 50f, sz = R() * 50f;
            float Noise(Vector3 d, float k) => Mathf.PerlinNoise(d.x * k + sx, d.z * k + sz) * 0.5f + Mathf.PerlinNoise(d.y * k + sz, d.x * k + sx) * 0.5f;
            // duas lascas: tudo que passa do plano fica achatado nele
            var cuts = new List<(Vector3 n, float d)>();
            for (int k = 0; k < 2; k++)
            {
                var n = new Vector3(R() * 2 - 1, R() * 0.8f, R() * 2 - 1).normalized;
                cuts.Add((n, 0.36f + R() * 0.08f));
            }
            for (int i = 0; i < v.Count; i++)
            {
                var d = v[i];
                float r = 0.5f * (0.78f + 0.32f * Noise(d, 1.6f) + 0.1f * Noise(d, 4.5f));
                var p = d * r;
                foreach (var (n, cd) in cuts) { float e = Vector3.Dot(p, n) - cd; if (e > 0f) p -= n * e; }
                if (p.y < 0f) p.y *= 0.25f;
                v[i] = p;
            }
            var moss = new Color(0.28f, 0.37f, 0.22f);
            float mossAmt = variant % 3 == 0 ? 0.35f : 0.9f + 0.3f * (variant % 2);
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var cols = new List<Color>();
            for (int i = 0; i < f.Count; i += 3)
            {
                Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
                var n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, a + b + c) < 0f) { (b, c) = (c, b); n = -n; }
                var center = (a + b + c) / 3f;
                float tone = 0.5f + (R() - 0.5f) * 0.07f;
                float ao = Mathf.Lerp(0.74f, 1f, Mathf.Clamp01((center.y + 0.02f) / 0.2f));   // pe escuro, parece enterrada
                var col = new Color(tone, tone, tone) * ao;
                float m = Mathf.SmoothStep(0f, 1f, (n.y - 0.5f) / 0.4f) * mossAmt * (0.5f + Noise(center * 2f, 2.2f));
                col = Color.Lerp(col, moss, Mathf.Clamp01(m));
                col.a = 0f;   // pedra nao balanca nem treme
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(n); norms.Add(n); norms.Add(n);
                cols.Add(col); cols.Add(col); cols.Add(col);
            }
            mesh = new Mesh { name = $"Rocha{variant}" };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetColors(cols);
            mesh.SetTriangles(Enumerable.Range(0, verts.Count).ToArray(), 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static GameObject Rock(Vector3 pos, float size, int h, bool solid)
        {
            var g = new GameObject("Pedra");
            g.AddComponent<MeshFilter>().sharedMesh = RockMesh(h % 6);
            g.AddComponent<MeshRenderer>().sharedMaterial = WithVertexColor(Mat("Rocha", "#BDB4A6"), wind: false);
            g.transform.SetPositionAndRotation(pos + Vector3.down * 0.06f * size, Quaternion.Euler(0f, h % 360, 0f));
            g.transform.localScale = new Vector3(size * (0.9f + h % 3 * 0.15f), size * (0.85f + h % 4 * 0.12f), size);
            if (solid) g.AddComponent<MeshCollider>().convex = true;
            return g;
        }

        static readonly string[] FlowerHex = { "#F2A5C0", "#F7D26B", "#FFFFFF", "#C9A2E0", "#F28C6A" };
        // (petala, miolo, numero de petalas)
        static readonly (string petal, string center, int petals)[] FlowerKinds =
        {
            ("#F2A5C0", "#F7D26B", 5),    // rosa
            ("#F7D26B", "#C8792E", 5),    // amarela
            ("#FFFFFF", "#F2C14E", 9),    // margarida
            ("#C9A2E0", "#F7E39A", 6),    // lilas
            ("#F28C6A", "#7A4A2A", 5),    // laranja
        };

        // Tufo de flores de verdade (caule, folhas, petalas pontudas, miolo) numa malha so; cor no vertice,
        // um material pra todas. Balancam no vento e abrem quando a Izzy ou um gato passa.
        static GameObject Flowers(Transform parent, Vector3 localCenter, Vector2 extent, int n, int seed, int kindA, int kindB, float stemH)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
            Color Vc(string hex, float k = 1f) { var c = HexColor(hex).linear * 0.5f * k; c.a = 1f; return c; }   // material branco: cor/2 = cor final (linear: vertice entra cru no shader)
            var green = new Color(0.17f, 0.3f, 0.13f, 1f);
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 nrm, Color ca, Color cb, Color cc)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(nrm); norms.Add(nrm); norms.Add(nrm);
                cols.Add(ca); cols.Add(cb); cols.Add(cc);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }
            for (int i = 0; i < n; i++)
            {
                var kind = FlowerKinds[i % 3 == 2 ? kindB : kindA];
                float a = R(0f, Mathf.PI * 2f), rr = Mathf.Sqrt(R(0f, 1f));
                var b = new Vector3(Mathf.Cos(a) * extent.x * rr, 0f, Mathf.Sin(a) * extent.y * rr);
                float h = stemH * R(0.75f, 1.2f);
                var top = b + new Vector3(R(-0.03f, 0.03f), h, R(-0.03f, 0.03f));
                // caule: duas fitas cruzadas
                foreach (var side in new[] { Vector3.right, Vector3.forward })
                {
                    var w = side * 0.013f;
                    Tri(b - w, b + w, top + w, Vector3.up, green * 0.8f, green * 0.8f, green);
                    Tri(b - w, top + w, top - w, Vector3.up, green * 0.8f, green, green);
                }
                // duas folhas no pe
                for (int k = 0; k < 2; k++)
                {
                    float la = R(0f, Mathf.PI * 2f);
                    var dir = new Vector3(Mathf.Cos(la), 0.35f, Mathf.Sin(la)).normalized;
                    var perp = Vector3.Cross(dir, Vector3.up).normalized;
                    var p0 = b + Vector3.up * h * R(0.15f, 0.35f);
                    var tip = p0 + dir * R(0.13f, 0.19f);
                    var mid = (p0 + tip) * 0.5f;
                    Tri(p0, mid + perp * 0.036f, tip, Vector3.up, green, green * 1.1f, green * 1.2f);
                    Tri(p0, tip, mid - perp * 0.036f, Vector3.up, green, green * 1.2f, green * 1.1f);
                }
                // petalas pontudas em volta do miolo, um pouco levantadas
                int np = kind.petals;
                float L = R(0.1f, 0.13f) * (np > 6 ? 0.9f : 1f), W = np > 6 ? 0.036f : 0.066f;   // flor grande: le na camera de cima
                float spin = R(0f, Mathf.PI * 2f);
                var pc = Vc(kind.petal, R(0.92f, 1.05f));
                for (int k = 0; k < np; k++)
                {
                    float pa = spin + k * Mathf.PI * 2f / np;
                    var dir = new Vector3(Mathf.Cos(pa), 0f, Mathf.Sin(pa));
                    var perp = new Vector3(-dir.z, 0f, dir.x);
                    var tip = top + dir * L + Vector3.up * 0.03f;
                    var s1 = top + dir * L * 0.45f + perp * W * 0.5f + Vector3.up * 0.008f;
                    var s2 = top + dir * L * 0.45f - perp * W * 0.5f + Vector3.up * 0.008f;
                    var nrm = (Vector3.up + dir * 0.3f).normalized;
                    Tri(top, s1, tip, nrm, pc * 0.82f, pc, pc * 1.05f);
                    Tri(top, tip, s2, nrm, pc * 0.82f, pc * 1.05f, pc);
                }
                // miolo: piramide baixa
                var cc = Vc(kind.center);
                var apex = top + Vector3.up * 0.035f;
                for (int k = 0; k < 6; k++)
                {
                    float a0 = k * Mathf.PI / 3f, a1 = (k + 1) * Mathf.PI / 3f;
                    var q0 = top + new Vector3(Mathf.Cos(a0), 0.4f, Mathf.Sin(a0)) * 0.034f;
                    var q1 = top + new Vector3(Mathf.Cos(a1), 0.4f, Mathf.Sin(a1)) * 0.034f;
                    Tri(q0, apex, q1, Vector3.up, cc * 0.85f, cc * 1.1f, cc * 0.85f);
                }
            }
            var mesh = new Mesh { name = "Flores" };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Flor");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var mat = WithVertexColor(Mat("Flores", "#FFFFFF"));
            mat.SetFloat("_Cull", 0f);   // fitas finas: dos dois lados
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // Tufo de flores solto na grama.
        static void FlowerPatch(Vector3 c, int h)
        {
            Flowers(null, c, new Vector2(0.55f, 0.5f), 5 + h % 5, h, h % FlowerKinds.Length, (h / 7 + 1) % FlowerKinds.Length, 0.32f);
        }

        // Cerca de ripas entre dois pontos locais (paralela ao x local); colisao numa caixa so, invisivel.
        static void Fence(Transform root, Vector3 from, Vector3 to)
        {
            var m = Mat("Cerca", "#F3EBDD");
            var d = to - from;
            int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 0.4f));
            for (int i = 0; i <= n; i++)
                Part(root, "Cerca", m, from + d * (i / (float)n) + Vector3.up * 0.32f, new Vector3(0.09f, 0.64f, 0.07f), false);
            var mid = (from + to) / 2f;
            var size = new Vector3(Mathf.Abs(d.x) + 0.09f, 0.06f, Mathf.Abs(d.z) + 0.05f);
            Part(root, "Cerca", m, mid + Vector3.up * 0.22f, size, false);
            Part(root, "Cerca", m, mid + Vector3.up * 0.5f, size, false);
            var block = Part(root, "Cerca colisao", m, mid + Vector3.up * 0.5f, new Vector3(Mathf.Max(size.x, 0.2f), 1f, Mathf.Max(size.z, 0.2f)));
            block.GetComponent<Renderer>().enabled = false;
        }

        // Miolo entre as ruas: arvore, arbusto, pedra e flor onde sobra espaco, sorteado pela posicao (mesmo mapa a cada build).
        static void Scatter(IList<Via> vias, Material trunk, Material leaf)
        {
            var root = new GameObject("Detalhes").transform;
            var bushLeaf = new[] { Mat("LeafEscura", "#6FA36E"), Mat("Leaf", "#8DBF7A"), Mat("LeafClara", "#A9CF7C") };
            for (float x = -RX; x <= RX; x += 2.6f)
                for (float z = -RZ; z <= RZ + 2f; z += 2.6f)
                {
                    int h = Hash(x, z);
                    var p = new Vector3(x + (h % 100) / 100f * 2f - 1f, 0f, z + (h / 100 % 100) / 100f * 2f - 1f);
                    if (!InIsland(p, 5f)) continue;
                    float clear = Clearance(p, vias);   // folga ate a calcada ou o lote mais perto
                    if (clear < 0.8f) continue;
                    int roll = h / 10000 % 100;
                    GameObject g = null;
                    // arvore e moita moram perto das casas e da rua; a beira da praia fica com os coqueiros
                    bool interior = InIsland(p, 8.5f);
                    if (roll < 18 && clear > 2.4f && clear < 8f && interior) g = Tree(p, trunk, leaf);
                    else if (roll < 36 && clear < 6f && interior) g = Tree(p, trunk, leaf, "Arbusto", bushLeaf[h % 3]);
                    else if (roll < 36)
                    {
                        // grupinho: uma pedra grande com 1 ou 2 menores encostadas
                        float big = 0.85f + h % 5 * 0.2f;
                        Rock(p, big, h, true).transform.SetParent(root, true);
                        Rock(p + Quaternion.Euler(0f, h % 360, 0f) * new Vector3(big * 0.6f, 0f, 0.1f), big * 0.4f, h / 7, true).transform.SetParent(root, true);
                        if (h % 2 == 0) Rock(p + Quaternion.Euler(0f, h % 360 + 130f, 0f) * new Vector3(big * 0.55f, 0f, 0f), big * 0.28f, h / 13, true).transform.SetParent(root, true);
                    }
                    else if (roll < 52) FlowerPatch(p, h);
                    if (g != null) g.transform.SetParent(root, true);
                }
            // flores soltas ficam na raiz da cena; junta tudo no mesmo grupo
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == "Flor") go.transform.SetParent(root, true);
        }

        // ---------- ilha ----------
        // cada cena tem a sua costa (Shape); a do Ninho do Farol e comprida de norte a sul, estreita de leste a oeste, pier no lado leste
        static Vector3 IslandCenter;
        static float RX, RZ, pierGap;   // pierGap: meia largura da passagem na parede da praia
        static void Shape(Vector3 center, float rx, float rz, float gap) { IslandCenter = center; RX = rx; RZ = rz; pierGap = gap; }
        static Vector3 pierStart, pierDir;    // definidos antes da ilha: a parede invisivel abre ali
        static Vector3[] islandRim;           // contorno da ilha (beira da areia), no sentido anti-horario
        static Vector2[] islandGrass;          // contorno onde a grama pode nascer (antes da areia)

        // Raio da ilha em cada direcao: elipse com ondulacao (enseadas e pontas), fechada e sem quina.
        static Vector3 Rim(float a)
        {
            float wob = 1f + 0.05f * Mathf.Sin(3f * a + 1f) + 0.035f * Mathf.Sin(5f * a + 2f) + 0.025f * Mathf.Sin(8f * a);
            return IslandCenter + new Vector3(Mathf.Cos(a) * RX, 0f, Mathf.Sin(a) * RZ) * wob;
        }

        // Dentro da ilha com "inset" metros de folga da beira (medido na direcao do centro).
        // Quanto de areia o chao tem neste ponto (mesmos aneis do Island): 0 no miolo, 1 na praia.
        static readonly (float inset, float sand)[] SandRings = { (8f, 0f), (6.5f, 0.3f), (5.2f, 0.65f), (3.9f, 1f), (0f, 1f) };
        static float SandAt(Vector3 q)
        {
            var d = new Vector3(q.x - IslandCenter.x, 0f, q.z - IslandCenter.z);
            float inset = (Rim(Mathf.Atan2(d.z / RZ, d.x / RX)) - IslandCenter).magnitude - d.magnitude;
            for (int i = 0; i < SandRings.Length - 1; i++)
                if (inset >= SandRings[i + 1].inset)
                    return Mathf.Lerp(SandRings[i + 1].sand, SandRings[i].sand, Mathf.InverseLerp(SandRings[i + 1].inset, SandRings[i].inset, Mathf.Min(inset, SandRings[i].inset)));
            return 1f;
        }

        // Uma volta na praia: coqueiro/palmeira a cada ~7 m, com falhas, fora do pier, da trilha e das construcoes.
        static void Palms()
        {
            Physics.SyncTransforms();
            var rnd = new System.Random(77);
            int n = 34;
            for (int i = 0; i < n; i++)
            {
                if (rnd.NextDouble() < 0.25) continue;                       // falhas: nao e fileira
                float a = (i + (float)rnd.NextDouble() * 0.6f) / n * Mathf.PI * 2f;
                var rim = Rim(a);
                // fim da grama, encostado na areia (arvore nao nasce na areia): aneis de 5,6 a 7,2 m pra dentro
                var pos = Toward(rim, -(5.6f + (float)rnd.NextDouble() * 1.6f));
                pos.y = 0f;
                if (Clearance(pos, streetVias) < 2.5f) continue;
                if ((pos - pierStart).sqrMagnitude < 6f * 6f) continue;
                if (sandLines.Any(p => (p - pos).sqrMagnitude < 2.5f * 2.5f)) continue;
                bool hit = Physics.OverlapSphere(pos + Vector3.up * 1.2f, 1.4f)
                                  .Any(c => !(c.transform.root.name is "Ground" or "Areia" or "Mar" or "Limite" or "Palmeira"));
                if (hit) continue;
                var sea = rim - IslandCenter; sea.y = 0f;
                Palm(pos, sea.normalized, rnd.NextDouble() < 0.55);
            }
        }

        static bool InIsland(Vector3 q, float inset)
        {
            var d = new Vector3(q.x - IslandCenter.x, 0f, q.z - IslandCenter.z);
            var rim = Rim(Mathf.Atan2(d.z / RZ, d.x / RX)) - IslandCenter;
            return d.magnitude <= rim.magnitude - inset;
        }

        // Ilha (grama com colisao), areia por cima da beira, talude de areia descendo pra agua, mar raso com espuma,
        // mar aberto ate o horizonte e uma parede invisivel na linha d'agua (aberta so no pier).
        static void Island(Material grass, Material shore = null)   // shore: cais de pedra no lugar da areia (cidade)
        {
            const int N = 220;
            islandRim = new Vector3[N];
            for (int i = 0; i < N; i++) islandRim[i] = Rim(i * Mathf.PI * 2f / N);
            islandGrass = islandRim.Select(r => { var g = Toward(r, -3.6f); return new Vector2(g.x, g.z); }).ToArray();   // tufos ate onde a areia fecha

            // topo: leque no miolo + aneis ate a beira; uv.x = quanto de areia (grama -> areia por manchas no shader)
            var verts = new List<Vector3> { IslandCenter };
            var uvs = new List<Vector2> { Vector2.zero };
            var tris = new List<int>();
            var rings = SandRings;
            foreach (var (inset, sand) in rings)
                for (int i = 0; i < N; i++) { verts.Add(Toward(islandRim[i], -inset)); uvs.Add(new Vector2(shore == null ? sand : 0f, 0f)); }
            for (int i = 0; i < N; i++) { tris.Add(0); tris.Add(1 + (i + 1) % N); tris.Add(1 + i); }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < N; i++)
                {
                    int a = 1 + r * N + i, b = 1 + r * N + (i + 1) % N, c = a + N, d = b + N;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            var top = MeshObject("Ground", grass, verts, tris, uvs);
            top.AddComponent<MeshCollider>().sharedMesh = top.GetComponent<MeshFilter>().sharedMesh;

            var areia = shore ?? Mat("Areia", SandHex);
            RimRing("Areia", areia, 0f, 3f, 0f, -0.8f, false);   // so o declive ate a agua; a faixa plana e o proprio chao
            SeaMesh();
            // vai e vem da onda: faixa de 1 m colada no declive (uv.y = metros), 8 mm acima da areia
            var vaivem = RimRing("Mar", ShoreMat(), 0f, 1f, 0.008f, 0.008f - 0.8f / 3f, true);
            vaivem.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            vaivem.GetComponent<Renderer>().receiveShadows = false;

            // parede invisivel um pouco antes da agua, dos dois lados (colisao nao depende da face)
            var wv = new List<Vector3>();
            var wt = new List<int>();
            void Wall(Vector3 a, Vector3 b)
            {
                int o = wv.Count;
                wv.Add(a); wv.Add(b); wv.Add(a + Vector3.up * 3f); wv.Add(b + Vector3.up * 3f);
                wt.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3, o, o + 1, o + 2, o + 1, o + 3, o + 2 });
            }
            // passagem do pier: corta so a largura do pier (as bordas dele comecam exatamente onde a parede para)
            var across = Vector3.Cross(Vector3.up, pierDir).normalized;
            float gap = pierGap;
            pierWallZ = new[] { float.MaxValue, float.MaxValue };
            for (int i = 0; i < N; i++)
            {
                Vector3 a = Toward(islandRim[i], -0.4f), b = Toward(islandRim[(i + 1) % N], -0.4f);
                float la = Vector3.Dot(a - pierStart, across), lb = Vector3.Dot(b - pierStart, across);
                bool near = Mathf.Abs(Vector3.Dot((a + b) / 2f - pierStart, pierDir)) < 6f;
                if (!near || Mathf.Max(la, lb) <= -gap || Mathf.Min(la, lb) >= gap) { Wall(a, b); continue; }
                foreach (float edgeL in new[] { -gap, gap })
                {
                    if (!(Mathf.Min(la, lb) < edgeL && Mathf.Max(la, lb) > edgeL)) continue;   // este segmento nao cruza esta borda
                    float tt = Mathf.Clamp01((edgeL - la) / (lb - la));
                    var cut = Vector3.Lerp(a, b, tt);
                    int sideI = edgeL < 0f ? 0 : 1;
                    pierWallZ[sideI] = Mathf.Min(pierWallZ[sideI], Vector3.Dot(cut - pierStart, pierDir));
                    // pedaco que fica do lado de fora deste corte
                    if ((la < edgeL) == (edgeL < 0f)) Wall(a, cut); else Wall(cut, b);
                }
            }
            var wall = MeshObject("Limite", grass, wv, wt, null);
            wall.AddComponent<MeshCollider>().sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;
            wall.GetComponent<Renderer>().enabled = false;
        }

        const float PierHalf = 1.2f;
        static float[] pierWallZ = { 1.2f, 1.2f };   // onde a parede da praia cruza cada lado do pier (esquerdo, direito): a borda daquele lado comeca ai

        static Vector3 Toward(Vector3 rimPoint, float outward)
        {
            var d = rimPoint - IslandCenter;
            return rimPoint + d.normalized * outward;
        }

        // Faixa em volta da ilha, entre os afastamentos a e b da beira (b > a = mais pra fora), alturas ya e yb.
        static GameObject RimRing(string name, Material m, float a, float b, float ya, float yb, bool waterUv)
        {
            int n = islandRim.Length;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                var r = islandRim[i % n];
                verts.Add(Toward(r, a) + Vector3.up * ya);
                verts.Add(Toward(r, b) + Vector3.up * yb);
                uvs.Add(new Vector2(i / (float)n, 0f));
                uvs.Add(new Vector2(i / (float)n, 1f));
                if (i == n) break;
                int o = i * 2;
                tris.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3 });
            }
            return MeshObject(name, m, verts, tris, waterUv ? uvs : null);
        }

        // Malha a partir de listas; vira as faces que ficaram de cabeca pra baixo (anti-horario no mapa visto de cima).
        static GameObject MeshObject(string name, Material m, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
        {
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 p = verts[tris[i]], q = verts[tris[i + 1]], r = verts[tris[i + 2]];
                var n = Vector3.Cross(q - p, r - p);
                if (Mathf.Abs(n.y) > 1e-4f * n.magnitude && n.y < 0f) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static Material WaterMat()
        {
            string path = $"{MatDir}/Agua do mar.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Water")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Water");
            m.SetColor("_Shallow", HexColor("#7FDCD2")); m.SetColor("_Deep", HexColor("#2F86B0"));
            return m;
        }

        static Material ShoreMat()
        {
            string path = $"{MatDir}/Vai e vem.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Shore")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Shore");
            return m;
        }

        // Piso de pier: tabuas alinhadas e pregadas em tres vigas, rampa que nasce na areia e o chao de andar (invisivel).
        // Devolve a altura do piso em cada z. Nada aqui se mexe.
        static System.Func<float, float> Boardwalk(Transform root, float len, float half, float r0, float ramp, float top)
        {
            Material deck = Mat("PisoPier", "#B88A5C"), post = Mat("Trunk", "#8A6A4F");
            // rente a areia no comeco, sobe devagar (curva): na linha da agua a lateral da rampa ainda e um degrau que a Izzy sobe (< 0.3 m)
            float Y(float z) { float u = Mathf.Clamp01((z - r0) / ramp); return Mathf.Lerp(0.05f, top, u * u); }
            float Ang(float z) => z >= r0 + ramp ? 0f : -Mathf.Atan(2f * (top - 0.05f) * Mathf.Clamp01((z - r0) / ramp) / ramp) * Mathf.Rad2Deg;
            int n = Mathf.RoundToInt((len - r0) / 0.5f); float pitch = (len - r0) / n;
            var nv = new List<Vector3>(); var nt = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float z = r0 + (i + 0.5f) * pitch; var turn = Quaternion.Euler(Ang(z), 0f, 0f); var at = new Vector3(0f, Y(z) - 0.04f, z);
                Part(root, "Tabua", deck, at, new Vector3(2f * half + 0.06f, 0.08f, pitch - 0.02f), false).transform.localRotation = turn;
                foreach (float x in new[] { -half + 0.15f, 0f, half - 0.15f })   // dois pregos por viga
                    foreach (float d in new[] { -0.13f, 0.13f })
                    {
                        int o = nv.Count; const float q = 0.016f;
                        foreach (var c in new[] { new Vector3(-q, 0f, 0f), new Vector3(0f, 0f, q), new Vector3(q, 0f, 0f), new Vector3(0f, 0f, -q) }) nv.Add(at + turn * (new Vector3(x, 0.042f, d) + c));
                        nt.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                    }
            }
            MeshObject("Pregos", Mat("Pole", "#4A4550"), nv, nt, null).transform.SetParent(root, false);
            const int segs = 8;
            void Seg(string name, Material m, float x, float w, float dy, float h, bool col)
            {
                for (int k = 0; k < segs; k++)
                {
                    float za = r0 + ramp * k / segs, zb = r0 + ramp * (k + 1) / segs;
                    var a = new Vector3(x, Y(za) + dy, za); var b = new Vector3(x, Y(zb) + dy, zb);
                    var g = Part(root, name, m, (a + b) / 2f, new Vector3(w, h, (b - a).magnitude + 0.02f), col);
                    g.transform.localRotation = Quaternion.LookRotation(b - a);
                    if (col) g.GetComponent<Renderer>().enabled = false;
                }
            }
            Seg("Pier rampa", deck, 0f, 2 * half, -0.06f, 0.12f, true);
            Part(root, "Pier piso", deck, new Vector3(0f, top - 0.06f, (r0 + ramp + len) / 2f), new Vector3(2 * half, 0.12f, len - ramp - r0)).GetComponent<Renderer>().enabled = false;
            foreach (float x in new[] { -half + 0.15f, 0f, half - 0.15f })   // vigas embaixo das tabuas
            {
                Seg("Viga", post, x, 0.16f, -0.14f, 0.12f, false);
                Part(root, "Viga", post, new Vector3(x, top - 0.14f, (r0 + ramp + len) / 2f), new Vector3(0.16f, 0.12f, len - ramp - r0), false);
            }
            return Y;
        }

        // Paredes invisiveis dos lados e na ponta. folga: quanto a da esquerda entra (guarda-corpo).
        static void BoardwalkEdges(Transform root, float len, float half, float folga)
        {
            foreach (float x in new[] { -half - 0.1f, half + 0.1f })
            {
                // a borda e local do pier (x+ = direita); o corte da parede da praia usou o mesmo "across" = Cross(up, pierDir) = direita
                float z0 = pierWallZ[x < 0f ? 0 : 1];   // comeca bem na linha da parede da praia: nada pra dentro da areia, um toco aqui prende a Izzy no canto
                if (z0 > 50f) z0 = 1.2f;   // parede nao cruzou esse lado: valor padrao
                float f = x < 0f ? folga : 0f;
                Part(root, "Pier borda", Mat("PisoPier", "#B88A5C"), new Vector3(x + f / 2f, 0.9f, (z0 + len) / 2f), new Vector3(0.2f + f, 1.8f, len - z0)).GetComponent<Renderer>().enabled = false;
            }
            Part(root, "Pier fim", Mat("PisoPier", "#B88A5C"), new Vector3(0f, 0.9f, len + 0.1f), new Vector3(2 * half + 0.4f, 1.8f, 0.2f)).GetComponent<Renderer>().enabled = false;
        }

        // Pier da ilha: mirante do horizonte e o embarque pras viagens.
        static void Pier(Vector3 start, Vector3 dir)
        {
            var root = new GameObject("Pier").transform;
            root.SetPositionAndRotation(start, Quaternion.LookRotation(dir));
            const float len = 14f, half = PierHalf, top = PierTop;
            var Y = Boardwalk(root, len, half, -2.5f, 8f, top);
            BoardwalkEdges(root, len, half, RailGap);   // lado da corda: a parede entra um pouco, pro cabelo e a caixa das costas nao cruzarem o guarda-corpo
            Ladder(root, new Vector3(half - 0.45f, 0f, len), Vector3.forward, top);
            // o barco fica do lado direito, proa pro mar; ela embarca da ponta do pier
            var at = root.TransformPoint(new Vector3(half + OffDeck, 0f, len - 3f));
            Berth(root, at, root.rotation, -2.4f, 2.4f, Mat("PisoPier", "#B88A5C"), Mat("Trunk", "#8A6A4F"), -1.7f, -0.35f, 1.75f);
            Harbor(root, at, root.rotation, new Ferry.Dock
            {
                ground = new(-1.95f, 0.85f, 0.78f), ashore = new(-2.6f, 0.85f, -1.5f),
                depart = new Vector3[] { Vector3.zero, new(0.2f, 0f, 3f), new(1.7f, 0f, 7.5f), new(6.5f, 0f, 12.6f), new(14f, 0f, 16f), new(26f, 0f, 19f), new(50f, 0f, 22f), new(95f, 0f, 23f) },
                arrive = new Vector3[] { new(15f, 0f, 13f), new(12f, 0f, 5f), new(8f, 0f, -0.6f), new(4.4f, 0f, -3.7f), new(1.8f, 0f, -3.9f), new(0.35f, 0f, -1.9f), Vector3.zero },
                shotOut = new(-3.4f, 4.3f, -2.4f), shotIn = new(-4.2f, 3.6f, -6.5f),
            }, new(-OffDeck + PostOut, top - 0.05f + Sink, -3f), new(-OffDeck + PostOut, top - 0.05f + Sink, 3f));
            PierLife(root, len, half, top, Y);
            StreetLight(root.TransformPoint(new Vector3(-half + 0.28f, top, len - 0.4f)), 2000);
            foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (g.name == "Poste_2001") g.transform.SetParent(root, true);
        }
    }
}
