using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Acabamento das construcoes: caixa de canto gasto com textura em metros, telhados, janelas, portas, toldos e a parte de dentro das paredes.
    // Padrao visual em docs/construcoes.md.
    public static partial class GreyboxBuilder
    {
        // ---------------------------------------------------------------- caixa
        static readonly Dictionary<string, Mesh> boxes = new();
        const string BoxAsset = "Assets/Greybox/Meshes/Caixas.asset";
        enum Tile { Flat, UpZ, DownZ, UpX, DownX }   // pra onde fica a cumeeira na face de cima: a fiada de telha acompanha a agua

        static void LoadBoxes()
        {
            boxes.Clear();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BoxAsset)) if (o is Mesh m) boxes[m.name] = m;
        }

        /// <summary>Cubo unitario (o tamanho vem do localScale, como o primitivo) com chanfro de b metros e uv3 = (metros, metros, 1) pra textura do WhiskersToon.
        /// As normais sao so as dos eixos: aguentam escala desigual, e o chanfro sombreia redondo.</summary>
        static Mesh BoxMesh(Vector3 size, float b, Vector3 shift, Tile tile)
        {
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            string key = FormattableString($"{size.x:F3} {size.y:F3} {size.z:F3} {b:F3} {shift.x:F2} {shift.y:F2} {shift.z:F2} {(int)tile}");
            if (boxes.TryGetValue(key, out var old) && old != null) return old;

            var v = new List<Vector3>(); var n = new List<Vector3>(); var tan = new List<Vector4>(); var uv = new List<Vector3>(); var t = new List<int>();
            Vector3 h = size / 2f, inner = h - Vector3.one * b;
            (Vector3 u, Vector3 w) Axes(int axis) => axis switch
            {
                0 => (Vector3.forward, Vector3.up),
                2 => (Vector3.right, Vector3.up),
                _ => tile switch { Tile.UpZ => (Vector3.right, Vector3.forward), Tile.DownZ => (Vector3.right, Vector3.back), Tile.UpX => (Vector3.forward, Vector3.right), Tile.DownX => (Vector3.forward, Vector3.left), _ => (Vector3.right, Vector3.forward) },
            };
            Vector3 Unit(int axis, float s) { var q = Vector3.zero; q[axis] = s; return q; }
            // p = ponto no espaco da peca (metros); a textura e a da face "axis", mesmo no chanfro: nao espreme desenho na quina
            int Add(Vector3 p, int nAxis, float ns, int axis, float slide)
            {
                var (u, w) = Axes(axis); var nn = Unit(nAxis, ns);
                v.Add(new Vector3(p.x / size.x, p.y / size.y, p.z / size.z)); n.Add(nn);
                var tg = Vector3.ProjectOnPlane(u, nn); if (tg.sqrMagnitude < 0.5f) tg = Vector3.ProjectOnPlane(w, nn);
                tan.Add(new Vector4(tg.x, tg.y, tg.z, Vector3.Dot(Vector3.Cross(nn, tg), w) < 0f ? -1f : 1f));
                var q = p + shift; uv.Add(new Vector3(Vector3.Dot(q, u) + slide * 0.7f, Vector3.Dot(q, w) + slide * 0.7f, 1f));
                return v.Count - 1;
            }
            void Quad(int a, int c, int d, int e, Vector3 outward)
            {
                Vector3 P(int i) => Vector3.Scale(v[i], size);
                bool flip = Vector3.Dot(Vector3.Cross(P(c) - P(a), P(d) - P(a)), outward) < 0f;
                t.AddRange(flip ? new[] { a, d, c, a, e, d } : new[] { a, c, d, a, d, e });
            }
            for (int ax = 0; ax < 3; ax++)
                foreach (float s in new[] { -1f, 1f })
                {
                    int i1 = (ax + 1) % 3, i2 = (ax + 2) % 3;
                    Vector3 C(float a, float c) { var q = Vector3.zero; q[ax] = s * h[ax]; q[i1] = a * inner[i1]; q[i2] = c * inner[i2]; return q; }
                    Quad(Add(C(-1, -1), ax, s, ax, 0f), Add(C(1, -1), ax, s, ax, 0f), Add(C(1, 1), ax, s, ax, 0f), Add(C(-1, 1), ax, s, ax, 0f), Unit(ax, s));
                }
            if (b > 0f)
            {
                for (int ax = 0; ax < 3; ax++)   // 12 quinas, cada uma ao longo de ax
                    foreach (float s1 in new[] { -1f, 1f })
                        foreach (float s2 in new[] { -1f, 1f })
                        {
                            int i1 = (ax + 1) % 3, i2 = (ax + 2) % 3;
                            Vector3 E(float a, bool first) { var q = Vector3.zero; q[ax] = a * inner[ax]; q[i1] = s1 * (first ? h[i1] : inner[i1]); q[i2] = s2 * (first ? inner[i2] : h[i2]); return q; }
                            Quad(Add(E(-1, true), i1, s1, i1, 0f), Add(E(1, true), i1, s1, i1, 0f), Add(E(1, false), i2, s2, i1, b), Add(E(-1, false), i2, s2, i1, b), Unit(i1, s1) + Unit(i2, s2));
                        }
                foreach (float x in new[] { -1f, 1f })
                    foreach (float y in new[] { -1f, 1f })
                        foreach (float z in new[] { -1f, 1f })
                        {
                            int a = Add(new Vector3(x * h.x, y * inner.y, z * inner.z), 0, x, 0, 0f), c = Add(new Vector3(x * inner.x, y * h.y, z * inner.z), 1, y, 0, 0f), d = Add(new Vector3(x * inner.x, y * inner.y, z * h.z), 2, z, 0, 0f);
                            t.AddRange(x * y * z > 0f ? new[] { a, c, d } : new[] { a, d, c });
                        }
            }
            var m = new Mesh { name = key }; m.SetVertices(v); m.SetNormals(n); m.SetTangents(tan); m.SetUVs(0, uv.Select(q => (Vector2)q).ToList()); m.SetUVs(3, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            // o Unity da o nome do arquivo ao objeto principal, e a chave da caixa e o nome: a cabeca e uma malha vazia
            if (AssetDatabase.LoadMainAssetAtPath(BoxAsset) == null) AssetDatabase.CreateAsset(new Mesh { name = "Caixas" }, BoxAsset);
            AssetDatabase.AddObjectToAsset(m, BoxAsset);
            return boxes[key] = m;
        }
        static string FormattableString(System.FormattableString s) => s.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Troca o cubo do Part pela caixa com chanfro. Peca que encosta em outra no mesmo plano fica sem chanfro (abriria um risco na emenda).</summary>
        static void Soften(GameObject g, Vector3 size, Tile tile = Tile.Flat)
        {
            float min = Mathf.Min(size.x, size.y, size.z), max = Mathf.Max(size.x, size.y, size.z);
            if (max < 0.12f || min <= 0f) return;
            string s = g.name;
            bool wall = s.StartsWith("Parede") || s.StartsWith("Frente") || s.StartsWith("Forro") || s.StartsWith("Barra") || s.StartsWith("Mureta");
            bool joint = wall || s.StartsWith("Laje") || s.StartsWith("Pier") || s is "Piso" or "Viga" or "Rampa" or "Limite";
            float b = joint || min < 0.03f ? 0f : Mathf.Min(0.035f, min * 0.22f);
            var p = g.transform.localPosition;
            var shift = wall ? p : s.StartsWith("Tabua") || s == "Caixote" ? new Vector3(Hash(p.x, p.z) % 5 * 0.37f, 0f, Hash(p.z, p.y) % 5 * 0.41f) : Vector3.zero;
            g.GetComponent<MeshFilter>().sharedMesh = BoxMesh(size, b, shift, tile);
        }

        /// <summary>Junta as pecas sem colisor que tem o mesmo material e ficam do mesmo lado da construcao: uma parede com janela, moldura e veneziana
        /// vira 3 ou 4 desenhos, nao 30. O lado segue a conta do Interior.Split, que decide qual parede some.</summary>
        static List<GameObject> Merge(Transform root, List<GameObject> parts, bool bySide)
        {
            var keep = new List<GameObject>(); var groups = new Dictionary<(int, Material, ShadowCastingMode), List<GameObject>>();
            foreach (var g in parts)
            {
                var r = g.GetComponent<Renderer>();
                if (g.GetComponent<Collider>() != null || g.GetComponentInParent<NightLight>() != null) { keep.Add(g); continue; }
                if (r.bounds.size.magnitude < 0.7f || g.name is "Barra" or "Filete" or "Vidro" or "Ripa" or "Almofada") r.shadowCastingMode = ShadowCastingMode.Off;
                var c = root.InverseTransformPoint(r.bounds.center); float x = c.x / (W / 2 - T), z = c.z / (D / 2 - T);
                var key = (!bySide ? 0 : Mathf.Abs(x) > Mathf.Abs(z) ? (x > 0f ? 1 : 2) : z > 0f ? 3 : 4, r.sharedMaterial, r.shadowCastingMode);
                if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<GameObject>();
                l.Add(g);
            }
            foreach (var (key, l) in groups)
            {
                if (l.Count == 1) { keep.Add(l[0]); continue; }
                var mesh = new Mesh { name = l[0].name + " (junto)" };
                mesh.CombineMeshes(l.Select(g => new CombineInstance { mesh = g.GetComponent<MeshFilter>().sharedMesh, transform = root.worldToLocalMatrix * g.transform.localToWorldMatrix }).ToArray(), true, true);
                var o = Child(root, l[0].name).gameObject; o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = key.Item2; mr.shadowCastingMode = key.Item3;
                keep.Add(o);
                foreach (var g in l) { var p = g.transform.parent; Object.DestroyImmediate(g); if (p != root && p.childCount == 0) Object.DestroyImmediate(p.gameObject); }
            }
            return keep;
        }

        // Poligono convexo (x, y) com espessura: empena de telhado.
        static GameObject Plate(Transform p, string name, Material m, Vector3 at, float yaw, float thick, params Vector2[] o)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector3>(); var tg = new List<Vector4>(); var t = new List<int>();
            foreach (float s in new[] { -1f, 1f })
            {
                int b = v.Count;
                foreach (var q in o) { v.Add(new Vector3(q.x, q.y, s * thick / 2f)); n.Add(new Vector3(0f, 0f, s)); uv.Add(new Vector3(q.x, q.y, 1f)); tg.Add(new Vector4(1f, 0f, 0f, s < 0f ? -1f : 1f)); }
                for (int i = 1; i < o.Length - 1; i++)
                {
                    bool flip = Vector3.Cross(v[b + i] - v[b], v[b + i + 1] - v[b]).z * s < 0f;
                    t.AddRange(flip ? new[] { b, b + i + 1, b + i } : new[] { b, b + i, b + i + 1 });
                }
            }
            var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(tg); mesh.SetUVs(0, uv.Select(q => (Vector2)q).ToList()); mesh.SetUVs(3, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            var g = Child(p, name).gameObject; g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        // ---------------------------------------------------------------- telhados
        // Duas aguas. alongX: cumeeira paralela a rua (telha virada pra rua); senao a empena e a fachada.
        static List<GameObject> GableRoof(Transform root, Material roof, Material wall, bool alongX, float w, float d, float eave, float rise, float over = 0.38f)
        {
            var trim = Mat("Caixilho", "#F4EEE2"); var list = new List<GameObject>();
            float span = (alongX ? d : w) / 2f, run = (alongX ? w : d) + over * 2f, slope = Mathf.Atan2(rise, span), half = span + over, len = half / Mathf.Cos(slope), deg = slope * Mathf.Rad2Deg;
            foreach (float s in new[] { -1f, 1f })
            {
                float mid = half / 2f, y = eave + rise + 0.05f - Mathf.Tan(slope) * mid;
                var size = alongX ? new Vector3(run, 0.13f, len + 0.05f) : new Vector3(len + 0.05f, 0.13f, run);
                var g = Part(root, "Telhado", roof, alongX ? new Vector3(0f, y, s * mid) : new Vector3(s * mid, y, 0f), size, false);
                g.transform.localRotation = alongX ? Quaternion.Euler(s * deg, 0f, 0f) : Quaternion.Euler(0f, 0f, -s * deg);
                Soften(g, size, alongX ? (s > 0f ? Tile.DownZ : Tile.UpZ) : (s > 0f ? Tile.DownX : Tile.UpX));
                list.Add(g);
                foreach (float e in new[] { -1f, 1f })   // tabua branca acompanhando a agua nas duas pontas
                {
                    float at = e * (run / 2f - 0.05f);
                    var bs = alongX ? new Vector3(0.07f, 0.17f, len + 0.02f) : new Vector3(len + 0.02f, 0.17f, 0.07f);
                    var board = Part(root, "Beiral", trim, (alongX ? new Vector3(at, y, s * mid) : new Vector3(s * mid, y, at)) + Vector3.down * 0.13f, bs, false);
                    board.transform.localRotation = g.transform.localRotation; list.Add(board);
                }
                float drop = eave + rise - Mathf.Tan(slope) * half;   // calha/testeira na ponta de baixo
                list.Add(Part(root, "Beiral", trim, alongX ? new Vector3(0f, drop + 0.02f, s * (half - 0.03f)) : new Vector3(s * (half - 0.03f), drop + 0.02f, 0f), alongX ? new Vector3(run - 0.04f, 0.12f, 0.06f) : new Vector3(0.06f, 0.12f, run - 0.04f), false));
                float edge = (alongX ? w : d) / 2f - T / 2f - 0.004f;   // um fio pra dentro e 3 cm abaixo: sem fresta na emenda com a parede
                list.Add(Plate(root, "Empena", wall, alongX ? new Vector3(s * edge, eave, 0f) : new Vector3(0f, eave, s * edge), alongX ? 90f : 0f, T, new Vector2(-span + 0.01f, -0.03f), new Vector2(span - 0.01f, -0.03f), new Vector2(span - 0.01f, 0f), new Vector2(0f, rise), new Vector2(-span + 0.01f, 0f)));
            }
            var cap = Tube(root, "Cumeeira", roof, new[] { alongX ? new Vector3(-run / 2f, eave + rise + 0.09f, 0f) : new Vector3(0f, eave + rise + 0.09f, -run / 2f), alongX ? new Vector3(run / 2f, eave + rise + 0.09f, 0f) : new Vector3(0f, eave + rise + 0.09f, run / 2f) }, _ => 0.1f, 10);
            list.Add(cap);
            return list;
        }

        // Fachada de comercio: platibanda com cornija na frente e laje baixa atras. step > 0 levanta o meio.
        static List<GameObject> Parapet(Transform root, Material wall, Material trim, float step)
        {
            var l = new List<GameObject>();
            GameObject Add(string n, Material m, Vector3 c, Vector3 s) { var g = Part(root, n, m, c, s, false); l.Add(g); return g; }
            // laje clara: o zinco azul, plano e cercado de mureta, parecia piscina na camera do jogo
            Add("Telhado", Mat("LajeTelhado", "#C9B8A4"), new Vector3(0f, H + 0.1f, 0.05f), new Vector3(W - 0.2f, 0.2f, D - 0.1f));
            Add("Platibanda", wall, new Vector3(0f, H + 0.5f, -D / 2 + 0.11f), new Vector3(W + 0.04f, 1.0f, 0.24f));
            foreach (float s in new[] { -1f, 1f })
            {
                Add("Platibanda lado", wall, new Vector3(s * (W / 2 - 0.09f), H + 0.27f, 0.1f), new Vector3(0.2f, 0.54f, D - 0.1f));
                Add("Cornija lado", trim, new Vector3(s * (W / 2 - 0.09f), H + 0.57f, 0.12f), new Vector3(0.3f, 0.08f, D - 0.1f));
            }
            Add("Platibanda fundo", wall, new Vector3(0f, H + 0.27f, D / 2 - 0.09f), new Vector3(W, 0.54f, 0.2f));
            Add("Cornija fundo", trim, new Vector3(0f, H + 0.57f, D / 2 - 0.09f), new Vector3(W + 0.1f, 0.08f, 0.3f));
            Add("Cornija", trim, new Vector3(0f, H + 1.04f, -D / 2 + 0.1f), new Vector3(W + 0.24f, 0.11f, 0.42f));
            Add("Friso", trim, new Vector3(0f, H + 0.02f, -D / 2 + 0.06f), new Vector3(W + 0.14f, 0.1f, 0.3f));
            if (step > 0f)
            {
                Add("Platibanda meio", wall, new Vector3(0f, H + 1.04f + step / 2f, -D / 2 + 0.11f), new Vector3(3.1f, step, 0.24f));
                Add("Cornija meio", trim, new Vector3(0f, H + 1.08f + step, -D / 2 + 0.1f), new Vector3(3.34f, 0.11f, 0.42f));
            }
            return l;
        }

        // ---------------------------------------------------------------- portas, toldo, janelas
        // Batente em volta do vao e soleira.
        static IEnumerable<GameObject> DoorFrame(Transform root, Material trim, float w, float h)
        {
            const float z = -D / 2 - 0.02f;
            foreach (float s in new[] { -1f, 1f }) yield return Part(root, "Batente", trim, new Vector3(s * (w / 2 + 0.06f), h / 2, z), new Vector3(0.14f, h, 0.12f), false);
            yield return Part(root, "Batente", trim, new Vector3(0f, h + 0.07f, z - 0.01f), new Vector3(w + 0.34f, 0.15f, 0.16f), false);
        }
        // Folha de porta: tabua, almofadas em relevo, vidro em cima e macaneta. front = lado que olha pra fora (-z).
        static List<GameObject> DoorLeaf(Transform root, Material wood, Vector3 at, float yaw, float w, float h, bool glass, float knob)
        {
            var t = Child(root, "Porta"); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var l = new List<GameObject> { Part(t, "Folha", wood, Vector3.zero, new Vector3(w, h, 0.06f), false) };
            float pw = w - 0.26f;
            if (glass) l.Add(Part(t, "Vidro", Mat("VidroJanela", "#A9C4CC"), new Vector3(0f, h * 0.2f, 0f), new Vector3(pw, h * 0.44f, 0.075f), false));
            else l.Add(Part(t, "Almofada", wood, new Vector3(0f, h * 0.2f, 0f), new Vector3(pw, h * 0.42f, 0.1f), false));
            l.Add(Part(t, "Almofada", wood, new Vector3(0f, -h * 0.27f, 0f), new Vector3(pw, h * 0.3f, 0.1f), false));
            foreach (float s in new[] { -1f, 1f }) l.Add(Ball(t, "Macaneta", Mat("Latao", "#C9A25A"), new Vector3(knob * (w / 2 - 0.08f), -0.06f, s * 0.075f), 0.075f));
            return l;
        }
        // Toldo de pano listrado, inclinado, com a barra caindo na frente.
        static List<GameObject> Awning(Transform root, string hex, float w)
        {
            var l = new List<GameObject>(); Material a = Mat("Toldo" + hex.TrimStart('#'), hex), b = Mat("ToldoClaro", "#F6EEDF");
            const int n = 8; const float deep = 0.95f, tilt = 24f, y = 2.86f; float each = w / n;
            float dy = deep * Mathf.Tan(tilt * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                var m = i % 2 == 0 ? a : b; float x = -w / 2 + each * (i + 0.5f);
                var g = Part(root, "Toldo", m, new Vector3(x, y - dy / 2f, -D / 2 - deep / 2f), new Vector3(each, 0.04f, deep / Mathf.Cos(tilt * Mathf.Deg2Rad)), false);
                g.transform.localRotation = Quaternion.Euler(-tilt, 0f, 0f); l.Add(g);
                l.Add(Part(root, "Toldo barra", m, new Vector3(x, y - dy - 0.08f - (i % 2) * 0.025f, -D / 2 - deep + 0.01f), new Vector3(each, 0.18f + (i % 2) * 0.05f, 0.035f), false));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = Part(root, "Toldo braco", Mat("Pole", "#4A4550"), new Vector3(s * (w / 2 - 0.06f), y - dy - 0.12f, -D / 2 - deep / 2f), new Vector3(0.035f, 0.035f, deep), false);
                l.Add(arm);
            }
            return l;
        }
        // O convite: capacho, lampiao aceso ao lado da porta (de noite a luz cai na soleira) e, na loja, o cavalete ABERTO.
        static void Welcome(Transform root, bool home, List<GameObject> walls)
        {
            const float z = -D / 2; var ferro = Mat("Pole", "#4A4550"); float lx = home ? 1.05f : 0.98f, ly = home ? 2.05f : 2.2f;
            Doormat(root, home ? 0f : 0.12f);
            walls.Add(Part(root, "Lampiao", ferro, new Vector3(lx, ly + 0.15f, z - 0.12f), new Vector3(0.17f, 0.04f, 0.2f), false));
            walls.Add(Part(root, "Lampiao", ferro, new Vector3(lx, ly - 0.14f, z - 0.12f), new Vector3(0.15f, 0.03f, 0.17f), false));
            walls.Add(Part(root, "Lampada", MatUnlit("GlowDia", "#FFE3A6"), new Vector3(lx, ly, z - 0.12f), new Vector3(0.12f, 0.25f, 0.13f), false));
            var night = Child(root, "Luz da porta"); night.gameObject.AddComponent<NightLight>();
            PointLight(night, "Luz", "#FFC27A", new Vector3(0f, 1.9f, z - 0.7f), 2.2f, 4.5f).enabled = false;
            if (home) return;
            var s = Sign(root, "Aberto", "#6FA86A").transform; s.name = "Cavalete";
            s.localPosition = new Vector3(-1.35f, 0.62f, z - 1.05f); s.localRotation = Quaternion.Euler(16f, 0f, 0f); s.localScale = Vector3.one * 0.42f;
            foreach (float x in new[] { -0.95f, 0.95f })
                foreach (float back in new[] { 0f, 1f })
                {
                    var leg = Part(s, "Perna", Mat("CasaMadeira", "#A9714B"), new Vector3(x, -0.6f, 0.13f + back * 0.36f), new Vector3(0.09f, 1.7f, 0.09f), false);
                    leg.transform.localRotation = Quaternion.Euler(back * -32f, 0f, 0f);
                }
            var box = s.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0f, -0.4f, 0.2f); box.size = new Vector3(2.3f, 1.9f, 0.7f);
        }
        // ground: altura do piso. O caminho de pedra fica a 3,5 cm do chao: o tapete passa dele, senao os dois disputam a mesma face.
        static void Doormat(Transform p, float ground)
        {
            float y = Mathf.Max(ground, 0.035f);
            Part(p, "Capacho", Mat("Capacho", "#A8785A"), new Vector3(0f, y + 0.02f, -D / 2 - 0.44f), new Vector3(1.05f, 0.05f, 0.55f), false);
        }
        static void ClosedSign(Transform root)
        {
            var s = Sign(root, "Fechado", "#B5654A").transform; s.name = "Placa fechado";
            s.localPosition = new Vector3(0f, 1.52f, -D / 2 - 0.12f); s.localRotation = Quaternion.identity; s.localScale = Vector3.one * 0.32f;
        }
        // Persiana descida atras do vidro de quem esta fechado.
        static IEnumerable<GameObject> Blind(Transform p, Vector3 at, float w, float h)
        {
            const int n = 7; float each = h * 0.8f / n;
            for (int i = 0; i < n; i++)
                yield return Part(p, "Persiana", Mat("Persiana", "#CDBFA8"), at + new Vector3(0f, h / 2f - each * (i + 0.5f), -0.035f), new Vector3(w - 0.02f, each * 0.86f, 0.025f), false);
        }
        // Venezianas: abertas dos dois lados da janela, ou fechadas por cima do vidro.
        static IEnumerable<GameObject> Shutters(Transform p, Material m, Vector3 at, float yaw, float w, float h, bool closed)
        {
            var t = Child(p, "Venezianas"); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = closed ? s * (w / 4 + 0.01f) : s * (w / 2 + 0.12f + w * 0.2f), sw = closed ? w / 2 - 0.01f : w * 0.4f, z = closed ? -0.05f : 0f;
                yield return Part(t, "Veneziana", m, new Vector3(x, 0f, z - 0.02f), new Vector3(sw, closed ? h : h + 0.1f, 0.04f), false);
                foreach (float y in new[] { -0.36f, -0.12f, 0.12f, 0.36f })
                {
                    var ripa = Part(t, "Ripa", m, new Vector3(x, y * h, z - 0.045f), new Vector3(sw - 0.08f, h * 0.17f, 0.03f), false);
                    ripa.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);   // inclinada, pega luz diferente da folha
                    yield return ripa;
                }
            }
        }

        // ---------------------------------------------------------------- a construcao inteira (todas menos a casa da Izzy, que tem a dela)
        // front/walls: o que some junto com as paredes quando a Izzy entra. Devolve o que some com o telhado.
        static List<GameObject> Finish(Transform root, string name, Kind kind, Material wall, Material roof, string label, string awningHex, bool open, List<GameObject> walls)
        {
            bool home = kind == Kind.Casa;
            var trim = Mat("Caixilho", "#F4EEE2");
            var wood = home ? Mat(name == "Casa" ? "PortaCasa" : "PortaCida", name == "Casa" ? "#7A5A44" : "#5F8A86") : Mat("PortaLoja", "#8A5F42");
            const float z = -D / 2;
            // canto de reboco liso: arredonda a quina da construcao
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    walls.Add(Part(root, "Cunhal", home ? trim : wall, new Vector3(sx * (W / 2 - 0.05f), H / 2 + 0.14f, sz * (D / 2 - 0.05f)), new Vector3(0.2f, H - 0.28f, 0.2f), false));
            var doorTop = open ? DoorH : 2.1f; float doorW = open ? DoorW : 1.1f;
            walls.AddRange(DoorFrame(root, trim, doorW, doorTop));
            if (open)   // duas folhas abertas pra dentro, quase encostadas na parede: a Izzy (raio 0,35) nao as atravessa
                foreach (float s in new[] { -1f, 1f })
                    walls.AddRange(DoorLeaf(root, wood, new Vector3(s * (DoorW / 2 + 0.36f), 1.12f, z + T + 0.17f), -s * 12f, 0.66f, 2.1f, true, s));
            else
                walls.AddRange(DoorLeaf(root, wood, new Vector3(0f, doorTop / 2 + 0.01f, z - 0.03f), 0f, doorW, doorTop, !home, 1f));

            // Onde ela entra: porta aberta, vidro aceso o dia todo, lampiao e capacho. Onde nao entra: tudo fechado e vidro escuro.
            string glass = open ? null : "VidroEscuro";
            if (open) Welcome(root, home, walls); else if (!home) ClosedSign(root);
            // janelas da frente e dos lados; por dentro tambem aparecem
            float ww = home ? 1f : 1.35f, wh = home ? 0.95f : 1.2f, wy = home ? 1.65f : 1.55f;
            var shutter = Mat(name == "Casa" ? "VenezianaCasa" : "VenezianaCida", name == "Casa" ? "#B5654A" : "#5F8A86");
            foreach (float s in new[] { -1f, 1f })
            {
                var at = new Vector3(s * 1.85f, wy, z);
                walls.AddRange(WindowAt(root, at, 0f, ww, wh, open, glass));
                if (home) walls.AddRange(Shutters(root, shutter, at, 0f, ww, wh, !open));
                else if (!open) walls.AddRange(Blind(root, at, ww, wh));
                var sideAt = new Vector3(s * W / 2, 1.75f, 0.1f);
                walls.AddRange(WindowAt(root, sideAt, s < 0f ? 90f : -90f, 1.1f, 0.85f, open, glass));
                if (home) walls.AddRange(Shutters(root, shutter, sideAt, s < 0f ? 90f : -90f, 1.1f, 0.85f, !open));
                if (open) walls.AddRange(WindowAt(root, new Vector3(s * (W / 2 - T - 0.02f), 1.75f, 0.1f), s < 0f ? -90f : 90f, 1.1f, 0.85f, false));
            }
            if (awningHex != null) walls.AddRange(Awning(root, awningHex, 2.5f));
            if (open) Lining(root, name, trim, walls);

            var tops = name switch
            {
                "Mercado" => Parapet(root, wall, trim, 0f),
                "Veterinario" => Parapet(root, wall, trim, 0.32f),
                "Pet Shop" => Parapet(root, wall, trim, 0f),
                "Padaria" => GableRoof(root, roof, wall, false, W, D, H, 1.75f),
                _ => GableRoof(root, roof, wall, true, W, D, H, 1.45f),
            };
            if (home || name == "Padaria")   // chamine (forno da padaria, fogao das casas)
            {
                var c = new Vector3(home ? 1.7f : -1.6f, H + (home ? 1.35f : 1.45f), home ? 0.9f : 1.0f);
                tops.Add(Part(root, "Chamine", Mat("ChamineTijolo", "#B9775C"), c, new Vector3(0.55f, 1.7f, 0.55f), false));
                tops.Add(Part(root, "Chamine topo", trim, c + Vector3.up * 0.88f, new Vector3(0.7f, 0.1f, 0.7f), false));
                Smoke(root, c + Vector3.up * 0.98f, home ? 0f : 0.36f, home ? 0.26f : 0.3f, home ? 0.36f : 0f);   // padaria de dia, casas do fim da tarde em diante
            }
            return tops;
        }

        // Dentro: meia parede revestida, com filete em cima. Ceramica onde se lava (veterinario, mercado), madeira nas outras.
        static void Lining(Transform root, string name, Material trim, List<GameObject> walls)
        {
            var m = name switch { "Veterinario" => Mat("BarraVet", "#9CC3CC"), "Mercado" => Mat("BarraMercado", "#D8B68A"), "Pet Shop" => Mat("BarraPet", "#C79A6B"), _ => Mat("BarraCida", "#E6D8C6") };
            const float top = 1.12f, thick = 0.03f; float ix = W / 2 - T - thick / 2f, iz = D / 2 - T - thick / 2f, side = (W - DoorW) / 2f - T;
            void Panel(Vector3 c, Vector3 s)
            {
                walls.Add(Part(root, "Barra", m, new Vector3(c.x, top / 2f, c.z), new Vector3(s.x, top, s.z), false));
                walls.Add(Part(root, "Filete", trim, new Vector3(c.x, top + 0.02f, c.z), new Vector3(s.x + (s.x < 0.1f ? 0.03f : 0f), 0.07f, s.z + (s.z < 0.1f ? 0.03f : 0f)), false));
            }
            Panel(new Vector3(0f, 0f, iz), new Vector3(W - 2 * T, 0f, thick));
            foreach (float s in new[] { -1f, 1f })
            {
                Panel(new Vector3(s * ix, 0f, 0f), new Vector3(thick, 0f, D - 2 * T));
                Panel(new Vector3(s * (DoorW / 2 + 0.06f + side / 2f), 0f, -iz), new Vector3(side - 0.1f, 0f, thick));
            }
        }
    }
}
