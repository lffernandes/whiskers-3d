using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Barco da viagem: lancha de madeira com cabine, a mesma nos tres lugares. O casco segue o Ferry (pontos Gunwale, Step, Deck, Helm).
    // Referencial do barco atracado: +z = proa, -x = terra. Cada lugar da o ponto, o giro e a rota.
    public static partial class GreyboxBuilder
    {
        static Ferry Harbor(Transform parent, Vector3 at, Quaternion turn, Ferry.Dock place, Vector3 moorStern, Vector3 moorBow)
        {
            const float sink = 0.25f;   // agua (y -0.2) passa acima da pintura azul do fundo
            at.y -= sink;
            Vector3 W(Vector3 local) => at + turn * local;
            var spot = new GameObject("Embarque").AddComponent<Ferry>();
            spot.transform.SetParent(parent, true);
            spot.transform.position = W(place.ground);
            spot.radius = 1.7f; spot.promptHeight = 1.7f;
            var ship = Child(spot.transform, "Barco"); ship.SetPositionAndRotation(at, turn);
            var boat = Child(ship, "Casco e carga");   // so este joga com a agua
            spot.boat = ship; spot.hull = boat; spot.dock = place;
            // espuma da agua batendo no casco: fica no nivel do mar
            var foam = new GameObject("Espuma do barco");
            foam.AddComponent<MeshFilter>().sharedMesh = HullFoamMesh(-0.2f + sink);
            var fm = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Espuma do barco.mat");
            if (fm == null) { fm = new Material(Shader.Find("Whiskers/HullFoam")); AssetDatabase.CreateAsset(fm, $"{MatDir}/Espuma do barco.mat"); }
            var fr = foam.AddComponent<MeshRenderer>(); fr.sharedMaterial = fm;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fr.receiveShadows = false;
            foam.transform.SetParent(ship, false);
            foam.transform.localPosition = Vector3.up * (sink - 0.185f);
            spot.wake = Wake(ship, 5.5f, 2f);

            var hullGo = new GameObject("Casco");
            hullGo.AddComponent<MeshFilter>().sharedMesh = HullMesh();
            var hullMat = WithVertexColor(Mat("Casco do barco", "#FFFFFF"), wind: false);
            hullMat.SetColor("_ShadowColor", HexColor("#CDBFC6"));   // como os outros barcos: creme na sombra nao vira rosa
            hullMat.SetFloat("_Cull", 0f);   // por dentro da borda tambem aparece
            hullGo.AddComponent<MeshRenderer>().sharedMaterial = hullMat;
            hullGo.transform.SetParent(boat, false);

            const float deckY = 0.32f;
            var wood = Mat("PisoPier", "#B88A5C");
            var cream = Mat("Cabine", "#F4EFE6");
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
            SeaModel("Cabine", cab);
            var luzes = new GameObject("Janelas").transform; luzes.SetParent(cab, false);
            luzes.gameObject.AddComponent<NightLight>();
            var glow = MatUnlit("Glow", "#FFD58A");
            foreach (var (pos, size) in new[] {
                (new Vector3(0.71f, 0.78f, 0.33f), new Vector3(0.045f, 0.36f, 0.4f)), (new Vector3(0.71f, 0.78f, -0.33f), new Vector3(0.045f, 0.36f, 0.4f)),
                (new Vector3(-0.71f, 0.78f, 0.33f), new Vector3(0.045f, 0.36f, 0.4f)), (new Vector3(-0.71f, 0.78f, -0.33f), new Vector3(0.045f, 0.36f, 0.4f)),
                (new Vector3(0f, 0.8f, 0.81f), new Vector3(1.0f, 0.4f, 0.045f)) })
            {
                Part(luzes, "Brilho", glow, pos * 1.005f, size * 0.9f, false).GetComponent<Renderer>().enabled = false;
            }
            // lampiao no teto, na frente
            var lamp = new GameObject("Lampiao").transform;
            lamp.SetParent(cab, false); lamp.localPosition = new Vector3(0f, 1.33f, 0.75f);
            lamp.gameObject.AddComponent<NightLight>();
            Cyl(lamp, "Base", Mat("Pole", "#4A4550"), new Vector3(0f, 0.05f, 0f), new Vector3(0.16f, 0.05f, 0.16f));
            var bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbo.name = "Brilho"; Object.DestroyImmediate(bulbo.GetComponent<Collider>());
            bulbo.GetComponent<Renderer>().sharedMaterial = glow;
            bulbo.transform.SetParent(lamp, false); bulbo.transform.localPosition = Vector3.up * 0.2f; bulbo.transform.localScale = Vector3.one * 0.2f;
            Cyl(lamp, "Vidro", Mat("LampadaFria", "#F3E6C4"), new Vector3(0f, 0.2f, 0f), new Vector3(0.13f, 0.11f, 0.13f));   // apagado, a tampa parecia solta no ar
            Cyl(lamp, "Tampa", Mat("Pole", "#4A4550"), new Vector3(0f, 0.33f, 0f), new Vector3(0.18f, 0.03f, 0.18f));
            PointLight(lamp, "Luz", "#FFC978", new Vector3(0f, 0.2f, 0f), 2.5f, 6f).enabled = false;
            // mastro com bandeirinha, na popa: a frente e da Izzy
            Cyl(boat, "Mastro", trim, new Vector3(0f, deckY + 1.45f, -2.15f), new Vector3(0.08f, 1.45f, 0.08f));
            var flag = Part(boat, "Bandeira", Mat("FarolVermelho", "#D9534A"), new Vector3(0f, deckY + 2.65f, -2.44f), new Vector3(0.03f, 0.3f, 0.5f), false);
            Part(boat, "Faixa da bandeira", Mat("Amarelo", "#F2C14E"), new Vector3(0f, deckY + 2.65f, -2.49f), new Vector3(0.035f, 0.1f, 0.4f), false).transform.SetParent(flag.transform, true);
            // posto de quem conduz: degrau de embarque, banco atravessado, coluna e timao
            float top = Ferry.Deck.y;
            Part(boat, "Degrau", wood, new Vector3(-0.62f, (top + Ferry.Step.y) / 2f, Ferry.Step.z), new Vector3(0.28f, Ferry.Step.y - top, 0.42f), false);
            Part(boat, "Banco", wood, new Vector3(0f, top + 0.285f, 0.5f), new Vector3(1.3f, 0.05f, 0.34f), false);
            foreach (float x in new[] { -0.52f, 0.52f }) Part(boat, "Pe do banco", trim, new Vector3(x, top + 0.13f, 0.5f), new Vector3(0.07f, 0.26f, 0.28f), false);
            Part(boat, "Coluna do timao", cream, new Vector3(0f, (top + Ferry.Helm.y - 0.08f) / 2f, Ferry.Helm.z + 0.12f), new Vector3(0.2f, Ferry.Helm.y - top - 0.08f, 0.14f), false);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 28; i++) { float a = i / 28f * Mathf.PI * 2f; ring.Add(Ferry.Helm + new Vector3(Mathf.Cos(a) * 0.15f, Mathf.Sin(a) * 0.15f, 0f)); }
            Tube(boat, "Timao", trim, ring, _ => 0.016f, 8);
            foreach (float a in new[] { 0f, 60f, 120f }) Part(boat, "Raio do timao", trim, Ferry.Helm, new Vector3(0.36f, 0.02f, 0.02f), false).transform.localRotation = Quaternion.Euler(0f, 0f, a);
            Tilt(Cyl(boat, "Cubo do timao", Mat("Amarelo", "#F2C14E"), Ferry.Helm + Vector3.forward * 0.02f, new Vector3(0.07f, 0.03f, 0.07f)), 90f, 0f, 0f);
            var corda = Mat("Corda", "#D8C39A");
            // defensas brancas penduradas no lado do pier
            foreach (float z in new[] { -1.5f, 0f, 1.3f })
                Cyl(boat, "Defensa", cream, new Vector3(-HullHalfWidth(Mathf.InverseLerp(-2.6f, 2.9f, z), 0.2f) - 0.08f, 0.15f, z), new Vector3(0.18f, 0.22f, 0.18f));
            // cordas de amarrar: soltas na hora de partir
            var ropes = Child(boat, "Amarras");
            Rope(ropes, corda, new Vector3(-0.85f, 0.55f, -2.2f), moorStern);
            Rope(ropes, corda, new Vector3(-0.4f, 0.75f, 2.4f), moorBow);
            spot.ropes = ropes.gameObject;

            // prancha de embarque: o Ferry apoia um lado em terra e o outro na borda
            var plank = Child(spot.transform, "Prancha");
            float len = Vector3.Distance(place.plankEnd, Ferry.Gunwale) + 0.16f;
            Part(plank, "Prancha", wood, Vector3.down * 0.03f, new Vector3(0.52f, 0.05f, len), false);
            for (float z = -len / 2f + 0.2f; z < len / 2f - 0.1f; z += 0.32f) Part(plank, "Travessa", trim, new Vector3(0f, 0.004f, z), new Vector3(0.46f, 0.022f, 0.04f), false);
            Vector3 p0 = W(place.plankEnd), p1 = W(Ferry.Gunwale);
            plank.SetPositionAndRotation((p0 + p1) / 2f, Quaternion.LookRotation(p1 - p0));
            spot.plank = plank;
            return spot;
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
            Cord(root, m, a, b, 0.06f, 0.022f);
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
