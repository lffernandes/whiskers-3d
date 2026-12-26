using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Barco da viagem (Art/mar_build.py, barco() e cabine()) e o encosto de cada pier. O casco segue os pontos do Ferry (Gunwale, Step, Deck, Helm).
    // Referencial do barco atracado: +z = proa, -x = terra, origem 25 cm abaixo do nivel 0. Cada lugar da o ponto, o giro e a rota.
    public static partial class GreyboxBuilder
    {
        const float OffDeck = 1.56f;                  // da beira do piso ao meio do barco
        const float PierTop = 0.6f, Sink = 0.25f;    // piso dos tres embarques; agua (y -0.2) um pouco acima da pintura azul do fundo

        /// <summary>posts: onde as cordas de popa e de proa estao amarradas em terra (mesmo referencial). As pontas de la nunca se mexem.</summary>
        static Ferry Harbor(Transform parent, Vector3 at, Quaternion turn, Ferry.Dock place, params Vector3[] posts)
        {
            at.y -= Sink;
            var spot = new GameObject("Embarque").AddComponent<Ferry>();
            spot.transform.SetParent(parent, true);
            spot.transform.position = at + turn * place.ground;
            spot.radius = 1.7f; spot.promptHeight = 1.7f;
            var ship = Child(spot.transform, "Barco"); ship.SetPositionAndRotation(at, turn);
            var boat = Child(ship, "Casco e carga");   // so este joga com a agua
            spot.boat = ship; spot.hull = boat; spot.dock = place;
            // espuma em volta do casco: a altura vem da agua, no shader
            var foam = new GameObject("Espuma do barco");
            foam.AddComponent<MeshFilter>().sharedMesh = HullFoamMesh(-0.2f + Sink);
            var fr = foam.AddComponent<MeshRenderer>(); fr.sharedMaterial = FoamMat();
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fr.receiveShadows = false;
            foam.transform.SetParent(ship, false);
            spot.ring = fr;
            spot.wake = Trail(ship, 5.5f, 2f);

            SeaModel("Barco", boat);
            const float deckY = 0.32f;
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
            var ferro = Mat("MarFerro", SeaColors["MarFerro"]);
            var lamp = new GameObject("Lampiao").transform;
            lamp.SetParent(cab, false); lamp.localPosition = new Vector3(0f, 1.36f, 0.75f);
            lamp.gameObject.AddComponent<NightLight>();
            Cyl(lamp, "Base", ferro, new Vector3(0f, 0.05f, 0f), new Vector3(0.16f, 0.05f, 0.16f));
            Ball(lamp, "Brilho", glow, Vector3.up * 0.2f, 0.2f).GetComponent<Renderer>().enabled = false;
            Cyl(lamp, "Vidro", Mat("LampadaFria", "#F3E6C4"), new Vector3(0f, 0.2f, 0f), new Vector3(0.13f, 0.11f, 0.13f));   // apagado, a tampa parecia solta no ar
            Cyl(lamp, "Tampa", ferro, new Vector3(0f, 0.33f, 0f), new Vector3(0.18f, 0.03f, 0.18f));
            PointLight(lamp, "Luz", "#FFC978", new Vector3(0f, 0.2f, 0f), 2.5f, 6f).enabled = false;
            // bandeirinha no mastro da popa
            var pano = Child(boat, "Pano da popa"); pano.localPosition = new Vector3(0f, 2.98f, -2.24f);
            var flag = pano.gameObject.AddComponent<Pennant>(); flag.hinge = Vector3.zero; flag.axis = Vector3.up; flag.rest = 0f; flag.swing = 11f;
            var solto = Child(pano, "Bandeira solta");
            Part(solto, "Tecido", Mat("MarVinho", SeaColors["MarVinho"]), new Vector3(0f, 0f, -0.25f), new Vector3(0.025f, 0.3f, 0.5f), false);
            Part(solto, "Faixa", Mat("MarMostarda", SeaColors["MarMostarda"]), new Vector3(0f, 0f, -0.26f), new Vector3(0.03f, 0.09f, 0.44f), false);

            // cordas: a malha nasce no poste e o Ferry aponta a outra ponta pro cunho do barco
            spot.cleats = new[] { new Vector3(-0.82f, 0.73f, -2.3f), new Vector3(-0.44f, 1.0f, 2.2f) };
            spot.lines = new Transform[posts.Length];
            for (int i = 0; i < posts.Length; i++)
            {
                var l = spot.lines[i] = Child(spot.transform, "Amarra"); Vector3 a = at + turn * posts[i], b = at + turn * spot.cleats[i];
                Cord(l, Mat("Corda", "#D8C39A"), Vector3.zero, Vector3.forward, 0.05f, 0.022f, twist: false);
                l.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); l.localScale = new Vector3(1f, 1f, (b - a).magnitude);
            }
            spot.spray = Spray(ship, "Respingo", 40);
            spot.spray.transform.localPosition = new Vector3(0f, 0.1f, 2.55f);
            return spot;
        }

        static Material FoamMat()
        {
            string path = $"{MatDir}/Espuma do barco.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Whiskers/HullFoam")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        // Encosto fixo do pier: longarina, defensas de madeira com borracha e o patamar por onde ela passa pro barco (z = 0,78).
        // Mesmo referencial do barco, com x = 0 na beira do piso. Nada aqui se mexe.
        static void Berth(Transform parent, Vector3 at, Quaternion turn, float z0, float z1, Material deck, Material beam, params float[] fenders)
        {
            var r = Child(parent, "Encosto"); r.SetPositionAndRotation(at + turn * new Vector3(-OffDeck, 0f, 0f), turn);
            Part(r, "Longarina", beam, new Vector3(0.335f, PierTop - 0.4f, (z0 + z1) / 2f), new Vector3(0.07f, 0.15f, z1 - z0), false);
            foreach (float z in fenders)
            {
                Part(r, "Defensa", beam, new Vector3(0.395f, PierTop - 0.62f, z), new Vector3(0.06f, 1.2f, 0.2f), false);
                Part(r, "Defensa borracha", Mat("Pneu", "#3B3740"), new Vector3(0.44f, PierTop - 0.6f, z), new Vector3(0.05f, 1.0f, 0.13f), false);
                foreach (float y in new[] { -0.2f, -0.55f }) Tilt(Cyl(r, "Parafuso", Mat("Pole", "#4A4550"), new Vector3(0.43f, PierTop + y, z + 0.082f), new Vector3(0.025f, 0.012f, 0.025f)), 0f, 0f, 90f);
            }
            for (int i = 0; i < 3; i++) Part(r, "Patamar", deck, new Vector3(0.068f + i * 0.122f, PierTop - 0.035f, 0.78f), new Vector3(0.112f, 0.07f, 1.3f), false);
            foreach (float z in new[] { 0.3f, 1.26f })
            {
                Part(r, "Apoio do patamar", beam, new Vector3(0.17f, PierTop - 0.12f, z), new Vector3(0.36f, 0.1f, 0.1f), false);
                Part(r, "Mao francesa", beam, new Vector3(0.17f, PierTop - 0.29f, z), new Vector3(0.38f, 0.07f, 0.08f), false).transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
            }
        }

        // Escada de ferro da agua ate passar do piso. out = pra fora do pier.
        static void Ladder(Transform root, Vector3 at, Vector3 outward, float top)
        {
            var l = Child(root, "Escada da agua"); l.localPosition = at; l.localRotation = Quaternion.LookRotation(outward);
            var ferro = Mat("Pole", "#4A4550");
            foreach (float x in new[] { -0.2f, 0.2f })
                Tube(l, "Montante", ferro, new[] { new Vector3(x, -0.95f, 0.1f), new Vector3(x, top, 0.1f), new Vector3(x, top + 0.42f, 0.09f), new Vector3(x, top + 0.52f, 0.02f), new Vector3(x, top + 0.52f, -0.12f), new Vector3(x, top + 0.42f, -0.2f), new Vector3(x, top, -0.21f) }, _ => 0.022f, 8);
            for (float y = -0.65f; y < top; y += 0.25f) Tilt(Cyl(l, "Degrau", ferro, new Vector3(0f, y, 0.1f), new Vector3(0.035f, 0.2f, 0.035f)), 0f, 0f, 90f);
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

        // Meia boca do casco na estacao s (0 popa, 1 proa) e altura y: popa larga (espelho), proa fina.
        static float HullHalfWidth(float s, float y)
        {
            const float B = 1.0f;
            float w = s < 0.45f ? Mathf.Lerp(0.82f, 1f, s / 0.45f) : Mathf.Pow(Mathf.Max(0f, Mathf.Cos((s - 0.45f) / 0.55f * Mathf.PI / 2f)), 0.75f);
            float bilge = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.45f, 0.15f, y)));   // fundo afina
            return B * w * bilge;
        }
    }
}
