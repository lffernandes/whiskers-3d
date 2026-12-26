using UnityEngine;

namespace Whiskers
{
    // Gaivota: plana em voltas largas batendo asa de vez em quando; as que tem pousos ficam em cima dos mouroes do pier,
    // voam se a Izzy chega depressa ou perto demais e voltam num mourao vazio. Cada pouso aponta (forward) pro lado livre:
    // e por ali que ela chega e sai, com as asas altas, sem cruzar corda nem mastro.
    // De vez em quando uma ve um peixe na flor da agua: olha, desce em curva, passa rente, pega com o bico (ou erra) e sobe. Nunca mergulha.
    public class Gull : MonoBehaviour
    {
        public Vector3 center; public float radius = 14f, height = 7f, speed = 5f;
        public Transform[] perches;        // vazio = so voa
        public Transform fish;             // o peixe dela; guardado desligado
        public ParticleSystem splash;
        public Vector2 hungry = new(40f, 95f);   // segundos entre uma caca e outra
        public Transform Perch { get; private set; }
        public bool Sitting => land >= 1f;

        public enum Act { Patrulha, Olha, Desce, Rasante, Sobe }
        public Act Now { get; private set; }
        public int Caught { get; private set; }
        public int Missed { get; private set; }
        public int GaveUp { get; private set; }
        public bool Carrying { get; private set; }
        public float CatchGap { get; private set; } = -1f;   // distancia entre bico e peixe no quadro da pegada
        public Transform Beak => mouth;

        static readonly System.Collections.Generic.HashSet<Transform> taken = new();
        static Gull hunter;                // uma de cada vez
        const float Feet = 0.275f;         // do meio do corpo ate a sola
        bool final; float low;             // ja na reta do pouso; 1 = rente ao mourao
        float phase, angle, flap, flapUntil, nextFlap, awayUntil, land, amount, nextHunt;
        Vector3 vel; Izzy izzy; Ferry ferry;

        Limb neck, head, beak, tail; readonly Limb[] arm = new Limb[2], hand = new Limb[2], tip = new Limb[2], leg = new Limb[2];
        Transform mouth;
        float folded, reach, open, tuck = 1f, lookYaw, lookPitch, lookYawTo, lookPitchTo, bank;

        void Awake()
        {
            var b = transform; string[] side = { "L", "R" };
            neck = new Limb(b, "Pescoco"); head = new Limb(b, "Cabeca"); beak = new Limb(b, "Bico"); tail = new Limb(b, "Rabo");
            for (int i = 0; i < 2; i++) { arm[i] = new Limb(b, "Asa." + side[i]); hand[i] = new Limb(b, "Mao." + side[i]); tip[i] = new Limb(b, "Ponta." + side[i]); leg[i] = new Limb(b, "Perna." + side[i]); }
            mouth = System.Array.Find(b.GetComponentsInChildren<Transform>(), t => t.name == "Boca");
        }

        void Start()
        {
            phase = transform.position.x * 1.7f + transform.position.z + Random.Range(0f, 20f); angle = phase;
            izzy = FindAnyObjectByType<Izzy>(); ferry = FindAnyObjectByType<Ferry>();
            nextHunt = Time.time + Random.Range(0.35f, 1f) * hungry.y;
            if (fish != null) { fish.SetParent(transform.parent, true); fish.gameObject.SetActive(false); }
            if (Take()) { land = 1f; tuck = 0f; transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, phase * 50f, 0f)); }
            else transform.position = Orbit();
        }

        void OnDisable() { Leave(); if (hunter == this) hunter = null; }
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
            if (Now == Act.Patrulha && !Carrying && fish != null && fish.gameObject.activeSelf)   // peixe que escapou: some no fundo, nunca na superficie
            {
                fish.position += (fish.forward * 0.8f + Vector3.down * 0.9f) * dt;
                if (fish.position.y < Sea.Height(fish.position) - 0.9f) fish.gameObject.SetActive(false);
            }
            lookYawTo = lookPitchTo = 0f; float opened = Carrying ? 0.35f : 0f;
            if (Now >= Act.Desce) { Hunt(dt, ref opened); Body(dt, opened); return; }

            if (Perch != null && izzy != null)
            {
                float near = Vector3.Distance(izzy.transform.position, Perch.position);
                bool scared = near < (izzy.IsCrouching ? 1.3f : izzy.IsRunning ? 6f : 3.2f);
                if (scared || Sitting && t > nextHunt)   // pousada com fome: sai pra dar uma volta antes de cacar
                {
                    if (Sitting) vel = Vector3.up * 2.6f + Perch.forward * 2.4f;   // sobe e sai pro lado do mar
                    awayUntil = t + (scared ? 9f : 24f) + Mathf.Repeat(phase, 4f); if (!scared) nextHunt = t + 7f; Leave();
                }
            }
            bool sit = !Carrying && Now == Act.Patrulha && t > awayUntil && (Perch != null || Take());
            if (sit && land >= 1f)
            {
                transform.position = Spot; low = 1f;
                // pousada: vira o corpo de vez em quando; a cabeca olha em volta aos trancos
                float look = Mathf.Floor(t * 0.13f + phase), peek = Mathf.Floor(t * 0.7f + phase);
                var face = Quaternion.Euler(0f, phase * 50f + Mathf.Sin(look * 12.9f) * 70f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-5f * dt));
                lookYawTo = Mathf.Sin(peek * 7.3f) * 55f; lookPitchTo = Mathf.Sin(peek * 3.1f) * 9f - 6f;
                Wings(0f, 1f, 0f, dt); Body(dt, 0f);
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
            Face(vel, low, dt);
            if (t > nextFlap) { flapUntil = t + Random.Range(0.8f, 1.8f); nextFlap = flapUntil + Random.Range(2.5f, 6f); }
            bool beat = Now != Act.Olha && (sit || t < flapUntil || vel.y > 0.8f);   // sobe batendo, desce planando
            Wings(beat ? 1f : 0f, 0f, low, dt);

            if (Now == Act.Olha) Look(t);
            else if (Carrying) Swallow(t, ref opened);
            else if (!sit && t > nextHunt && hunter == null) Notice(t);
            Body(dt, opened);
        }

        // Proa no rumo, asa baixa pro lado de dentro da curva; no fim do pouso fica de barriga reta.
        void Face(Vector3 v, float level, float dt)
        {
            var flat = new Vector3(v.x, 0f, v.z);
            if (flat.sqrMagnitude < 0.05f) return;
            bank = Mathf.Lerp(bank, Mathf.Clamp(Vector3.SignedAngle(transform.forward, flat, Vector3.up) * 2.4f, -48f, 48f) * (1f - level), 1f - Mathf.Exp(-5f * dt));
            var look = Quaternion.LookRotation(Vector3.Lerp(v.normalized, flat.normalized, Mathf.Max(level, 0.35f)));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0f, 0f, -bank), 1f - Mathf.Exp(-6f * dt)), 230f * dt);   // nunca gira de uma vez
        }

        // ---------- caca ----------
        Vector3 spot, run, p0, v0, p1, v1, darts; float u, dur, sp, lead, stretch, until, wobble; bool misses, touched;
        const float Clearance = 0.5f;

        void Notice(float t)
        {
            var dir = new Vector3(vel.x, 0f, vel.z).normalized;
            for (int i = 0; i < 6; i++)
            {
                var way = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * dir;
                spot = transform.position + way * (transform.position.y - Sea.Level) * Random.Range(1.5f, 2.3f);
                run = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * way;
                if (!Open(spot) || !Open(spot + run * 7f) || !Open(spot - run * 5f)) continue;
                hunter = this; Now = Act.Olha; until = t + Random.Range(1.1f, 1.9f); wobble = Random.Range(0f, 6f);
                misses = Random.value < 0.35f; touched = false; darts = Quaternion.Euler(0f, Random.Range(60f, 120f) * (Random.value < 0.5f ? -1f : 1f), 0f) * run;
                if (fish != null) { fish.SetParent(transform.parent, true); fish.localScale = Vector3.one; fish.gameObject.SetActive(true); fish.SetPositionAndRotation(spot + Vector3.down * 1.2f, Quaternion.LookRotation(darts)); }
                Sea.Ring(spot, 0.6f);
                return;
            }
            nextHunt = t + 6f;   // sem agua livre a frente: tenta de novo daqui a pouco
        }

        // Agua aberta: longe da praia, do pier e dos barcos.
        bool Open(Vector3 p)
        {
            if (Sea.Shore(p) < 9f) return false;
            if (ferry != null && Flat(ferry.boat.position - p) < 8f) return false;
            if (perches != null) foreach (var q in perches) if (Flat(q.position - p) < 5f) return false;
            return true;
        }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        // O peixe sobe ate a flor da agua e fica passeando ali.
        void Swim(float dt)
        {
            if (fish == null || Carrying) return;
            var at = fish.position; float k = misses && Now == Act.Rasante && u > 0.55f ? 1f : 0f;   // percebeu: foge pro fundo
            var want = spot; want.y = Sea.Height(spot) - (k > 0f ? 1f : 0.012f);
            if (k > 0f) { want += darts * 1.6f; at = Vector3.MoveTowards(at, want, dt * 3.4f); } else { at.x = spot.x; at.z = spot.z; at.y = Mathf.MoveTowards(at.y, want.y, dt * 1.1f); if (at.y > want.y) at.y = want.y; }
            fish.SetPositionAndRotation(at, Quaternion.LookRotation(darts + Vector3.down * k * 0.7f) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 9f + wobble) * 13f, 0f));
        }

        void Look(float t)
        {
            Swim(Time.deltaTime);
            var d = transform.InverseTransformDirection(spot - transform.position);
            lookYawTo = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -75f, 75f); lookPitchTo = Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Abs(d.z)) * Mathf.Rad2Deg, 5f, 45f);
            if (t < until) return;
            if (!Open(spot)) { GiveUp(t); return; }
            // desce numa curva ate a entrada do rasante; dali em diante e reto por cima do peixe
            sp = Random.Range(5.6f, 7.6f); lead = Random.Range(2.6f, 3.8f);
            p0 = transform.position; v0 = vel; p1 = spot - run * lead; p1.y = Sea.Level + Clearance; v1 = run * sp;
            dur = Vector3.Distance(p0, p1) * 1.4f / ((v0.magnitude + sp) / 2f); u = 0f; Now = Act.Desce;
        }

        Vector3 Curve(float k) { float a = k * k, b = a * k; return (2f * b - 3f * a + 1f) * p0 + (b - 2f * a + k) * dur * v0 + (3f * a - 2f * b) * p1 + (b - a) * dur * v1; }

        void Hunt(float dt, ref float opened)
        {
            var was = transform.position; Vector3 at; float level = 0f, beat = 0f, arms = 0f;
            Swim(dt);
            if (Now == Act.Desce)
            {
                u += dt / dur; at = Curve(Mathf.Min(u, 1f));
                float water = Sea.Height(at) + Clearance; at.y = Mathf.Lerp(at.y, Mathf.Max(at.y, water), Mathf.InverseLerp(0.6f, 1f, u));
                level = Mathf.InverseLerp(0.75f, 1f, u); lookPitchTo = 22f; arms = 0.5f * (1f - level);
                if (u < 0.7f && !Open(spot)) { GiveUp(Time.time); return; }   // um barco entrou no caminho
                if (u >= 1f) { Now = Act.Rasante; u = 0f; stretch = 0f; }
            }
            else if (Now == Act.Rasante)
            {
                // u = metros andados / metros ate o peixe. O pescoco estica no ultimo metro e meio.
                bool before = u < 1f; u += sp * dt / lead; if (before && u > 1f) u = 1f;   // para um quadro exatamente em cima do peixe, em qualquer taxa de quadros
                float left = (1f - u) * lead;
                stretch = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(left) / 1.5f);
                level = 1f; opened = misses ? 0.5f * stretch : left > 0f ? stretch : 0.35f; arms = 0.35f;
                var by = Quaternion.LookRotation(run) * Tip;   // onde fica a ponta do bico com o pescoco esticado
                at = spot - run * (left + Vector3.Dot(by, run));
                at.y = Sea.Height(at) + Mathf.Lerp(Clearance, -by.y, stretch);
                var line = Vector3.Lerp(p1 + run * (u * lead), at, Mathf.SmoothStep(0f, 1f, u * 1.6f)); at.x = line.x; at.z = line.z;
                reach = stretch;
                if (u >= 1f && !touched)
                {
                    touched = true;
                    if (misses) { Missed++; Sea.Ring(spot, 0.7f); }
                    else
                    {
                        Caught++; Carrying = true; until = Time.time + Random.Range(6f, 11f);
                        Sea.Ring(spot, 1.1f); Sea.Drops(splash, spot, 9, 0.028f);
                    }
                }
                if (left < -1.5f)
                {
                    Now = Act.Sobe; u = 0f; p0 = at; v0 = run * sp;
                    var side = Vector3.Cross(Vector3.up, run) * Random.Range(-7f, 7f);
                    p1 = at + run * Random.Range(10f, 15f) + side; p1.y = Mathf.Max(center.y, 0f) + height * Random.Range(0.75f, 1f); v1 = (run * 8f + side).normalized * speed; dur = Vector3.Distance(p0, p1) / ((sp + speed) / 2f) * 1.15f;
                }
            }
            else
            {
                u += dt / dur; at = Curve(Mathf.Min(u, 1f)); beat = 1f; level = 1f - Mathf.InverseLerp(0f, 0.25f, u);
                if (u >= 1f)
                {
                    Now = Act.Patrulha; if (hunter == this) hunter = null;
                    angle = Mathf.Atan2((at.z - center.z) / 0.7f, at.x - center.x); awayUntil = Mathf.Max(awayUntil, Time.time + 14f);
                    nextHunt = Time.time + Random.Range(hungry.x, hungry.y);
                }
            }
            transform.position = at; vel = (at - was) / dt;
            if (Now == Act.Rasante) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(run), 1f - Mathf.Exp(-(4f + 22f * stretch) * dt));
            else Face(vel, level, dt);
            Wings(beat, 0f, level * 0.6f, dt, arms);
        }

        /// <summary>Ponta do bico com o pescoco esticado, no referencial do corpo.</summary>
        public static readonly Vector3 Tip = MouthAt(1f);
        public const float NeckDown = 44f, HeadDown = 22f;
        static Vector3 MouthAt(float k)
        {
            // mesmas medidas de Art/mar_build.py: Pescoco (0,06 alto, 0,26 a frente), Cabeca (0,1; 0,38), Boca (0,084; 0,615)
            var toHead = new Vector3(0f, 0.04f, 0.12f); var toMouth = new Vector3(0f, -0.016f, 0.235f);
            return new Vector3(0f, 0.06f, 0.26f) + Quaternion.Euler(NeckDown * k, 0f, 0f) * (toHead + Quaternion.Euler(HeadDown * k, 0f, 0f) * toMouth);
        }

        void GiveUp(float t)
        {
            GaveUp++; Now = Act.Patrulha; if (hunter == this) hunter = null;
            angle = Mathf.Atan2((transform.position.z - center.z) / 0.7f, transform.position.x - center.x); nextHunt = t + Random.Range(hungry.x, hungry.y) * 0.5f;
        }

        // Leva o peixe um tempo, joga a cabeca pra tras e engole.
        void Swallow(float t, ref float opened)
        {
            float k = t - until;
            if (k < 0f) return;
            lookPitchTo = -42f; opened = 0.9f;
            if (fish != null) fish.localScale = Vector3.one * Mathf.Clamp01(1f - (k - 0.45f) / 0.35f);
            if (k > 0.85f) { Carrying = false; if (fish != null) { fish.SetParent(transform.parent, true); fish.gameObject.SetActive(false); } }
        }

        void Body(float dt, float opened)
        {
            if (Now != Act.Rasante) reach = Mathf.MoveTowards(reach, 0f, dt * 2.5f);
            float quick = 1f - Mathf.Exp(-(Sitting ? 14f : 5f) * dt);
            lookYaw = Mathf.Lerp(lookYaw, lookYawTo, quick); lookPitch = Mathf.Lerp(lookPitch, lookPitchTo, quick) * (Now == Act.Rasante ? 1f - reach : 1f);
            open = Mathf.MoveTowards(open, opened, dt * 6f);
            // a cabeca fica nivelada quando o corpo deita na curva
            neck.Turn(NeckDown * reach + lookPitch * 0.4f, lookYaw * 0.45f, bank * 0.3f * (1f - reach)); head.Turn(HeadDown * reach + lookPitch * 0.6f, lookYaw * 0.55f, bank * 0.4f * (1f - reach)); beak.Turn(open * 24f);
            tail.Turn(Sitting ? 4f : -8f * low + 6f * reach, 0f, -bank * 0.35f);
            tuck = Mathf.MoveTowards(tuck, Sitting || final && low > 0.1f ? 0f : 1f, dt * 1.8f);   // voando, as pernas vao pra tras, coladas no rabo
            for (int i = 0; i < 2; i++) leg[i].Turn(Mathf.SmoothStep(Sitting ? 0f : -18f, 97f, tuck));
            if (!Carrying || fish == null) return;
            if (CatchGap < 0f || fish.parent != mouth)
            {
                CatchGap = Vector3.Distance(fish.position, mouth.position);
                fish.SetParent(mouth, true); hold = fish.localPosition; holdTurn = Quaternion.Inverse(transform.rotation) * fish.rotation; held = 0f;
            }
            held = Mathf.MoveTowards(held, 1f, dt / 0.12f);   // atravessado no bico
            fish.localPosition = Vector3.Lerp(hold, Vector3.zero, held);
            fish.rotation = Quaternion.Slerp(transform.rotation * holdTurn, mouth.parent.rotation * Quaternion.Inverse(HeadRest) * Quaternion.Euler(0f, 90f, 0f), held) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 17f) * 9f * Mathf.Clamp01(until - Time.time - 3f), 0f);
        }
        Vector3 hold; Quaternion holdTurn; float held;
        Quaternion? headRest; Quaternion HeadRest => headRest ??= Quaternion.Inverse(transform.rotation) * mouth.parent.rotation;

        void Wings(float beat, float fold, float brake, float dt, float sweep = 0f)
        {
            amount = Mathf.MoveTowards(amount, beat, dt * 2.5f);
            folded = Mathf.MoveTowards(folded, fold, dt * 3f);
            flap += dt * Mathf.Lerp(12.5f, 15f, brake);
            float down = Mathf.Sin(flap), lag = Mathf.Sin(flap - 0.8f), late = Mathf.Sin(flap - 1.5f), lift = Mathf.Max(0f, Mathf.Cos(flap));   // lift = asa subindo: a mao fecha um pouco
            float glide = Mathf.Sin(Time.time * 1.3f + phase) * 2f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;   // Unity: a asa esquerda do modelo fica em -x
                float a = Mathf.Lerp(11f + glide, down * Mathf.Lerp(33f, 17f, brake) + Mathf.Lerp(8f, 32f, brake), amount), h = Mathf.Lerp(-13f - glide, lag * Mathf.Lerp(24f, 12f, brake) - Mathf.Lerp(8f, 0f, brake), amount), p = Mathf.Lerp(-7f, late * 17f - 3f, amount);
                float back = sweep * 26f, close = lift * amount * 16f;
                arm[i].Turn(Quaternion.Slerp(Quaternion.Euler(0f, s * (-back * 0.5f), s * a), Quaternion.Euler(0f, s * 80f, s * -4f), folded));
                hand[i].Turn(Quaternion.Slerp(Quaternion.Euler(0f, s * (back + close), s * h), Quaternion.Euler(0f, s * 9f, s * 2f), folded));
                tip[i].Turn(Quaternion.Slerp(Quaternion.Euler(0f, s * (back * 0.6f + close * 0.5f), s * p), Quaternion.Euler(0f, s * 3f, 0f), folded));
                hand[i].Bone.localScale = Vector3.one * Mathf.Lerp(1f, 0.74f, folded);   // fechada, a mao dobra por baixo do braco
            }
        }
    }
}
