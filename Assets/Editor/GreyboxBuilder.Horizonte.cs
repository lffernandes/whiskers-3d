using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Horizonte visto do pier: farol numa pedra la na frente, ilhota com coqueiros e arvores ao lado,
    // veleiros passeando, boias e morros apagados pela neblina. Tudo longe: sem sombra, sem colisao.
    public static partial class GreyboxBuilder
    {
        static void Horizon(Material ground, Material trunk, Material leaf)
        {
            var root = new GameObject("Horizonte").transform;
            var side = Vector3.Cross(Vector3.up, pierDir).normalized;   // esquerda de quem olha do pier
            var o = pierStart;

            // farol bem na frente do pier, numa pedra
            Lighthouse(root, o + pierDir * 190f);
            // ilha ao lado, com praia, grama, coqueiros e arvores
            SmallIsland(root, ground, trunk, leaf, o + pierDir * 95f - side * 60f, 20f, 11, true);
            // ilhota do outro lado, so pedra e dois coqueiros
            SmallIsland(root, ground, trunk, leaf, o + pierDir * 140f + side * 75f, 8f, 5, false);
            // morros la no fundo, a neblina deixa azulados
            var morro = Mat("Morro", "#7E9C88");
            for (int i = 0; i < 5; i++)
            {
                var p = o + pierDir * (300f + i % 2 * 50f) + side * (-160f + i * 80f);
                var m = Rock(p + Vector3.down * 3f, 1f, 31 * i + 7, false);
                m.name = "Morro";
                m.transform.localScale = new Vector3(70f + i * 13 % 30, 26f + i * 7 % 14, 45f);
                m.GetComponent<Renderer>().sharedMaterial = WithVertexColor(morro, wind: false);
                m.transform.SetParent(root, true);
            }
            // veleiros e boias
            Sailboat(root, o + pierDir * 120f + side * 25f, 0, 7f);
            Sailboat(root, o + pierDir * 170f - side * 40f, 1, 10f);
            Sailboat(root, o + pierDir * 230f + side * 110f, 2, 14f);
            Buoy(root, o + pierDir * 26f + side * 6f, "#E4574A");
            Buoy(root, o + pierDir * 34f - side * 7f, "#F2F0E8");

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) Object.DestroyImmediate(ps.gameObject);   // folha caindo a 100 m ninguem ve
        }

        static void Lighthouse(Transform root, Vector3 at)
        {
            var f = new GameObject("Farol").transform;
            f.SetParent(root, false);
            f.SetPositionAndRotation(at, Quaternion.LookRotation(pierDir));   // local -z (porta, casinha) olha pro pier
            for (int i = 0; i < 7; i++)   // pedra em volta da base
            {
                float a = i * 51f * Mathf.Deg2Rad;
                var r = Rock(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (4f + i % 3), 5f + i % 3 * 1.5f, 13 * i + 5, false);
                r.transform.position += Vector3.down * 0.8f;
                r.transform.SetParent(f, true);
            }
            var rocha = Rock(at, 9f, 3, false); rocha.transform.SetParent(f, true);
            Material white = Mat("FarolBranco", "#F4EFE6"), red = Mat("FarolVermelho", "#D9534A"), dark = Mat("FarolFerro", "#3E3A44");
            // torre em faixas que afinam
            const int bands = 6; const float bandH = 2.2f, baseY = 2.6f;
            for (int i = 0; i < bands; i++)
            {
                float r = Mathf.Lerp(2.1f, 1.45f, i / (float)(bands - 1));
                Cyl(f, "Torre", i % 2 == 0 ? white : red, new Vector3(0f, baseY + bandH * (i + 0.5f), 0f), new Vector3(r * 2f, bandH / 2f, r * 2f));
            }
            float topY = baseY + bandH * bands;
            Cyl(f, "Varanda", dark, new Vector3(0f, topY + 0.15f, 0f), new Vector3(4.0f, 0.15f, 4.0f));
            Cyl(f, "Guarda-corpo", dark, new Vector3(0f, topY + 0.8f, 0f), new Vector3(3.9f, 0.04f, 3.9f));
            Cyl(f, "Lanterna", Mat("FarolVidro", "#FFF1C2"), new Vector3(0f, topY + 1.3f, 0f), new Vector3(2.2f, 1.0f, 2.2f));
            var telhado = Mat("FarolTelhado", "#C4483F");
            var teto = Cone(f, "Teto", telhado, new Vector3(0f, topY + 2.3f, 0f), 1.55f, 1.6f);
            // porta e janelinhas subindo a torre
            var porta = Mat("FarolPorta", "#5B3E2E");
            Part(f, "Porta", porta, new Vector3(0f, baseY + 1.0f, -2.08f), new Vector3(0.9f, 1.8f, 0.12f), false);
            var janela = Mat("Vidro do barco", "#35566B");
            for (int i = 1; i < bands; i += 2)
            {
                float r = Mathf.Lerp(2.1f, 1.45f, i / (float)(bands - 1));
                float a = i * 70f * Mathf.Deg2Rad;
                var w = Part(f, "Janela", janela, new Vector3(Mathf.Sin(a) * r, baseY + bandH * (i + 0.5f), -Mathf.Cos(a) * r), new Vector3(0.45f, 0.7f, 0.1f), false);
                w.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            Cyl(f, "Ponta", dark, new Vector3(0f, topY + 4.1f, 0f), new Vector3(0.2f, 0.3f, 0.2f));
            // casinha do faroleiro
            var casa = new GameObject("Casa do faroleiro").transform;
            casa.SetParent(f, false); casa.localPosition = new Vector3(4.2f, 2.4f, -1.5f);
            Part(casa, "Parede", white, new Vector3(0f, 1.1f, 0f), new Vector3(3.6f, 2.2f, 2.8f), false);
            Part(casa, "Telhado", telhado, new Vector3(0f, 2.4f, 0f), new Vector3(4.0f, 0.4f, 3.2f), false);
            Part(casa, "Porta", porta, new Vector3(0f, 0.75f, -1.42f), new Vector3(0.7f, 1.4f, 0.06f), false);
            foreach (float x in new[] { -1.81f, 1.81f }) Part(casa, "Janela", janela, new Vector3(x, 1.2f, 0f), new Vector3(0.06f, 0.6f, 0.7f), false);
            // luz de noite: lampada que brilha e dois feixes girando
            var luz = new GameObject("Luz").transform;
            luz.SetParent(f, false); luz.localPosition = new Vector3(0f, topY + 1.3f, 0f);
            luz.gameObject.AddComponent<NightLight>();
            var bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbo.name = "Brilho"; Object.DestroyImmediate(bulbo.GetComponent<Collider>());
            bulbo.GetComponent<Renderer>().sharedMaterial = MatUnlit("Glow", "#FFD58A");
            bulbo.transform.SetParent(luz, false); bulbo.transform.localScale = Vector3.one * 2.4f;   // passa do vidro: a lanterna inteira brilha
            var giro = new GameObject("Giro").transform;
            giro.SetParent(luz, false);
            giro.gameObject.AddComponent<Drift>().spin = 36f;   // uma volta a cada 10 s
            var feixe = BeamMat("Feixe do farol", false, 1.4f);
            var cone = BeamCone();
            foreach (float yaw in new[] { 0f, 180f })
            {
                var b = new GameObject("Brilho feixe");
                b.AddComponent<MeshFilter>().sharedMesh = cone;
                var r = b.AddComponent<MeshRenderer>(); r.sharedMaterial = feixe; r.enabled = false;
                b.transform.SetParent(giro, false);
                b.transform.localRotation = Quaternion.Euler(-2f, yaw, 0f);   // um tiquinho pra baixo: varre o mar
            }
            // halo em volta da lanterna: pisca forte quando um feixe passa virado pra camera
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "Brilho halo"; Object.DestroyImmediate(halo.GetComponent<Collider>());
            var hr = halo.GetComponent<Renderer>(); hr.sharedMaterial = BeamMat("Halo do farol", true, 1.6f); hr.enabled = false;
            halo.transform.SetParent(giro, false);
            halo.transform.localScale = Vector3.one * 9f;
            // reflexo da lanterna no mar: faixa de brilho que tremula abaixo do farol
            var refl = GameObject.CreatePrimitive(PrimitiveType.Quad);
            refl.name = "Brilho reflexo"; Object.DestroyImmediate(refl.GetComponent<Collider>());
            var rr = refl.GetComponent<Renderer>(); rr.sharedMaterial = BeamMat("Reflexo do farol", true, 0.5f); rr.enabled = false;
            refl.transform.SetParent(luz, false);   // dentro da luz: o NightLight acende e apaga junto
            refl.transform.position = f.position + Vector3.up * 0.2f - pierDir * 14f;
            refl.transform.localScale = new Vector3(5f, 4f, 1f);
        }

        // Cone aberto ao longo de +z: ponta na lanterna, 60 m de alcance; uv.y = 0 na ponta, 1 no fim.
        static Mesh BeamCone()
        {
            const int n = 14; const float len = 60f, r0 = 0.5f, r1 = 6f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var nm = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f, 0f);   // achatado: feixe largo, baixo
                v.Add(d * r0); v.Add(d * r1 + Vector3.forward * len);
                uv.Add(new Vector2(i / (float)n, 0f)); uv.Add(new Vector2(i / (float)n, 1f));
                var normal = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -(r1 - r0) / len).normalized;
                nm.Add(normal); nm.Add(normal);
            }
            for (int i = 0; i < n; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            var m = new Mesh { name = "Feixe" };
            m.SetVertices(v); m.SetNormals(nm); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.forward * len / 2f, new Vector3(r1 * 2f, r1 * 2f, len));
            return m;
        }

        static Material BeamMat(string name, bool halo, float intensity)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/Beam")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Whiskers/Beam");
            m.SetColor("_Color", new Color(1f, 0.86f, 0.55f));
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Halo", halo ? 1f : 0f);
            if (halo) m.EnableKeyword("_HALO"); else m.DisableKeyword("_HALO");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Cone(Transform root, string name, Material m, Vector3 local, float radius, float height, int n = 16)
        {
            var v = new List<Vector3> { Vector3.up * height };
            var t = new List<int>();
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius); }
            for (int i = 0; i < n; i++) { t.Add(0); t.Add(1 + (i + 1) % n); t.Add(1 + i); }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            g.transform.SetParent(root, false); g.transform.localPosition = local;
            return g;
        }

        // Ilha redonda irregular: praia na beira, grama no meio (mesmo chao da ilha principal, uv.x = areia).
        static void SmallIsland(Transform root, Material ground, Material trunk, Material leaf, Vector3 c, float R, int seed, bool green)
        {
            var isl = new GameObject("Ilha").transform;
            isl.SetParent(root, false);
            const int N = 40;
            (float k, float y, float sand)[] rings = green
                ? new[] { (0f, 1.1f, 0f), (0.55f, 0.9f, 0f), (0.78f, 0.45f, 0.5f), (0.9f, 0.1f, 1f), (1f, -0.5f, 1f) }
                : new[] { (0f, 0.6f, 1f), (0.7f, 0.3f, 1f), (1f, -0.5f, 1f) };
            float Wob(float a) => 1f + 0.12f * Mathf.Sin(3f * a + seed) + 0.07f * Mathf.Sin(5f * a + seed * 2f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var (k, y, s) in rings)
                for (int i = 0; i < N; i++)
                {
                    float a = i * Mathf.PI * 2f / N;
                    v.Add(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R * k * Wob(a) + Vector3.up * y);
                    uv.Add(new Vector2(s, 0f));
                }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < N; i++)
                {
                    int a = r * N + i, b = r * N + (i + 1) % N, cc = a + N, d = b + N;
                    t.AddRange(new[] { a, cc, b, b, cc, d });
                }
            MeshObject("Ilha chao", ground, v, t, uv).transform.SetParent(isl, true);
            var rnd = new System.Random(seed);
            float Rf() => (float)rnd.NextDouble();
            // pedras na beira
            for (int i = 0; i < (green ? 5 : 7); i++)
            {
                float a = Rf() * Mathf.PI * 2f;
                Rock(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R * 0.85f * Wob(a), 1.5f + Rf() * 2f, seed * 17 + i, false).transform.SetParent(isl, true);
            }
            // coqueiros na beira da grama, olhando pro mar
            for (int i = 0; i < (green ? 7 : 2); i++)
            {
                float a = (i + Rf() * 0.5f) * Mathf.PI * 2f / (green ? 7 : 2);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = c + d * R * (green ? 0.7f : 0.4f) * Wob(a) + Vector3.up * (green ? 0.6f : 0.45f);
                Palm(p, d, i % 2 == 0).transform.SetParent(isl, true);
            }
            if (!green) return;
            // arvores no miolo
            for (int i = 0; i < 9; i++)
            {
                float a = Rf() * Mathf.PI * 2f, rr = Mathf.Sqrt(Rf()) * R * 0.45f;
                Tree(c + new Vector3(Mathf.Cos(a) * rr, 1.05f, Mathf.Sin(a) * rr), trunk, leaf).transform.SetParent(isl, true);
            }
        }

        static void Sailboat(Transform root, Vector3 at, int i, float circle)
        {
            var b = new GameObject("Veleiro").transform;
            b.SetParent(root, false);
            b.SetPositionAndRotation(at + Vector3.down * 0.2f, Quaternion.Euler(0f, i * 70f, 0f));
            string[] hulls = { "#3F6FA3", "#C9573F", "#EDE6D6" };
            Part(b, "Casco", Mat($"Casco{i}", hulls[i]), new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 5f), false);
            Part(b, "Proa", Mat($"Casco{i}", hulls[i]), new Vector3(0f, 0.35f, 2.8f), new Vector3(1.1f, 0.7f, 1.0f), false).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Part(b, "Convés", Mat("PisoPier", "#B88A5C"), new Vector3(0f, 0.72f, 0f), new Vector3(1.4f, 0.06f, 4.6f), false);
            Cyl(b, "Mastro", Mat("Trunk", "#8A6A4F"), new Vector3(0f, 3.4f, 0.3f), new Vector3(0.14f, 2.8f, 0.14f));
            // vela triangular (dois lados)
            var sail = new Mesh { name = "Vela" };
            sail.SetVertices(new List<Vector3> { new(0f, 1.1f, 0.4f), new(0f, 6.0f, 0.4f), new(0f, 1.1f, -2.3f), new(0f, 1.1f, 0.4f), new(0f, 1.1f, -2.3f), new(0f, 6.0f, 0.4f) });
            sail.SetTriangles(new[] { 0, 1, 2, 3, 4, 5 }, 0);
            sail.RecalculateNormals(); sail.RecalculateBounds();
            var sg = new GameObject("Vela");
            sg.AddComponent<MeshFilter>().sharedMesh = sail;
            sg.AddComponent<MeshRenderer>().sharedMaterial = Mat("Vela", "#FBF6EC");
            sg.transform.SetParent(b, false);
            var d = b.gameObject.AddComponent<Drift>();
            d.bob = 0.12f; d.roll = 3f; d.circle = circle; d.circleSpeed = 0.004f + i * 0.001f;
        }

        static void Buoy(Transform root, Vector3 at, string hex)
        {
            var b = new GameObject("Boia").transform;
            b.SetParent(root, false);
            b.position = at + Vector3.down * 0.25f;
            Cyl(b, "Boia", Mat($"Boia{hex}", hex), new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.45f, 0.7f));
            Cone(b, "Topo", Mat($"Boia{hex}", hex), new Vector3(0f, 0.8f, 0f), 0.35f, 0.6f);
            var d = b.gameObject.AddComponent<Drift>();
            d.bob = 0.1f; d.bobSpeed = 1.3f; d.roll = 6f;
        }
    }
}
