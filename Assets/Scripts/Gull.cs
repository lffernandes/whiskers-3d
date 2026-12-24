using UnityEngine;

namespace Whiskers
{
    // Gaivota: plana em voltas largas batendo asa de vez em quando; as que tem pousos ficam em cima dos mouroes do pier,
    // voam se a Izzy chega depressa ou perto demais e voltam num mourao vazio. Cada pouso aponta (forward) pro lado livre:
    // e por ali que ela chega e sai, com as asas altas, sem cruzar corda nem mastro.
    public class Gull : MonoBehaviour
    {
        public Vector3 center; public float radius = 14f, height = 7f, speed = 5f;
        public Transform[] perches;        // vazio = so voa
        public Transform[] arm, hand;      // [esquerda, direita]
        public Transform feet;
        public Transform Perch { get; private set; }
        public bool Sitting => land >= 1f;
        static readonly System.Collections.Generic.HashSet<Transform> taken = new();
        const float Feet = 0.275f;         // do meio do corpo ate a sola
        bool final; float low;             // ja na reta do pouso; 1 = rente ao mourao
        float phase, angle, flap, flapUntil, nextFlap, awayUntil, land, amount;
        Vector3 vel; Izzy izzy; Quaternion[] armRest, handRest;

        void Start()
        {
            phase = transform.position.x * 1.7f + transform.position.z; angle = phase;
            izzy = FindAnyObjectByType<Izzy>();
            armRest = System.Array.ConvertAll(arm, a => a.localRotation); handRest = System.Array.ConvertAll(hand, a => a.localRotation);
            if (Take()) { land = 1f; transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, phase * 50f, 0f)); }
            else transform.position = Orbit();
        }

        void OnDisable() => Leave();
        void Leave() { if (Perch != null) taken.Remove(Perch); Perch = null; final = false; }
        Vector3 Spot => Perch.position + Vector3.up * Feet;
        bool Take()
        {
            if (perches == null || perches.Length == 0) return false;
            int k = Random.Range(0, perches.Length);
            for (int i = 0; i < perches.Length; i++)
            {
                var p = perches[(i + k) % perches.Length];
                if (taken.Contains(p) || izzy != null && Vector3.Distance(izzy.transform.position, p.position) < 6.5f) continue;
                taken.Add(p); Perch = p; return true;
            }
            return false;
        }

        Vector3 Orbit() => center + new Vector3(Mathf.Cos(angle) * radius, height + Mathf.Sin(angle * 1.7f + phase) * 1.4f, Mathf.Sin(angle) * radius * 0.7f);

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            if (dt <= 0f) return;
            if (Perch != null && izzy != null)
            {
                float near = Vector3.Distance(izzy.transform.position, Perch.position);
                if (near < (izzy.IsCrouching ? 1.3f : izzy.IsRunning ? 6f : 3.2f))
                {
                    if (Sitting) vel = Vector3.up * 2.6f + Perch.forward * 2.4f;   // sobe e sai pro lado do mar
                    awayUntil = t + 9f + Mathf.Repeat(phase, 4f); Leave();
                }
            }
            bool sit = t > awayUntil && (Perch != null || Take());
            if (sit && land >= 1f)
            {
                transform.position = Spot; low = 1f;
                // pousada: vira a cabeca (o corpo) aos trancos, ajeita as asas
                float look = Mathf.Floor(t * 0.4f + phase);
                var face = Quaternion.Euler(0f, phase * 50f + Mathf.Sin(look * 12.9f) * 70f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-9f * dt));
                Wings(0f, 1f, dt);
                return;
            }
            land = 0f;
            angle += speed / radius * dt;
            // primeiro o ponto de entrada, la fora; depois a descida reta ate o mourao
            var gate = sit ? Spot + Perch.forward * 5.5f + Vector3.up * 2.6f : Vector3.zero;
            if (sit && !final && (transform.position - gate).sqrMagnitude < 1f) final = true;
            var to = (!sit ? Orbit() : final ? Spot : gate) - transform.position;
            low = Mathf.MoveTowards(low, sit && final ? Mathf.InverseLerp(4f, 1.8f, to.magnitude) : 0f, dt * 1.2f);
            float pace = sit && final ? Mathf.Clamp(to.magnitude * 1.1f, 0.5f, 3.2f) : speed * 1.15f;
            vel = Vector3.Lerp(vel, to.normalized * pace, 1f - Mathf.Exp((sit ? -4f : -2f) * dt));
            transform.position += vel * dt;
            if (sit && final && to.magnitude < 0.06f) { land = 1f; vel = Vector3.zero; }
            var flat = new Vector3(vel.x, 0f, vel.z);
            if (flat.sqrMagnitude > 0.05f)
            {
                var look = Quaternion.LookRotation(Vector3.Lerp(vel.normalized, flat.normalized, low));   // no fim da descida fica de barriga reta
                float bank = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0f, 0f, -Mathf.Clamp(bank * 2f, -35f, 35f) * (1f - low)), 1f - Mathf.Exp(-4f * dt));
            }
            if (t > nextFlap) { flapUntil = t + Random.Range(0.8f, 1.8f); nextFlap = flapUntil + Random.Range(2.5f, 6f); }
            bool beat = sit || t < flapUntil || vel.y > 0.8f;   // sobe batendo, desce planando
            amount = Mathf.MoveTowards(amount, beat ? 1f : 0f, dt * 2.5f);
            flap += dt * 15f;
            Wings(amount, 0f, dt);
        }

        float folded;
        void Wings(float beat, float fold, float dt)
        {
            folded = Mathf.MoveTowards(folded, fold, dt * 3f);
            if (feet != null) feet.localScale = Vector3.one * Mathf.Clamp01(Mathf.Max(folded * 2f, low * 1.5f) + 0.001f);   // voando, recolhe nas penas
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;   // Unity: a asa esquerda do modelo fica em -x
                float up = Mathf.Lerp(10f, Mathf.Sin(flap) * Mathf.Lerp(34f, 16f, low) + Mathf.Lerp(6f, 34f, low), beat), tip = Mathf.Lerp(-12f, Mathf.Sin(flap - 0.9f) * Mathf.Lerp(30f, 12f, low) - Mathf.Lerp(6f, 0f, low), beat);
                arm[i].localRotation = armRest[i] * Quaternion.Slerp(Quaternion.Euler(0f, 0f, s * up), Quaternion.Euler(0f, s * 82f, s * -3f), folded);
                hand[i].localRotation = handRest[i] * Quaternion.Slerp(Quaternion.Euler(0f, 0f, s * tip), Quaternion.Euler(0f, s * 5f, 0f), folded);
            }
        }
    }
}
