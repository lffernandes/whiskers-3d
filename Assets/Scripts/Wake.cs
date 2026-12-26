using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Rastro do barco: a parte junto do casco anda com ele; o resto fica na agua onde o casco passou, segue a curva e some com o tempo.
    // Sem velocidade nada nasce: parado ou atracado, o que ficou pra tras se desfaz sozinho.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Wake : MonoBehaviour
    {
        public Transform boat; public float length = 5.5f, beam = 2f, life = 7f;
        [System.NonSerialized] public float force, thrust;   // velocidade (0 a 1) e quanto o motor empurra (0 a 1)
        public int Alive => trail.Count;

        struct Mark { public Vector3 at, side; public float born, force, thrust, track; }
        const int Across = 6, Near = 6, Max = 40;
        readonly List<Mark> trail = new();
        readonly List<Vector3> v = new(); readonly List<Vector4> uv = new(); readonly List<Color> c = new(); readonly List<int> tri = new();
        Mesh mesh; MeshRenderer show; float track; Vector3 was; int rows;

        void Start()
        {
            mesh = new Mesh { name = "Rastro" }; mesh.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = mesh; show = GetComponent<MeshRenderer>();
            transform.SetParent(null, false); transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); transform.localScale = Vector3.one;
            was = boat.position;
        }
        void OnDestroy() => Destroy(mesh);

        void LateUpdate()
        {
            if (boat == null) { Destroy(gameObject); return; }
            Vector3 at = boat.position, f = boat.forward; f.y = 0f; f.Normalize(); var side = Vector3.Cross(Vector3.up, f); at.y = 0f;
            float step = Vector3.Distance(at, was), now = Time.time; was = at;
            if (step > 6f) trail.Clear(); else track += step;   // mudou de lugar de uma vez: nada de risco no meio do mar
            var stern = at - f * length * 0.42f; float gap = Mathf.Max(0.45f, length * 0.075f);
            if (force > 0.03f && (trail.Count == 0 || (trail[0].at - stern).sqrMagnitude > gap * gap)) trail.Insert(0, new Mark { at = stern, side = side, born = now, force = force, thrust = thrust, track = track });
            while (trail.Count > 0 && (trail.Count > Max || now - trail[^1].born > life)) trail.RemoveAt(trail.Count - 1);
            show.enabled = force > 0.02f || trail.Count > 1;
            if (!show.enabled) return;

            v.Clear(); uv.Clear(); c.Clear(); rows = 0;
            float half = beam * 1.5f + length * 0.18f, total = length * 2.86f;
            for (int i = 0; i < Near; i++) { float s = length * 0.88f * i / (Near - 1f); Row(at + f * (length * 0.46f - s), side, half, s / total, track - s, force, thrust); }
            float along = length * 0.88f; var last = stern;
            foreach (var m in trail)
            {
                along += Vector3.Distance(last, m.at); last = m.at; float age = Mathf.Clamp01((now - m.born) / life);
                Row(m.at, m.side, half, Mathf.Min(along / total, 1f), m.track - length * 0.88f, m.force * (1f - age * age), m.thrust * (1f - age));
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c);
            if (tri.Count != (rows - 1) * Across * 6)
            {
                tri.Clear();
                for (int i = 0; i < rows - 1; i++) for (int j = 0; j < Across; j++) { int a = i * (Across + 1) + j, b = a + Across + 1; tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1); }
            }
            mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
        }

        void Row(Vector3 at, Vector3 side, float half, float y, float track, float force, float thrust)
        {
            for (int j = 0; j <= Across; j++) { float x = j / (float)Across * 2f - 1f; v.Add(at + side * (x * half)); uv.Add(new Vector4(x, y, x * half, track)); c.Add(new Color(force, thrust, 0f)); }
            rows++;
        }
    }
}
