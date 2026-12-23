using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Mira no chao pra jogar brinquedo ou mexer a varinha: mouse aponta; WASD, setas ou analogico empurram o ponto.
    // Mostra o lugar da queda e, no arremesso, o arco; fica terracota onde nao da.
    public class Aim
    {
        const float Gravity = 9.81f;
        public Vector3 Point { get; private set; }
        public bool Valid { get; private set; }
        public bool Active { get; private set; }

        Transform from;
        float max, min;
        LineRenderer ring, arc;
        Ui.Prompt prompt;
        static readonly Color Good = new(0.95f, 0.76f, 0.31f), Bad = new(0.79f, 0.40f, 0.29f);
        static readonly RaycastHit[] hits = new RaycastHit[24];

        public static bool Confirm
        {
            get => Controls.Confirm || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        }

        public static void Style(LineRenderer l, float width, Color c)
        {
            l.sharedMaterial = Resources.Load<Material>("Props/Linha");
            l.widthMultiplier = width;
            l.startColor = l.endColor = c;
            l.numCapVertices = l.numCornerVertices = 3;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
        }

        public void Begin(Transform izzy, Vector3 start, float reach, float nearest)
        {
            from = izzy; max = reach; min = nearest;
            Active = true;
            if (ring == null)
            {
                ring = new GameObject("Mira").AddComponent<LineRenderer>();
                arc = new GameObject("Arco").AddComponent<LineRenderer>();
                Style(ring, 0.035f, Good); Style(arc, 0.025f, Good);
                ring.loop = true; ring.positionCount = 28; arc.positionCount = 0;
                ring.alignment = LineAlignment.TransformZ;
                ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
            ring.gameObject.SetActive(true); arc.gameObject.SetActive(true);
            Set(start);
        }

        public void Hide()
        {
            Active = false;
            prompt?.Hide();
            if (ring != null) { ring.gameObject.SetActive(false); arc.gameObject.SetActive(false); }
        }

        void Set(Vector3 p)
        {
            var d = p - from.position; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = from.forward * min;
            d = d.normalized * Mathf.Clamp(d.magnitude, min, max);
            var q = from.position + d;
            q.y = Interactions.GroundAt(q, float.NaN);
            grounded = !float.IsNaN(q.y);
            if (!grounded) q.y = from.position.y;
            Point = q;
        }
        bool grounded;

        /// <summary>Um quadro de mira. hand = de onde sai o arremesso (null = sem arco).</summary>
        public void Tick(Func<Vector3> hand, Toy toy = null)
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            var move = Vector2.ClampMagnitude(Controls.Direction, 1f);
            if (move != Vector2.zero) Set(Point + Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * new Vector3(move.x, 0f, move.y) * 4.5f * Time.deltaTime);
            else if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f)
            {
                var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                if (new Plane(Vector3.up, from.position).Raycast(ray, out float t)) Set(ray.GetPoint(t));
            }
            else Set(Point);

            Valid = grounded && Mathf.Abs(Point.y - from.position.y) < 0.4f;
            if (hand != null)
            {
                Valid = Valid && CatBody.Free(Point);
                var p = hand();
                var goal = Point + Vector3.up * toy.radius;
                var v = Launch(p, goal, toy.throwSpeed);
                float time = Time_(p, goal, toy.throwSpeed);
                const int N = 18;
                arc.positionCount = N + 1;
                var a = p;
                arc.SetPosition(0, p);
                for (int i = 1; i <= N; i++)
                {
                    float t = time * i / N;
                    var b = p + v * t + Vector3.down * (Gravity * 0.5f * t * t);
                    if (Valid && i < N && Blocked(a, b, toy.radius)) Valid = false;
                    arc.SetPosition(i, b);
                    a = b;
                }
                arc.startColor = new Color(1f, 1f, 1f, 0.15f);
                arc.endColor = Valid ? Good : Bad;
            }
            else arc.positionCount = 0;
            ring.startColor = ring.endColor = Valid ? Good : Bad;
            float r = 0.17f + 0.015f * Mathf.Sin(Time.time * 5f);
            for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2f; ring.SetPosition(i, Point + new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r)); }
        }

        bool Blocked(Vector3 a, Vector3 b, float radius)
        {
            var d = b - a;
            int n = Physics.SphereCastNonAlloc(a, radius, d.normalized, hits, d.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!hits[i].collider.transform.IsChildOf(from) && !(hits[i].collider.GetComponentInParent<CatBody>() is { } cat && cat.Wall == hits[i].collider) && !(hits[i].normal.y > 0.7f && hits[i].point.y < Point.y + 0.1f)) return true;
            return false;
        }

        static float Time_(Vector3 a, Vector3 b, float speed) { var d = b - a; d.y = 0f; return Mathf.Clamp(d.magnitude / speed, 0.5f, 1.15f); }
        /// <summary>Velocidade inicial que leva de a ate b com gravidade.</summary>
        public static Vector3 Launch(Vector3 a, Vector3 b, float speed) { float t = Time_(a, b, speed); return (b - a) / t + Vector3.up * (Gravity * 0.5f * t); }

        public void Prompt(string icon, string text, bool key) { prompt ??= new Ui.Prompt(); prompt.Set(Point + Vector3.up * 0.35f, icon, text, key); }
        /// <summary>Mesmo aviso, em cima da Izzy: embaixo taparia o gato brincando.</summary>
        public void PromptAbove(string icon, string text) { prompt ??= new Ui.Prompt(); prompt.Set(from.position + Vector3.up * 2.05f, icon, text, true); }
    }
}
