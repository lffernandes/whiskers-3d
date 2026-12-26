using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Casa da Izzy: lar, abrigo dos gatos e base entre as missoes. Dois andares e uma escada de verdade.
    // Coordenadas locais da casa: porta em z = -D/2 (direita da tela), fundos em z = HomeBack (esquerda), x+ = norte
    // (alto da tela), x- = sul (parede virada pra camera, some com a Izzy dentro). Tudo em escala IzzyScale.
    //   terreo: sala na frente, cozinha nos fundos ao sul, canto dos gatos no meio ao sul, escada no norte com o bau
    //           embaixo, estacao de trabalho do morador no fundo norte (fim do corredor: ninguem passa por ela)
    //   em cima: quarto da Izzy, com a cama nos fundos e a chegada da escada ao lado
    public static partial class GreyboxBuilder
    {
        const float HomeBack = 5.3f;                       // parede dos fundos; as casas vizinhas param em D/2
        const float Ground2 = 0.06f, Ceiling = 2.5f, Floor2 = 2.62f, Knee = 1.15f, Eave = Floor2 + Knee, Ridge = Eave + 2.1f;
        const float StairZ = 0.15f, StairX = 2.26f, StairWide = 1.08f, Tread = 0.29f;
        const int Risers = 12;

        static void IzzyHome(Transform house, Material wall, Material roof)
        {
            // Building monta a casa comum da rua; aqui sai o miolo de um andar e entra o da Izzy (jardim e muro ficam)
            string[] old = { "Telhado", "Piso", "Parede_", "Frente_", "Rodape", "Luz ambiente" };
            foreach (Transform c in house.Cast<Transform>().ToList()) if (old.Any(c.name.StartsWith)) Object.DestroyImmediate(c.gameObject);

            var it = house.GetComponent<Interior>();
            it.floorY = Floor2;
            float zc = (HomeBack - D / 2) / 2f, depth = HomeBack + D / 2;
            house.GetComponent<HouseShell>().shell = new Bounds(new Vector3(0f, Ridge / 2f, zc), new Vector3(W + 0.4f, Ridge, depth + 0.4f));
            it.area = new Bounds(new Vector3(0f, Ridge / 2f, zc), new Vector3(W - 2 * T, Ridge, depth - 2 * T));
            var down = Child(house, "Terreo"); var up = Child(house, "Andar de cima");
            it.downstairs = down; it.upstairs = up;
            var sala = Mat("ParedeSala", "#F3E4C6"); var quarto = Mat("ParedeQuarto", "#E9D3DA");
            var branco = Mat("Caixilho", "#F4EEE2");

            // ---------- casca do terreo ----------
            Part(house, "Piso", Mat("FloorTerreo", "#BF8C5C"), new Vector3(0f, 0.03f, zc), new Vector3(W - 2 * T, 0.06f, depth - 2 * T));
            float side = (W - DoorW) / 2f, zf = -D / 2 + T / 2, zb = HomeBack - T / 2;
            var walls = new List<GameObject>();
            void Wall(string n, Vector3 c, Vector3 s, Vector3 inward)
            {
                var g = Part(house, n, wall, c, s); walls.Add(g);
                // forro por dentro: cor propria do comodo, sem pintar a fachada
                // nas paredes inteiras o forro para antes do canto: rente a face de fora, a ponta dele riscava a fachada de branco
                float cut = n.StartsWith("Parede") ? T : 0f;
                var f = Part(house, "Forro", sala, c + inward * (T / 2 + 0.012f), new Vector3(inward.x != 0 ? 0.024f : s.x - cut, s.y, inward.z != 0 ? 0.024f : s.z - cut), false); walls.Add(f);
                if (c.y > Ceiling * 0.75f) return;
                var rp = Part(house, "Rodape", branco, new Vector3(c.x, 0.13f, c.z) + inward * 0.02f, new Vector3(inward.x != 0 ? s.x + 0.02f : s.x - Mathf.Max(cut, 0.02f), 0.26f, inward.z != 0 ? s.z + 0.02f : s.z - Mathf.Max(cut, 0.02f)), false);   // como o forro: a ponta nao sai na fachada
                rp.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Wall("Parede_Fundo", new Vector3(0f, Ceiling / 2, zb), new Vector3(W, Ceiling, T), Vector3.back);
            Wall("Parede_Esq", new Vector3(-W / 2 + T / 2, Ceiling / 2, zc), new Vector3(T, Ceiling, depth), Vector3.right);
            Wall("Parede_Dir", new Vector3(W / 2 - T / 2, Ceiling / 2, zc), new Vector3(T, Ceiling, depth), Vector3.left);
            Wall("Frente_Esq", new Vector3(-DoorW / 2 - side / 2, Ceiling / 2, zf), new Vector3(side, Ceiling, T), Vector3.forward);
            Wall("Frente_Dir", new Vector3(DoorW / 2 + side / 2, Ceiling / 2, zf), new Vector3(side, Ceiling, T), Vector3.forward);
            Wall("Frente_Topo", new Vector3(0f, (DoorH + Ceiling) / 2, zf), new Vector3(DoorW, Ceiling - DoorH, T), Vector3.forward);

            // ---------- casca de cima ----------
            var upper = new List<GameObject>();
            foreach (float sx in new[] { -1f, 1f })
            {
                upper.Add(Part(up, "Mureta", wall, new Vector3(sx * (W / 2 - T / 2), (Ceiling + Eave) / 2, zc), new Vector3(T, Eave - Ceiling, depth)));
                upper.Add(Part(up, "Forro", quarto, new Vector3(sx * (W / 2 - T - 0.012f), Floor2 + Knee / 2, zc), new Vector3(0.024f, Knee, depth - 2 * T), false));
            }
            foreach (var (z, inward) in new[] { (-D / 2, 1f), (HomeBack - T, -1f) })
            {
                upper.Add(Gable(up, "Empena", wall, z, T, 0f));
                upper.Add(Gable(up, "Forro", quarto, inward > 0f ? z + T : z - 0.024f, 0.024f, T));
            }
            // laje com o vao da escada
            float x0 = -W / 2 + T, x1 = W / 2 - T, z0 = -D / 2 + T, z1 = HomeBack - T, hx = StairX - StairWide / 2, hz1 = StairZ + 11.5f * Tread;
            var chao = Mat("FloorQuarto", "#D1B992");
            void Slab(float ax, float bx, float az, float bz) => Part(up, "Laje", chao, new Vector3((ax + bx) / 2, (Ceiling + Floor2) / 2, (az + bz) / 2), new Vector3(bx - ax, Floor2 - Ceiling, bz - az));
            Slab(x0, hx, z0, z1); Slab(hx, x1, z0, StairZ); Slab(hx, x1, hz1, z1);

            // ---------- telhado de duas aguas, chamine e a agua-furtada virada pra camera ----------
            var tops = new List<GameObject>();
            float half = W / 2 + 0.28f, slope = Mathf.Atan2(Ridge - Eave, W / 2) * Mathf.Rad2Deg, len = half / Mathf.Cos(slope * Mathf.Deg2Rad);
            foreach (float sx in new[] { -1f, 1f })
            {
                var agua = Part(up, "Telhado", roof, new Vector3(sx * half / 2f, Ridge + 0.09f - Mathf.Tan(slope * Mathf.Deg2Rad) * half / 2f, zc), new Vector3(len + 0.06f, 0.16f, depth + 0.7f), false);
                Soften(agua, agua.transform.localScale, sx > 0f ? Tile.DownX : Tile.UpX);
                agua.transform.localRotation = Quaternion.Euler(0f, 0f, -sx * slope);
                tops.Add(agua);
                foreach (float z in new[] { -D / 2 - 0.36f, HomeBack + 0.36f })   // beiral branco na ponta das empenas
                {
                    var beiral = Part(up, "Beiral", branco, new Vector3(sx * half / 2f, Ridge + 0.02f - Mathf.Tan(slope * Mathf.Deg2Rad) * half / 2f, z), new Vector3(len + 0.04f, 0.2f, 0.07f), false);
                    beiral.transform.localRotation = Quaternion.Euler(0f, 0f, -sx * slope);
                    tops.Add(beiral);
                }
            }
            tops.Add(Part(up, "Cumeeira", roof, new Vector3(0f, Ridge + 0.17f, zc), new Vector3(0.34f, 0.12f, depth + 0.74f), false));
            tops.Add(Part(up, "Chamine", wall, new Vector3(1.5f, Ridge - 0.35f, 4.1f), new Vector3(0.6f, 1.7f, 0.6f), false));
            tops.Add(Part(up, "Chamine topo", branco, new Vector3(1.5f, Ridge + 0.53f, 4.1f), new Vector3(0.74f, 0.1f, 0.74f), false));
            tops.Add(Part(up, "Furtada", wall, new Vector3(-1.95f, Eave + 0.62f, zc), new Vector3(1.3f, 1.05f, 1.5f), false));
            foreach (float s in new[] { -1f, 1f })
            {
                var agua = Part(up, "Telhado furtada", roof, new Vector3(-1.95f, Eave + 1.36f, zc + s * 0.45f), new Vector3(1.6f, 0.1f, 1.08f), false);
                Soften(agua, agua.transform.localScale, s > 0f ? Tile.DownZ : Tile.UpZ);
                agua.transform.localRotation = Quaternion.Euler(s * 30f, 0f, 0f);
                tops.Add(agua);
            }
            tops.AddRange(Window(up, new Vector3(-2.6f, Eave + 0.62f, zc), true, 0.8f, 0.6f));

            // ---------- janelas: parede do sul (virada pra camera) e fachada de cima ----------
            foreach (float z in new[] { -0.9f, 1.75f, 4.1f }) walls.AddRange(Window(house, new Vector3(-W / 2, 1.55f, z), true, 1f, 0.8f));
            upper.AddRange(Window(up, new Vector3(0f, Floor2 + 0.95f, -D / 2), false, 1.3f, 0.85f));
            var janela = Cyl(up, "Janela redonda", MatUnlit("Glow", "#FFD58A"), new Vector3(0f, Eave + 1.15f, -D / 2 - 0.03f), new Vector3(0.6f, 0.03f, 0.6f));
            var moldura = Cyl(up, "Moldura", Mat("Cerca", "#F3EBDD"), new Vector3(0f, Eave + 1.15f, -D / 2 - 0.02f), new Vector3(0.78f, 0.02f, 0.78f));
            foreach (var g in new[] { janela, moldura }) { g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); upper.Add(g); }

            Stairs(down, up);
            Downstairs(down);
            Upstairs(up);
            NoClimbing(down, Ground2); NoClimbing(up, Floor2);

            Renderer[] R(IEnumerable<GameObject> gs) => gs.Select(g => g.GetComponent<Renderer>()).ToArray();
            it.roof = R(tops); it.walls = R(walls); it.upperWalls = R(upper);
        }

        // Movel baixo barra na altura da cintura: com a colisao do tamanho dele, a Izzy subiria no puff e no sofa como em degrau.
        static void NoClimbing(Transform level, float floor)
        {
            foreach (var c in level.GetComponentsInChildren<Collider>())
            {
                if (c.GetComponent<MeshFilter>() == null || c is not BoxCollider and not CapsuleCollider and not MeshCollider || c.name.StartsWith("Laje") || c.name is "Escada" or "Rampa" or "Guarda-corpo" or "Morador") continue;
                float high = (c.bounds.max.y - level.position.y) / IzzyScale - floor;
                if (high > 1f) continue;
                var t = c.transform;
                bool round = c is not BoxCollider;
                Object.DestroyImmediate(c);
                var b = t.gameObject.AddComponent<BoxCollider>();   // no espaco da peca, que ja vem esticada pela escala dela
                float half = t.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y, up = 1f / t.localScale.y, bottom = -half - (t.localPosition.y - half * t.localScale.y - floor) * up;
                if (t.parent != level) bottom = -half;
                b.center = new Vector3(0f, bottom + 0.55f * up, 0f);
                b.size = new Vector3(round ? 0.88f : 1f, 1.1f * up, round ? 0.88f : 1f);
            }
        }

        static Transform Child(Transform p, string name) { var t = new GameObject(name).transform; t.SetParent(p, false); return t; }

        // Empena: do teto do terreo ate a cumeeira. inset encolhe pros lados (forro por dentro das muretas).
        static GameObject Gable(Transform p, string name, Material m, float z, float thick, float inset)
        {
            string path = $"Assets/Greybox/Meshes/CasaIzzy_{name}.asset";
            float w = W / 2 - inset, bottom = inset > 0f ? Floor2 : Ceiling, k = (Ridge - Eave) / (W / 2);
            var o = new[] { new Vector2(-w, bottom), new Vector2(-w, Eave + k * inset), new Vector2(0f, Ridge), new Vector2(w, Eave + k * inset), new Vector2(w, bottom) };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            for (int face = 0; face < 2; face++)
            {
                int b = v.Count;
                foreach (var q in o) { v.Add(new Vector3(q.x, q.y, face == 0 ? 0f : thick)); n.Add(face == 0 ? Vector3.back : Vector3.forward); }
                for (int i = 1; i < 4; i++) { tr.Add(b); tr.Add(b + (face == 0 ? i : i + 1)); tr.Add(b + (face == 0 ? i + 1 : i)); }
            }
            for (int i = 0; i < 5; i++)
            {
                Vector2 a = o[i], c = o[(i + 1) % 5]; var nn = new Vector3(a.y - c.y, c.x - a.x, 0f).normalized; int b = v.Count;
                v.Add(new Vector3(a.x, a.y, 0f)); v.Add(new Vector3(a.x, a.y, thick)); v.Add(new Vector3(c.x, c.y, thick)); v.Add(new Vector3(c.x, c.y, 0f));
                for (int j = 0; j < 4; j++) n.Add(nn);
                tr.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear(); mesh.name = "CasaIzzy_" + name;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, v.Select(q => new Vector2(q.x + q.z, q.y)).ToList()); mesh.SetUVs(3, v.Select(q => new Vector3(q.x + q.z, q.y, 1f)).ToList()); mesh.SetTriangles(tr, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var g = new GameObject(name);
            g.transform.SetParent(p, false); g.transform.localPosition = new Vector3(0f, 0f, z);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (inset == 0f) g.AddComponent<BoxCollider>();
            return g;
        }

        // Janela por fora da parede: vidro, caixilho branco e o brilho da noite. south = parede do sul; senao, fachada.
        static IEnumerable<GameObject> Window(Transform p, Vector3 at, bool south, float w, float h) => WindowAt(p, at, south ? 90f : 0f, w, h);
        static IEnumerable<GameObject> WindowAt(Transform p, Vector3 at, float yaw, float w, float h, bool lit = true, string glass = null)
        {
            var t = Child(p, "Janela");
            t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var branco = Mat("Caixilho", "#F4EEE2");
            var list = new List<GameObject> { Part(t, "Vidro", glass != null ? Mat(glass, "#56636F") : lit ? Mat("VidroAceso", "#F6DFA8") : Mat("VidroJanela", "#A9C4CC"), new Vector3(0f, 0f, -0.015f), new Vector3(w, h, 0.02f), false) };
            foreach (float s in new[] { -1f, 1f }) list.Add(Part(t, "Caixilho", branco, new Vector3(s * (w / 2 + 0.05f), 0f, -0.03f), new Vector3(0.1f, h + 0.1f, 0.07f), false));
            list.Add(Part(t, "Caixilho", branco, new Vector3(0f, h / 2 + 0.05f, -0.03f), new Vector3(w + 0.22f, 0.1f, 0.07f), false));
            list.Add(Part(t, "Peitoril", branco, new Vector3(0f, -h / 2 - 0.05f, -0.06f), new Vector3(w + 0.32f, 0.1f, 0.14f), false));
            list.Add(Part(t, "Caixilho", branco, new Vector3(0f, 0f, -0.03f), new Vector3(0.05f, h, 0.05f), false));
            if (!lit) return list;
            var luz = Child(t, "Luz da janela"); luz.gameObject.AddComponent<NightLight>();
            var brilho = Part(luz, "Brilho", MatUnlit("Glow", "#FFD58A"), new Vector3(0f, 0f, -0.024f), new Vector3(w, h, 0.02f), false);
            brilho.GetComponent<Renderer>().enabled = false;
            list.Add(brilho);
            return list;
        }

        // Degraus soltos (dao pra ver o bau embaixo) e uma rampa invisivel que e onde ela pisa: sobe lisa, sem tranco.
        static void Stairs(Transform down, Transform up)
        {
            var t = Child(down, "Escada");
            var pau = Mat("CasaMadeira", "#A9714B"); var claro = Mat("CasaMadeiraClara", "#C99B6D");
            float rise = (Floor2 - Ground2) / Risers, run = Tread * 11.5f, y0 = Ground2 + rise * 0.5f, angle = Mathf.Atan2(rise, Tread) * Mathf.Rad2Deg;
            for (int i = 0; i < Risers - 1; i++)
                Part(t, "Degrau", claro, new Vector3(StairX, Ground2 + (i + 1) * rise - 0.045f, StairZ + (i + 0.5f) * Tread), new Vector3(StairWide - 0.1f, 0.09f, Tread + 0.05f), false);
            var mid = new Vector3(StairX, (y0 + Floor2) / 2f, StairZ + run / 2f);
            float len = run / Mathf.Cos(angle * Mathf.Deg2Rad);
            var tilt = Quaternion.Euler(-angle, 0f, 0f);
            GameObject Slanted(string n, Material m, float x, float lift, float thick, float wide, bool col)
            {
                var g = Part(t, n, m, new Vector3(x, mid.y, mid.z) + tilt * Vector3.up * lift, new Vector3(wide, thick, len), col);
                g.transform.localRotation = tilt;
                return g;
            }
            foreach (float s in new[] { -1f, 1f }) Slanted("Longarina", pau, StairX + s * (StairWide / 2 - 0.04f), -0.16f, 0.26f, 0.07f, false);
            Slanted("Rampa", Mat("FloorTerreo", "#BF8C5C"), StairX, -0.05f, 0.1f, StairWide, true).GetComponent<Renderer>().enabled = false;
            Slanted("Corrimao", pau, StairX - StairWide / 2 + 0.04f, 0.68f, 0.07f, 0.08f, false);
            for (int i = 0; i < 6; i++)
            {
                float k = (i + 0.5f) / 6f, y = Mathf.Lerp(y0, Floor2, k);
                Part(t, "Balaustre", pau, new Vector3(StairX - StairWide / 2 + 0.04f, y + 0.36f, StairZ + run * k), new Vector3(0.05f, 0.86f, 0.05f), false);
                // colisao em colunas de pe: uma placa inclinada avancaria e fecharia a entrada
                var grade = t.gameObject.AddComponent<BoxCollider>();
                grade.center = new Vector3(StairX - StairWide / 2 + 0.02f, y + 0.4f, StairZ + run * k); grade.size = new Vector3(0.06f, 1.2f, run / 6f);
            }
            // em cima: guarda-corpo em volta do vao, aberto na chegada
            float gx = StairX - StairWide / 2 - 0.05f, z1 = StairZ + run - 0.15f, z0 = StairZ - 0.06f;
            Rail(up, new Vector3(gx, Floor2, z0), new Vector3(gx, Floor2, z1));
            Rail(up, new Vector3(gx, Floor2, z0), new Vector3(W / 2 - T, Floor2, z0));
        }

        static void Rail(Transform p, Vector3 a, Vector3 b)
        {
            var t = Child(p, "Guarda-corpo");
            var pau = Mat("CasaMadeira", "#A9714B");
            t.localPosition = a; t.localRotation = Quaternion.LookRotation(b - a);
            float len = (b - a).magnitude;
            Part(t, "Corrimao", pau, new Vector3(0f, 0.74f, len / 2), new Vector3(0.09f, 0.07f, len), false);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.34f));
            for (int i = 0; i <= n; i++) Part(t, "Balaustre", pau, new Vector3(0f, 0.36f, len * i / n), new Vector3(0.05f, 0.72f, 0.05f), false);
            var col = t.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, len / 2); col.size = new Vector3(0.08f, 1.2f, len);
        }

        // Ponto de uso (Spot) preso na casa, no chao onde a Izzy para.
        static T Place<T>(Transform p, string name, Vector3 at, float radius) where T : Spot
        {
            var g = Child(p, name); g.localPosition = at;
            var s = g.gameObject.AddComponent<T>(); s.radius = radius;
            return s;
        }

        static GameObject Tilt(GameObject g, float x, float y, float z) { g.transform.localRotation = Quaternion.Euler(x, y, z); return g; }

        static readonly string[] livros = { "#C9463D", "#6A9FD4", "#EEA324", "#8DBF7A", "#B48FB5" };

        static void Downstairs(Transform p)
        {
            const float f = Ground2;
            var branco = Mat("Caixilho", "#F4EEE2");
            var ferro = Mat("Pole", "#4A4550");

            // ---------- sala ----------
            Movel(p, "TapeteSala", new Vector3(-1.35f, f, -0.75f));
            Movel(p, "SofaIzzy", new Vector3(-1.8f, f, -1.85f), 0f, new Vector2(1.72f, 0.74f));
            Movel(p, "MesaCentro", new Vector3(-1.35f, f, -0.7f), 0f, new Vector2(0.66f, 0.66f));
            Abajur(p, "AbajurMesa", new Vector3(-1.47f, f + 0.3f, -0.53f), 0.35f, 1.3f);   // de pe, deste lado, tapava a Izzy
            Movel(p, "Passadeira", new Vector3(0.35f, f, 1.7f));
            var lanterna = Place<LanternPickup>(p, "Lanterna na mesa", new Vector3(-1.17f, f + 0.32f, -0.55f), 1.3f);
            lanterna.promptHeight = 0.75f;
            lanterna.transform.localRotation = Quaternion.Euler(0f, 143f, 0f);
            PrefabUtility.InstantiatePrefab(LanternPrefab(), lanterna.transform);

            // mesa do notebook, encostada na parede do norte: a tela olha pra camera
            Movel(p, "MesaNotebook", new Vector3(2.42f, f, -1.35f), -90f, new Vector2(1.35f, 0.66f));
            var note = Child(p, "Notebook"); note.localPosition = new Vector3(2.36f, f + 0.55f, -1.3f); note.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Part(note, "Base", ferro, new Vector3(0f, 0.012f, 0f), new Vector3(0.46f, 0.024f, 0.3f), false);
            Part(note, "Teclas", Mat("TeclasCasa", "#CFC7BD"), new Vector3(0f, 0.027f, 0.02f), new Vector3(0.4f, 0.008f, 0.16f), false);
            Tilt(Part(note, "Tampa", ferro, new Vector3(0f, 0.17f, 0.19f), new Vector3(0.46f, 0.32f, 0.02f), false), 14f, 0f, 0f);
            Tilt(Part(note, "Tela do notebook", MatUnlit("TelaNotebook", "#BFE3E8"), new Vector3(0f, 0.17f, 0.176f), new Vector3(0.42f, 0.28f, 0.006f), false), 14f, 0f, 0f);
            Movel(p, "BanquinhoSala", new Vector3(1.72f, f, -1.95f), 0f, new Vector2(0.37f, 0.37f));
            Abajur(p, "AbajurMesa", new Vector3(2.52f, f + 0.55f, -1.85f), 0.35f);
            Plant(p, new Vector3(2.6f, f, -0.46f), 0.62f, true);

            Place<DecorStation>(p, "Melhorias da casa", new Vector3(1.75f, f, -1.25f), 0.95f);

            Movel(p, "EstanteLivros", new Vector3(1.35f, f, -2.12f), 0f, new Vector2(0.52f, 0.34f));   // longe do pe da escada

            // ---------- canto dos gatos: bacia de banho, prateleira de curativos, caminha, potes ----------
            Cyl(p, "Tapete dos gatos", Mat("TapeteGatos", "#A8D1C8"), new Vector3(-2.0f, f + 0.01f, 1.95f), new Vector3(1.5f, 0.01f, 1.9f));
            var bacia = Child(p, "Bacia"); bacia.localPosition = new Vector3(-2.25f, f, 1.6f);
            Movel(bacia, "Bacia", Vector3.zero, 0f, new Vector2(0.72f, 0.72f));
            Cyl(bacia, "Agua da bacia", Mat("AguaBacia", "#8FD0E8"), new Vector3(0f, 0.285f, 0f), new Vector3(0.68f, 0.02f, 0.68f));
            foreach (var (bx, bz, s) in new[] { (-0.16f, 0.1f, 0.17f), (0.02f, 0.18f, 0.13f), (-0.2f, -0.06f, 0.12f), (0.17f, -0.14f, 0.1f) }) Ball(bacia, "Espuma", branco, new Vector3(bx, 0.32f, bz), s);
            Ball(bacia, "Esponja", Mat("AlmofadaMostarda", "#EEA324"), new Vector3(0.3f, 0.33f, 0.16f), 0.11f);
            var canto = Place<CatCorner>(p, "Canto dos gatos", new Vector3(-1.42f, f, 1.6f), 1f);
            canto.tub = Child(p, "Gato no banho"); canto.tub.localPosition = new Vector3(-2.08f, f + 0.12f, 1.6f);
            canto.floor = Child(p, "Gato no curativo"); canto.floor.localPosition = new Vector3(-0.75f, f, 1.9f);
            canto.foam = bacia.Cast<Transform>().Where(x => x.name == "Espuma").ToArray();
            Movel(p, "ArmarioGatos", new Vector3(-2.58f, f, 2.5f), 90f, new Vector2(0.6f, 0.4f));
            Movel(p, "CaminhaGato", new Vector3(-1.55f, f, 2.55f));
            Movel(p, "PotesGato", new Vector3(-2.6f, f, 3.16f), 90f);
            Movel(p, "ArranhadorCasa", new Vector3(-2.5f, f, 0.62f), 90f, new Vector2(0.42f, 0.42f));

            // ---------- cozinha: bancada nos fundos, fogao, pia, geladeira e a mesa ----------
            Movel(p, "Cozinha", new Vector3(-1.45f, f, 4.79f), 180f, new Vector2(2.62f, 0.6f));
            Movel(p, "GeladeiraIzzy", new Vector3(0.28f, f, 4.79f), 180f, new Vector2(0.66f, 0.6f));
            Movel(p, "PrateleiraCozinha", new Vector3(-1.5f, 1.6f, 4.96f), 180f);
            Movel(p, "MesaCozinha", new Vector3(-1.75f, f, 3.6f), 180f, new Vector2(0.75f, 0.75f));
            Cyl(p, "Vasinho", Mat("Vaso", "#B5654A"), new Vector3(-1.75f, f + 0.6f, 3.6f), new Vector3(0.14f, 0.06f, 0.14f));
            Flowers(p, new Vector3(-1.75f, f + 0.64f, 3.6f), new Vector2(0.05f, 0.05f), 4, 77, 0, 1, 0.14f);
            foreach (float x in new[] { -2.4f, -1.1f }) Movel(p, "BancoCozinha", new Vector3(x, f, 3.55f), 0f, new Vector2(0.32f, 0.32f));

            // ---------- bau embaixo da parte alta da escada ----------
            var bau = Child(p, "Bau"); bau.localPosition = new Vector3(2.15f, f, 2.85f); bau.localRotation = Quaternion.Euler(0f, 90f, 0f);   // a frente do bau olha pra sala
            Movel(bau, "BauCaixa", Vector3.zero, 180f, new Vector2(0.92f, 0.57f));
            var tampa = Child(bau, "Tampa"); tampa.localPosition = new Vector3(0f, 0.4f, 0.27f);
            Movel(tampa, "BauTampa", Vector3.zero, 180f);
            Place<Chest>(p, "Abrir bau", new Vector3(1.45f, f, 2.85f), 0.9f).lid = tampa;

            // ---------- estacao do morador: mesa em L no fundo norte ----------
            var tampoEscuro = Mat("CasaMadeiraEscura", "#6B4A3A");
            const float top = Ground2 + 0.40f;   // mesa na altura de quem esta sentado
            Part(p, "Mesa do computador", tampoEscuro, new Vector3(1.82f, top - 0.03f, 4.75f), new Vector3(1.75f, 0.06f, 0.66f));
            foreach (float x in new[] { 1.02f, 2.62f }) Part(p, "Perna", ferro, new Vector3(x, f + 0.17f, 4.78f), new Vector3(0.05f, 0.34f, 0.5f), false);
            var codigo = Screen(p, new Vector3(1.47f, top, 4.9f), -16f, "TelaCodigo");
            var cena = Screen(p, new Vector3(2.15f, top, 4.9f), 16f, "TelaCena");
            Part(p, "Teclado", ferro, new Vector3(1.75f, top + 0.012f, 4.545f), new Vector3(0.46f, 0.025f, 0.15f), false);
            var teclas = Part(p, "Teclas", Mat("TeclasCasa", "#CFC7BD"), new Vector3(1.75f, top + 0.028f, 4.545f), new Vector3(0.43f, 0.012f, 0.125f), false);
            var mouse = Part(p, "Mouse", Mat("TeclasCasa", "#CFC7BD"), new Vector3(2.03f, top + 0.018f, 4.485f), new Vector3(0.07f, 0.035f, 0.11f), false);
            Part(p, "Gabinete", ferro, new Vector3(2.62f, f + 0.25f, 4.2f), new Vector3(0.26f, 0.5f, 0.5f));
            Part(p, "Luz do gabinete", MatUnlit("LuzGabinete", "#8FE0C8"), new Vector3(2.62f, f + 0.25f, 3.945f), new Vector3(0.05f, 0.34f, 0.01f), false);
            Movel(p, "EstacaoItens", new Vector3(1.82f, top, 4.75f), 180f);
            const float cx = 1.78f, cz = 4.27f;
            Cyl(p, "Cadeira", Mat("CadeiraCasa", "#5B6470"), new Vector3(cx, f + 0.215f, cz), new Vector3(0.46f, 0.04f, 0.46f), true);
            Cyl(p, "Cadeira pe", ferro, new Vector3(cx, f + 0.1f, cz), new Vector3(0.07f, 0.09f, 0.07f));
            Cyl(p, "Cadeira base", ferro, new Vector3(cx, f + 0.02f, cz), new Vector3(0.44f, 0.02f, 0.44f));
            Part(p, "Cadeira encosto", Mat("CadeiraCasa", "#5B6470"), new Vector3(cx, f + 0.5f, cz - 0.21f), new Vector3(0.38f, 0.4f, 0.05f), false);
            Part(p, "Cadeira haste", ferro, new Vector3(cx, f + 0.32f, cz - 0.21f), new Vector3(0.06f, 0.3f, 0.03f), false);
            Resident(p, new Vector3(cx, f, cz), teclas.transform, mouse.transform, codigo, cena);
            PointLight(p, "Luz dos monitores", "#9CC8E8", new Vector3(1.8f, 1.1f, 4.4f), 0.7f, 1.8f);

            // luz de fundo quente, uma por metade da casa
            PointLight(p, "Luz da sala", "#FFC98A", new Vector3(-0.4f, 2.15f, -0.6f), 1.3f, 5f);
            PointLight(p, "Luz da cozinha", "#FFD7A0", new Vector3(-0.9f, 2.15f, 3.3f), 1.6f, 5f);
        }

        // Monitor: a tela tem material proprio (Dweller anima).
        static Renderer Screen(Transform p, Vector3 at, float yaw, string mat)
        {
            var ferro = Mat("Pole", "#4A4550");
            var t = Child(p, "Monitor"); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Part(t, "Pe", ferro, new Vector3(0f, 0.01f, 0f), new Vector3(0.24f, 0.02f, 0.16f), false);
            Part(t, "Haste", ferro, new Vector3(0f, 0.1f, 0.02f), new Vector3(0.05f, 0.18f, 0.04f), false);
            Part(t, "Moldura", ferro, new Vector3(0f, 0.36f, 0f), new Vector3(0.64f, 0.4f, 0.035f), false);
            var tela = GameObject.CreatePrimitive(PrimitiveType.Quad); tela.name = mat;
            Object.DestroyImmediate(tela.GetComponent<Collider>());
            var m = MatUnlit(mat, "#FFFFFF");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Casa/{mat}.png"));
            tela.GetComponent<Renderer>().sharedMaterial = m;
            tela.transform.SetParent(t, false); tela.transform.localPosition = new Vector3(0f, 0.36f, -0.019f); tela.transform.localScale = new Vector3(0.6f, 0.36f, 1f);
            return tela.GetComponent<Renderer>();
        }

        // Quem mora aqui e trabalha no computador (Art/izzy_v4_build.py, CHAR=morador): mesmo corpo, maos e clipes da Izzy.
        static void Resident(Transform p, Vector3 seat, Transform keys, Transform mouse, Renderer code, Renderer scene)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(IzzyAnimSetup.DwellerPath);
            if (fbx == null) { Debug.LogError("[Greybox] Falta Morador_V4.fbx (Art/izzy_v4_build.py, CHAR=morador)"); return; }
            var t = Child(p, "Morador"); t.localPosition = seat + new Vector3(0f, 0f, 0.16f); t.localScale = Vector3.one / IzzyScale;   // o quadril do clipe recua
            var art = (GameObject)PrefabUtility.InstantiatePrefab(fbx, t);
            art.name = "Morador_Modelo";
            AttachAnimator(art);
            IzzyAnimSetup.Dress(art, IzzyAnimSetup.DwellerPath);
            art.AddComponent<IzzyFace>();
            var d = art.AddComponent<Dweller>();
            d.keyboard = keys; d.mouse = mouse; d.code = code; d.scene = scene;
            var c = t.gameObject.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 0.6f, -0.12f); c.radius = 0.3f; c.height = 1.3f;
        }

        static void Upstairs(Transform p)
        {
            const float f = Floor2;
            var branco = Mat("Caixilho", "#F4EEE2");
            Movel(p, "TapeteQuarto", new Vector3(-0.35f, f, 2.3f));

            // cama: cabeceira nos fundos, de frente pra quem chega pela escada
            Movel(p, "CamaIzzy", new Vector3(-1.45f, f, 4.0f), 180f, new Vector2(1.6f, 2.1f)).name = "Cama base";
            Movel(p, "CriadoMudo", new Vector3(-0.3f, f, 4.86f), 180f, new Vector2(0.46f, 0.42f));
            Abajur(p, "AbajurMesa", new Vector3(-0.38f, f + 0.48f, 4.9f), 0.35f);
            // fio vermelho da casa, aqui em varal de fotos em cima da cabeceira
            var fio = Mat("FioVermelho", "#C23A33", painted: false);
            Part(p, "Varal", fio, new Vector3(-1.45f, f + 1.5f, 5.06f), new Vector3(1.9f, 0.025f, 0.02f), false);
            for (int i = 0; i < 5; i++)
            {
                float x = -2.2f + i * 0.375f;
                Tilt(Part(p, "Foto", branco, new Vector3(x, f + 1.35f, 5.05f), new Vector3(0.22f, 0.26f, 0.015f), false), 0f, 0f, i % 2 * 8f - 4f);
                Tilt(Part(p, "Foto", Mat("FotoCasa" + i, livros[i]), new Vector3(x, f + 1.37f, 5.04f), new Vector3(0.17f, 0.16f, 0.012f), false), 0f, 0f, i % 2 * 8f - 4f);
            }

            // comoda e penteadeira (a Izzy e vaidosa, GDD 19.1), na metade da frente
            Movel(p, "ComodaIzzy", new Vector3(2.48f, f, -1.2f), -90f, new Vector2(1.42f, 0.57f));
            Movel(p, "Passadeira", new Vector3(1.55f, f, -1.2f));
            Movel(p, "PenteadeiraIzzy", new Vector3(-2.42f, f, -0.2f), 90f, new Vector2(1.2f, 0.55f));
            Movel(p, "BanquinhoQuarto", new Vector3(-1.85f, f, -0.2f), 0f, new Vector2(0.37f, 0.37f));
            Movel(p, "CaminhaGato", new Vector3(0.6f, f, -0.95f));
            Movel(p, "CestoMantas", new Vector3(-2.5f, f, 2.5f), 0f, new Vector2(0.4f, 0.4f));
            Plant(p, new Vector3(-1.3f, f, -1.95f), 0.9f, true);
            Plant(p, new Vector3(2.5f, f, 4.85f), 0.7f, true);
            // cantinho de leitura na janela da frente
            Movel(p, "PoltronaIzzy", new Vector3(-0.15f, f, -1.75f), 0f, new Vector2(0.78f, 0.72f));
            Abajur(p, "AbajurChao", new Vector3(-0.78f, f, -2.02f), 1.3f, 1.4f, new Vector2(0.24f, 0.24f));
            Movel(p, "PilhaLivros", new Vector3(0.42f, f, -2.08f), 15f);
            Movel(p, "CestoLas", new Vector3(-0.78f, f, -1.42f), 0f, new Vector2(0.34f, 0.34f));
            PointLight(p, "Luz do quarto", "#FFC9A0", new Vector3(-0.2f, f + 1.8f, 1.6f), 2f, 6.5f);
        }

        static GameObject Ball(Transform p, string name, Material m, Vector3 at, float size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * size;
            return g;
        }

        static void Plant(Transform p, Vector3 at, float k, bool solid)
        {
            Cyl(p, "Vaso", Mat("Vaso", "#C9746A"), at + new Vector3(0f, 0.16f * k, 0f), new Vector3(0.36f, 0.16f, 0.36f) * k, solid);
            var plant = Tree(p.TransformPoint(at + new Vector3(0f, 0.3f * k, 0f)), null, null, "Arbusto", Mat("Leaf", "#8DBF7A"));
            plant.name = "Planta";
            plant.transform.localScale *= 0.42f * k;
            plant.transform.SetParent(p, true);
        }

        // Placa residencial oval num suporte de ferro, presa na fachada ao lado da janela da sala. Sai da parede de lado:
        // a fachada e quase de perfil pra camera, e chapada nela ninguem leria. As letras sao pecas em relevo (so "IZZY", que ja existia).
        static void IzzyPlaque(Transform house)
        {
            var deco = house.Find("Fachada da Izzy");   // some junto com a parede da frente
            var t = Child(deco, "Placa da casa");
            t.localPosition = new Vector3(-2.72f, 1.98f, -D / 2 - 0.56f);
            t.localRotation = Quaternion.Euler(0f, 90f, 0f);   // -z dela = sul; x dela = pra fora da parede
            var ferro = Mat("Pole", "#4A4550"); var moldura = Mat("CasaMadeira", "#A9714B"); var fundo = Mat("Placa", "#FBF3E6"); var letra = Mat("LetraPlaca", "#4A3530", painted: false);
            GameObject Disc(string n, Material m, float w, float h, float thick) => Tilt(Cyl(t, n, m, Vector3.zero, new Vector3(w, thick / 2f, h)), 90f, 0f, 0f);
            Disc("Moldura", moldura, 0.98f, 0.58f, 0.07f);
            Disc("Placa", fundo, 0.86f, 0.46f, 0.09f);
            Part(t, "Suporte", ferro, new Vector3(-0.01f, 0.43f, 0f), new Vector3(1.06f, 0.04f, 0.04f), false);
            Tilt(Part(t, "Suporte", ferro, new Vector3(-0.42f, 0.56f, 0f), new Vector3(0.34f, 0.03f, 0.03f), false), 0f, 0f, -42f);
            Part(t, "Chapa", ferro, new Vector3(-0.535f, 0.48f, 0f), new Vector3(0.03f, 0.42f, 0.12f), false);
            foreach (float x in new[] { -0.24f, 0.24f }) Part(t, "Corrente", ferro, new Vector3(x, 0.34f, 0f), new Vector3(0.025f, 0.18f, 0.025f), false);
            foreach (float face in new[] { -1f, 1f })   // le dos dois lados
            {
                var l = Child(t, "Letras"); l.localPosition = new Vector3(0f, 0f, face * 0.05f); l.localRotation = Quaternion.Euler(0f, face < 0f ? 0f : 180f, 0f);
                void Bar(float x, float y, float w, float h, float ang = 0f) => Tilt(Part(l, "Letra", letra, new Vector3(x, y, 0f), new Vector3(w, h, 0.02f), false), 0f, 0f, ang);
                Bar(-0.27f, 0f, 0.042f, 0.2f);
                foreach (float x in new[] { -0.12f, 0.06f }) { Bar(x, 0.08f, 0.13f, 0.04f); Bar(x, -0.08f, 0.13f, 0.04f); Bar(x, 0f, 0.042f, 0.185f, -33f); }
                Bar(0.235f, -0.05f, 0.042f, 0.1f); Bar(0.2f, 0.05f, 0.04f, 0.125f, 34f); Bar(0.27f, 0.05f, 0.04f, 0.125f, -34f);
            }
        }
    }
}
