using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Golfinho que nada o tempo todo: um puxa o grupo e escolhe o rumo, os outros vao atras a distancias que mudam.
    // Sobe pra respirar com o dorso de fora, as vezes salta. Desvia de barco, pier e praia; nunca some nem aparece do nada: a agua esconde.
    public class Dolphin : MonoBehaviour
    {
        public Dolphin lead;                                  // vazio = puxa o grupo
        public Vector3 center; public Vector2 area = new(24f, 12f);   // metade da largura (across) e da profundidade
        public Vector3 across = Vector3.right;
        public Vector2 breath = new(7f, 15f), leap = new(28f, 70f);
        public ParticleSystem splash;

        public enum Act { Nada, Respira, Prepara, Salta }
        public Act Now { get; private set; }
        public int Leaps { get; private set; }
        public int Breaths { get; private set; }
        public Transform Flukes => tailFin.Bone;

        const float Deep = -1.25f, Gravity = 6.5f, HalfLength = 1.2f;
        static readonly List<Dolphin> all = new();
        static readonly List<(Transform t, float r)> hulls = new();
        static Ferry ferry;

        Limb head, mid, back, stock, tailFin, finL, finR;
        System.Random rnd;
        Vector3 goal, slot, slotTo;
        float yaw, yawVel, speed = 2.4f, vy, stroke, effort = 1f, arch, bend, nextBreath, nextLeap, launch, slotAt, cruise;
        bool noseWet = true, tailWet = true, rising;

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        float R(Vector2 v) => R(v.x, v.y);
        Vector3 Forward => new(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        void Awake()
        {
            var b = transform;
            head = new Limb(b, "Cabeca"); mid = new Limb(b, "Meio"); back = new Limb(b, "Tras"); stock = new Limb(b, "Pedunculo"); tailFin = new Limb(b, "Rabo"); finL = new Limb(b, "Peito.L"); finR = new Limb(b, "Peito.R");
        }
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            rnd = new System.Random(System.Environment.TickCount ^ GetInstanceID());   // cada partida e cada bicho no seu tempo
            if (all[0] == this)
            {
                hulls.Clear(); ferry = FindAnyObjectByType<Ferry>();
                if (ferry != null) hulls.Add((ferry.boat, 2.6f));
                foreach (var v in FindObjectsByType<Vessel>(FindObjectsSortMode.None)) hulls.Add((v.transform, v.length * 0.5f));
            }
            goal = Pick(); yaw = R(0f, 360f); cruise = Deep + R(-0.35f, 0.25f); stroke = R(0f, 6f);
            nextBreath = Time.time + R(2f, breath.y); nextLeap = Time.time + R(leap) * 0.5f;
            NewSlot(); slot = slotTo;
            transform.position = (lead != null ? lead.center : center) + (lead != null ? slot : Vector3.zero) + Vector3.up * (Sea.Level + cruise);
        }

        void NewSlot() { slotTo = new Vector3(R(1.8f, 4.5f) * (rnd.NextDouble() < 0.5 ? -1f : 1f), 0f, -R(0.5f, 5.5f)); slotAt = Time.time + R(9f, 22f); }

        Vector3 Pick()
        {
            var side = Vector3.Cross(Vector3.up, across);
            for (int i = 0; ; i++)
            {
                var p = center + across * R(-area.x, area.x) + side * R(-area.y, area.y);
                if (i > 12 || Sea.Shore(p) > 16f && (p - transform.position).sqrMagnitude > 100f) return p;
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time;
            if (dt <= 0f) return;
            var at = transform.position; float water = Sea.Height(at), depth = at.y - water;
            var f = Forward;

            // ---- rumo ----
            float want = 2.4f; Vector3 to;
            if (lead == null)
            {
                to = goal - at; to.y = 0f;
                if (to.sqrMagnitude < 16f) goal = Pick();
                // o barco passando chama o grupo: nada ao lado dele um tempo, a uma distancia segura
                if (ferry != null && Ferry.Sailing)
                {
                    var boat = ferry.boat; var side = Vector3.Cross(Vector3.up, boat.forward) * (Vector3.Dot(at - boat.position, boat.right) < 0f ? -8f : 8f);
                    var by = boat.position + boat.forward * 6f + side - at; by.y = 0f;
                    if (by.sqrMagnitude < 900f && Sea.Shore(at) > 14f && Sea.Shore(boat.position) > 12f) { to = by; want = Mathf.Clamp(3.2f + by.magnitude * 0.25f, 3.2f, 6.2f); }
                }
            }
            else
            {
                if (t > slotAt) NewSlot();
                slot = Vector3.MoveTowards(slot, slotTo, dt * 0.6f);
                var lf = lead.Forward; var place = lead.transform.position + Vector3.Cross(Vector3.up, lf) * slot.x + lf * slot.z;
                to = place + lf * 3f - at; to.y = 0f;
                want = Mathf.Clamp(lead.speed + Vector3.Dot(place - at, lf) * 0.45f, 1.5f, lead.speed + 2.2f);
            }
            var steer = to.normalized;
            foreach (var (h, r) in hulls)
            {
                var d = at - h.position; d.y = 0f; float gap = d.magnitude - r - HalfLength;
                if (gap < 11f) steer += d.normalized * (1f - Mathf.Clamp01(gap / 11f)) * 4.5f;
            }
            foreach (var o in all) if (o != this) { var d = at - o.transform.position; d.y = 0f; float m = d.magnitude; if (m < 2.2f && m > 0.01f) steer += d / m * (1f - m / 2.2f) * 1.4f; }
            float shore = Sea.Shore(at);
            if (shore < 15f) { var outward = at - Sea.Center; outward.y = 0f; steer += outward.normalized * (15f - shore) * 0.5f; }

            bool air = Now == Act.Salta;
            if (!air)
            {
                steer.y = 0f;
                float aim = steer.sqrMagnitude > 0.001f ? Mathf.Atan2(steer.x, steer.z) * Mathf.Rad2Deg : yaw;
                yaw = Mathf.SmoothDampAngle(yaw, aim, ref yawVel, 0.9f, Now == Act.Prepara ? 25f : 60f, dt);
                speed = Mathf.MoveTowards(speed, Now == Act.Prepara ? 5.2f : want, dt * 2.2f);
            }

            // ---- fundo, respiro e salto ----
            switch (Now)
            {
                case Act.Nada:
                    Sink(cruise + Mathf.Sin(t * 0.35f + stroke * 0.05f) * 0.18f, depth, 1.6f, dt);
                    if (t > nextLeap && Clear(at, f)) { Now = Act.Prepara; rising = false; launch = R(1f, 1.75f); }
                    else if (t > nextBreath) { Now = Act.Respira; cruise = Deep + R(-0.35f, 0.25f); }
                    break;
                case Act.Respira:   // o dorso e a dorsal saem, o respiradouro primeiro; depois rola pra baixo
                    Sink(0.06f, depth, 2.3f, dt);
                    if (depth > -0.09f) { Now = Act.Nada; Breaths++; nextBreath = t + R(breath); Sea.Drops(splash, at + f * 0.85f, 5, 0.022f); }
                    break;
                case Act.Prepara:   // afunda e vem subindo de cauda, ganhando velocidade
                    float need = Mathf.Sqrt(2f * Gravity * launch);
                    if (!rising && !Clear(at, f)) { Now = Act.Nada; nextLeap = t + R(3f, 8f); break; }   // apareceu um barco: desiste
                    rising |= depth < -1.8f;
                    if (rising) { effort = 2.2f; vy = Mathf.MoveTowards(vy, need, need * need / 2.6f * dt); } else Sink(-2.3f, depth, 2f, dt);
                    if (depth > -0.15f && vy > 0f) { Now = Act.Salta; Leaps++; }
                    break;
                case Act.Salta:
                    vy -= Gravity * dt;
                    if (depth < -0.55f && vy < 0f) { Now = Act.Nada; nextLeap = t + (rnd.NextDouble() < 0.35 ? R(3.5f, 6f) : R(leap)); nextBreath = t + R(breath); }   // as vezes emenda outro
                    break;
            }
            at += f * speed * dt; at.y += vy * dt;
            transform.position = at;

            // ---- corpo ----
            float pitch = -Mathf.Atan2(vy, Mathf.Max(speed, 1.2f)) * Mathf.Rad2Deg;
            bend = Mathf.Lerp(bend, Mathf.Clamp(yawVel, -50f, 50f), 1f - Mathf.Exp(-4f * dt));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(pitch, yaw, -bend * 0.35f), 1f - Mathf.Exp(-9f * dt));
            if (Now != Act.Prepara) effort = Mathf.MoveTowards(effort, air ? 0.35f : 0.7f + speed * 0.13f, dt * 2f);
            stroke += dt * (2.6f + speed * 1.15f) * (air ? 0.6f : 1f);
            arch = Mathf.Lerp(arch, air ? Mathf.Clamp(-vy * 2.4f + 4f, -9f, 14f) : Mathf.Clamp(-vy * 5f, -10f, 10f), 1f - Mathf.Exp(-5f * dt));
            float B(float lag, float deg) => Mathf.Sin(stroke - lag) * deg * effort - arch;
            head.Turn(-Mathf.Sin(stroke + 0.5f) * 3f * effort + arch * 0.8f, bend * 0.25f);
            mid.Turn(B(0.3f, 4.5f) * 0.7f, -bend * 0.12f); back.Turn(B(0.9f, 8f), -bend * 0.2f); stock.Turn(B(1.6f, 12f), -bend * 0.2f); tailFin.Turn(B(2.5f, 17f));
            float fin = 6f + Mathf.Sin(stroke * 0.5f) * 4f + (air ? 14f : 0f);
            finL.Turn(0f, 0f, fin + bend * 0.25f); finR.Turn(0f, 0f, -fin + bend * 0.25f);

            // ---- agua: o nariz e a cauda furam a superficie em momentos diferentes ----
            Pierce(at + transform.forward * 0.95f, ref noseWet, 1f); Pierce(at - transform.forward * 0.95f, ref tailWet, 0.7f);
        }

        // Leva ate a profundidade pedida sem tranco (mola criticamente amortecida).
        void Sink(float goalY, float depth, float w, float dt) => vy += (w * w * (goalY - depth) - 2f * w * vy) * dt;

        // So salta com agua livre a frente.
        static bool Clear(Vector3 at, Vector3 f)
        {
            var land = at + f * 18f;
            if (Sea.Shore(land) < 14f || Sea.Shore(at) < 14f) return false;
            foreach (var (h, r) in hulls) { var way = h.position - at; way.y = 0f; if ((way - f * Mathf.Clamp(Vector3.Dot(way, f), 0f, 18f)).magnitude < r + 7f) return false; }
            return true;
        }

        void Pierce(Vector3 p, ref bool wet, float size)
        {
            float water = Sea.Height(p); bool now = p.y < water;
            if (now == wet) return;
            wet = now; p.y = water;
            bool big = Now == Act.Salta;
            for (int i = 0; i < (big ? 3 : 1); i++) Sea.Drops(splash, p, Mathf.RoundToInt((big ? 13f : 5f) * size), 0.016f + 0.011f * i);   // gotas de tres tamanhos
            Sea.Ring(p, big ? 2.6f * size : 1.2f * size);
        }
    }
}
