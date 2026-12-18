using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Barco da viagem (floresta e outras cidades): lancha de madeira com cabine, amarrada no fim do pier.
    // Coordenadas locais do pier: o barco fica a direita (x+), proa pro mar (z+).
    public static partial class GreyboxBuilder
    {
        static void Boat(Transform pier, Vector3 local, float pierTop)
        {
            var boat = new GameObject("Barco").transform;
            boat.SetParent(pier, false);
            const float sink = 0.25f;   // agua (y -0.2) passa acima da pintura azul do fundo
            boat.localPosition = local + Vector3.down * sink;
            boat.localRotation = Quaternion.Euler(0f, 4f, 0f);
            var d = boat.gameObject.AddComponent<Drift>();
            d.bob = 0.07f; d.bobSpeed = 1.1f; d.roll = 3.5f;   // sobe, desce, joga de lado e de proa
            // espuma da agua batendo no casco: fica no nivel do mar (filha do pier, nao do barco)
            var foam = new GameObject("Espuma do barco");
            foam.AddComponent<MeshFilter>().sharedMesh = HullFoamMesh(-0.2f + sink);
            var fm = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Espuma do barco.mat");
            if (fm == null) { fm = new Material(Shader.Find("Whiskers/HullFoam")); AssetDatabase.CreateAsset(fm, $"{MatDir}/Espuma do barco.mat"); }
            var fr = foam.AddComponent<MeshRenderer>(); fr.sharedMaterial = fm;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fr.receiveShadows = false;
            foam.transform.SetParent(pier, false);
            foam.transform.localPosition = new Vector3(local.x, -0.185f, local.z);
            foam.transform.localRotation = boat.localRotation;

            var hullGo = new GameObject("Casco");
            hullGo.AddComponent<MeshFilter>().sharedMesh = HullMesh();
            var hullMat = WithVertexColor(Mat("Casco do barco", "#FFFFFF"), wind: false);
            hullMat.SetFloat("_Cull", 0f);   // por dentro da borda tambem aparece
            hullGo.AddComponent<MeshRenderer>().sharedMaterial = hullMat;
            hullGo.transform.SetParent(boat, false);

            const float deckY = 0.32f;
            var wood = Mat("PisoPier", "#B88A5C");
            var cream = Mat("Cabine", "#F4EFE6");
            var roofM = Mat("Teto do barco", "#3F6FA3");
            var trim = Mat("Trunk", "#8A6A4F");
            // convés de tábuas
            for (int k = 0; k < 9; k++)
            {
                float z = -2.35f + k * 0.5f, w = HullHalfWidth(Mathf.InverseLerp(-2.6f, 2.9f, z), deckY) * 2f - 0.12f;
                if (w > 0.2f) Part(boat, "Tabua", wood, new Vector3(0f, deckY, z), new Vector3(w, 0.05f, 0.47f), false);
            }
            // cabine com janelas (acendem a noite), teto azul com beiral
            var cab = new GameObject("Cabine").transform;
            cab.SetParent(boat, false); cab.localPosition = new Vector3(0f, deckY, -1.1f);
            Part(cab, "Parede", cream, new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.2f, 1.6f), false);
            Part(cab, "Teto", roofM, new Vector3(0f, 1.27f, -0.05f), new Vector3(1.65f, 0.12f, 1.95f), false);
            Part(cab, "Rodape", trim, new Vector3(0f, 0.05f, 0f), new Vector3(1.44f, 0.1f, 1.64f), false);
            var vidro = Mat("Vidro do barco", "#35566B");
            var luzes = new GameObject("Janelas").transform; luzes.SetParent(cab, false);
            luzes.gameObject.AddComponent<NightLight>();
            var glow = MatUnlit("Glow", "#FFD58A");
            foreach (var (pos, size) in new[] {
                (new Vector3(0.71f, 0.75f, 0.25f), new Vector3(0.04f, 0.4f, 0.5f)), (new Vector3(0.71f, 0.75f, -0.45f), new Vector3(0.04f, 0.4f, 0.4f)),
                (new Vector3(-0.71f, 0.75f, 0.25f), new Vector3(0.04f, 0.4f, 0.5f)), (new Vector3(-0.71f, 0.75f, -0.45f), new Vector3(0.04f, 0.4f, 0.4f)),
                (new Vector3(0f, 0.8f, 0.81f), new Vector3(1.1f, 0.45f, 0.04f)) })
            {
                Part(cab, "Janela", vidro, pos, size, false);
                Part(luzes, "Brilho", glow, pos * 1.005f, size * 0.9f, false).GetComponent<Renderer>().enabled = false;
            }
            Part(cab, "Porta", trim, new Vector3(0f, 0.5f, -0.81f), new Vector3(0.5f, 0.95f, 0.04f), false);
            // lampiao no teto, na frente
            var lamp = new GameObject("Lampiao").transform;
            lamp.SetParent(cab, false); lamp.localPosition = new Vector3(0f, 1.33f, 0.75f);
            lamp.gameObject.AddComponent<NightLight>();
            Cyl(lamp, "Base", Mat("Pole", "#4A4550"), new Vector3(0f, 0.05f, 0f), new Vector3(0.16f, 0.05f, 0.16f));
            var bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbo.name = "Brilho"; Object.DestroyImmediate(bulbo.GetComponent<Collider>());
            bulbo.GetComponent<Renderer>().sharedMaterial = glow;
            bulbo.transform.SetParent(lamp, false); bulbo.transform.localPosition = Vector3.up * 0.2f; bulbo.transform.localScale = Vector3.one * 0.2f;
            Cyl(lamp, "Tampa", Mat("Pole", "#4A4550"), new Vector3(0f, 0.33f, 0f), new Vector3(0.18f, 0.03f, 0.18f));
            PointLight(lamp, "Luz", "#FFC978", new Vector3(0f, 0.2f, 0f), 2.5f, 6f).enabled = false;
            // mastro com bandeirinha
            Cyl(boat, "Mastro", trim, new Vector3(0f, deckY + 1.7f, 0.15f), new Vector3(0.09f, 1.7f, 0.09f));
            var flag = Part(boat, "Bandeira", Mat("FarolVermelho", "#D9534A"), new Vector3(0f, deckY + 3.15f, -0.15f), new Vector3(0.03f, 0.3f, 0.5f), false);

            Part(boat, "Faixa da bandeira", Mat("Amarelo", "#F2C14E"), new Vector3(0f, deckY + 3.15f, -0.2f), new Vector3(0.035f, 0.1f, 0.4f), false).transform.SetParent(flag.transform, true);
            // boia salva-vidas na lateral da cabine (lado do pier)
            var boia = Cyl(cab, "Boia", Mat("Boia", "#E8734F"), new Vector3(-0.74f, 0.6f, -0.35f), new Vector3(0.42f, 0.03f, 0.42f));
            boia.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Cyl(cab, "Boia miolo", cream, new Vector3(-0.755f, 0.6f, -0.35f), new Vector3(0.24f, 0.035f, 0.24f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // carga na proa: caixotes e rolo de corda
            Part(boat, "Caixote", Mat("Caixote", "#B88A5C"), new Vector3(0.2f, deckY + 0.22f, 1.0f), new Vector3(0.42f, 0.42f, 0.42f), false).transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            Part(boat, "Caixote", Mat("Caixote", "#B88A5C"), new Vector3(-0.25f, deckY + 0.17f, 1.3f), new Vector3(0.32f, 0.32f, 0.32f), false);
            var corda = Mat("Corda", "#D8C39A");
            Cyl(boat, "Rolo de corda", corda, new Vector3(0.15f, deckY + 0.06f, 1.75f), new Vector3(0.34f, 0.05f, 0.34f));
            // defensas brancas penduradas no lado do pier
            foreach (float z in new[] { -1.5f, 0f, 1.3f })
                Cyl(boat, "Defensa", cream, new Vector3(-HullHalfWidth(Mathf.InverseLerp(-2.6f, 2.9f, z), 0.2f) - 0.08f, 0.15f, z), new Vector3(0.18f, 0.22f, 0.18f));
            // cordas de amarrar: da popa e da proa ate o pier
            Rope(boat, corda, new Vector3(-0.85f, 0.55f, -2.2f), boat.InverseTransformPoint(pier.TransformPoint(new Vector3(local.x - 1.7f - 0.0f, pierTop + 0.1f, local.z - 2.6f))));
            Rope(boat, corda, new Vector3(-0.4f, 0.75f, 2.4f), boat.InverseTransformPoint(pier.TransformPoint(new Vector3(local.x - 1.7f - 0.0f, pierTop + 0.1f, local.z + 2.2f))));
        }

        // Anel em volta do casco na linha d'agua: de colado no casco (uv.y 0) ate 0.8 m pra fora (uv.y 1).
        static Mesh HullFoamMesh(float waterY)
        {
            const int S = 24;
            var outline = new List<Vector3>();
            for (int i = 0; i <= S; i++) { float s = i / (float)S; outline.Add(new Vector3(HullHalfWidth(s, waterY), 0f, Mathf.Lerp(-2.6f, 2.9f, s))); }
            for (int i = S; i >= 0; i--) { float s = i / (float)S; outline.Add(new Vector3(-HullHalfWidth(s, waterY), 0f, Mathf.Lerp(-2.6f, 2.9f, s))); }
            var center = new Vector3(0f, 0f, 0.15f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int n = outline.Count;
            for (int i = 0; i < n; i++)
            {
                var p = outline[i];
                var dir = (p - center); dir.y = 0f; dir.Normalize();
                v.Add(p - dir * 0.05f); v.Add(p + dir * 0.8f);
                uv.Add(new Vector2(i / (float)(n - 1), 0f)); uv.Add(new Vector2(i / (float)(n - 1), 1f));
            }
            for (int i = 0; i < n - 1; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            var m = new Mesh { name = "Espuma do barco" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            if (m.normals[0].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            return m;
        }

        static void Rope(Transform root, Material m, Vector3 a, Vector3 b)
        {
            var c = Cyl(root, "Corda", m, (a + b) / 2f, new Vector3(0.04f, (b - a).magnitude / 2f, 0.04f));
            c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        // Meia boca do casco na estacao s (0 popa, 1 proa) e altura y: popa larga (espelho), proa fina.
        static float HullHalfWidth(float s, float y)
        {
            const float B = 1.0f;
            float w = s < 0.45f ? Mathf.Lerp(0.82f, 1f, s / 0.45f) : Mathf.Pow(Mathf.Max(0f, Mathf.Cos((s - 0.45f) / 0.55f * Mathf.PI / 2f)), 0.75f);
            float bilge = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.45f, 0.15f, y)));   // fundo afina
            return B * w * bilge;
        }

        // Casco loftado: estacoes da popa a proa; perfil com linhas repetidas pra cor dura (fundo azul, branco, faixa vermelha).
        static Mesh HullMesh()
        {
            const int S = 16;
            var blue = new Color(0.12f, 0.22f, 0.36f, 0f) * 0.5f; blue.a = 0f;
            var white = new Color(0.95f, 0.93f, 0.88f) * 0.5f; white.a = 0f;
            var red = new Color(0.85f, 0.33f, 0.29f) * 0.5f; red.a = 0f;
            // (altura relativa: 0 quilha .. 1 borda, cor)
            var prof = new (float h, Color c)[] { (0f, blue), (0.3f, blue), (0.42f, blue), (0.42f, white), (0.78f, white), (0.78f, red), (0.92f, red), (0.92f, white), (1f, white) };
            var v = new List<Vector3>(); var col = new List<Color>(); var t = new List<int>();
            int P = prof.Length;
            float Keel(float s) => Mathf.Lerp(-0.45f, -0.05f, Mathf.Pow(Mathf.Max(0f, s - 0.6f) / 0.4f, 1.5f));
            float Sheer(float s) => Mathf.Lerp(0.55f, 0.95f, s * s);
            for (int side = -1; side <= 1; side += 2)
            {
                int start = v.Count;
                for (int i = 0; i <= S; i++)
                {
                    float s = i / (float)S, z = Mathf.Lerp(-2.6f, 2.9f, s);
                    for (int k = 0; k < P; k++)
                    {
                        float y = Mathf.Lerp(Keel(s), Sheer(s), prof[k].h);
                        float x = k == 0 ? 0f : HullHalfWidth(s, y) * side;
                        v.Add(new Vector3(x, y, z)); col.Add(prof[k].c);
                    }
                }
                for (int i = 0; i < S; i++)
                    for (int k = 0; k < P - 1; k++)
                    {
                        int a = start + i * P + k, b = a + P;
                        if (side > 0) t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                        else t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                    }
            }
            // espelho de popa: liga os dois lados em s = 0
            int R = (S + 1) * P;
            for (int k = 0; k < P - 1; k++)
            {
                int l = k, r = R + k;
                t.AddRange(new[] { l, l + 1, r, r, l + 1, r + 1 });
            }
            var m = new Mesh { name = "Casco" };
            m.SetVertices(v); m.SetColors(col); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
