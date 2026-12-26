using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Ar da cena: fumaca das chamines, polen em volta da Izzy, bruma rente ao mar e entre as arvores.
    // A bruma e feita de folhas deitadas em varias alturas: vista de cima flutua, e nao corta reto no chao nem nos bichos.
    public static partial class GreyboxBuilder
    {
        static ParticleSystem Breath(Transform parent, string name, Vector3 at, string hex, (float m, float t, float n) alpha, Vector2 size, Vector2 life, float rate, Vector3 drift, float grow, bool flat)
        {
            var go = Child(parent, name).gameObject; go.transform.position = at; go.transform.rotation = Quaternion.identity;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.prewarm = true; main.playOnAwake = false; main.duration = life.y; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f; main.maxParticles = Mathf.CeilToInt(rate * life.y) + 4; main.startLifetime = new(life.x, life.y); main.startSize = new(size.x, size.y); main.startRotation = new(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.08f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new(drift.x * 0.6f, drift.x * 1.3f); vel.y = new(drift.y * 0.8f, drift.y * 1.15f); vel.z = new(drift.z * 0.6f, drift.z * 1.3f);
            var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, grow)));
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var spin = ps.rotationOverLifetime; spin.enabled = true; spin.z = new(-0.06f, 0.06f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = PuffMat("Sopro", PuffTex()); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.maxParticleSize = 3f; if (flat) r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var air = go.AddComponent<Air>(); air.color = HexColor(hex); (air.morning, air.afternoon, air.night) = alpha;
            return ps;
        }

        static GameObject Smoke(Transform parent, Vector3 local, float morning, float afternoon, float night) =>
            Breath(parent, "Fumaca da chamine", parent.TransformPoint(local), "#EFE8EC", (morning, afternoon, night), new(0.26f, 0.42f), new(5f, 7f), 2.2f, new(0.28f, 0.5f, 0.1f), 3.4f, false).gameObject;

        // Fogo da fogueira: cinco linguas e a brasa numa malha so. Quem acende e o Campfire.
        static void Fire(Transform pit)
        {
            const string path = "Assets/Greybox/Meshes/Fogo.asset", matPath = MatDir + "/Fogo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh = m == null; if (fresh) m = new Mesh { name = "Fogo" }; else m.Clear();
            var pos = new List<Vector3>(); var uv = new List<Vector2>(); var k = new List<Vector4>(); var tri = new List<int>();
            void Quad(Vector3 at, Vector4 kind, float low)
            {
                int b = pos.Count;
                foreach (var c in new[] { new Vector2(-1f, low), new Vector2(1f, low), new Vector2(1f, 1f), new Vector2(-1f, 1f) }) { pos.Add(at); uv.Add(c); k.Add(kind); }
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            Quad(new Vector3(0f, 0.045f, 0f), new Vector4(0.42f, 0f, 0f, 1f), -1f);
            Quad(new Vector3(-0.17f, 0.08f, 0.12f), new Vector4(0.3f, 0.7f, 11.3f, 0f), 0f);
            Quad(new Vector3(0.18f, 0.08f, 0.08f), new Vector4(0.29f, 0.62f, 23.9f, 0f), 0f);
            Quad(new Vector3(0f, 0.1f, 0f), new Vector4(0.46f, 1.05f, 3.1f, 0f), 0f);
            Quad(new Vector3(-0.13f, 0.06f, -0.17f), new Vector4(0.24f, 0.48f, 37.7f, 0f), 0f);
            Quad(new Vector3(0.14f, 0.06f, -0.16f), new Vector4(0.25f, 0.55f, 51.2f, 0f), 0f);
            m.SetVertices(pos); m.SetUVs(0, uv); m.SetUVs(1, k); m.SetTriangles(tri, 0); m.bounds = new Bounds(new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.6f, 1.6f));
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath); if (mat == null) { mat = new Material(Shader.Find("Whiskers/Fire")); AssetDatabase.CreateAsset(mat, matPath); }
            var go = Child(pit, "Fogo").gameObject; go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            var light = PointLight(go.transform, "Luz do fogo", "#FF9A4E", new Vector3(0f, 0.95f, 0f), 4.2f, 6.5f);
            var up = pit.position + Vector3.up * 0.5f;
            Breath(pit, "Fumaca da fogueira", up + Vector3.up * 0.7f, "#EFE8EC", (0f, 0f, 0.22f), new(0.2f, 0.34f), new(3.5f, 5f), 1.8f, new(0.24f, 0.6f, 0.1f), 3.2f, false);
            var sparks = Breath(pit, "Fagulhas", up, "#FFB65A", (0f, 0f, 1f), new(0.025f, 0.05f), new(1f, 2.1f), 5f, new(0.16f, 0.85f, 0.08f), 0.3f, false);
            Object.DestroyImmediate(sparks.GetComponent<Air>());
            var main = sparks.main; main.prewarm = false; main.startColor = HexColor("#FFB65A"); var sh = sparks.shape; sh.radius = 0.2f;
            var noise = sparks.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.9f; noise.scrollSpeed = 0.5f;
            var fire = pit.gameObject.AddComponent<Campfire>(); fire.flames = r; fire.glow = light; fire.sparks = sparks;
        }

        static void Pollen(Transform izzy)
        {
            var ps = Breath(izzy, "Polen", izzy.position + Vector3.up * 1.6f, "#FFF2CC", (0.45f, 0.6f, 0f), new(0.025f, 0.05f), new(6f, 9f), 6f, new(0.18f, -0.03f, 0.08f), 1f, false);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(15f, 2.8f, 13f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.16f; noise.frequency = 0.35f; noise.scrollSpeed = 0.2f;
        }

        // points: por onde a bruma nasce (a altura de cada ponto e a da camada)
        static void Mist(Transform parent, string mesh, List<Vector3> points, string hex, (float, float, float) alpha, Vector2 size, float alive)
        {
            string path = $"Assets/Greybox/Meshes/{mesh}.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh = m == null; if (fresh) m = new Mesh { name = mesh }; else m.Clear();
            while (points.Count % 3 != 0) points.Add(points[^1]);
            m.SetVertices(points); m.SetTriangles(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, points.Count)), 0); m.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            var ps = Breath(parent, "Bruma", Vector3.zero, hex, alpha, size, new(13f, 19f), alive / 16f, new(0.22f, 0f, 0.09f), 1.35f, true);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Mesh; sh.meshShapeType = ParticleSystemMeshShapeType.Vertex; sh.mesh = m; sh.randomPositionAmount = 1.2f; sh.alignToDirection = false;
        }
    }
}
