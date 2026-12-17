using UnityEngine;

namespace Whiskers
{
    // Gato de rua, mecanica 1 do GDD (§7.2, §8.3): Idle -> Alert (Izzy no raio) -> Captured (Confianca >= 70 + E).
    // Portado do StreetCat 2D (E:\whiskers): mesma regra de Confianca, distancia agora no plano XZ.
    public class StreetCat : MonoBehaviour
    {
        public enum State { Idle, Alert, Captured, Delivered }
        public enum Temperament { Calm, Curious }

        public string catName = "Gato de rua";
        public Temperament temperament = Temperament.Calm;
        public float detectionRadius = 4f;
        public float trustRange = 2.5f;
        public float captureThreshold = 70f;
        public float trustGainCrouch = 28f;
        public float trustGainWalk = 12f;
        public float trustGainIdle = 4f;
        public float trustLossRun = 50f;
        public float trustDecayPerSec = 1.5f;
        public float curiousApproachSpeed = 1.2f;
        public float curiousStopDistance = 1.2f;
        public float followDistance = 1.2f;
        public float followSpeed = 4.5f;

        // Saude (GDD §8.3 parametro 2): suja e/ou ferida precisa de cuidado antes da foto valer.
        public bool dirty;
        public bool hurt;
        public bool Healthy => !dirty && !hurt;
        public string HealthLabel => dirty && hurt ? "suja · ferida" : dirty ? "suja" : hurt ? "ferida" : "saudavel";

        public State CurrentState { get; private set; }
        public float Trust { get; private set; }
        public bool IsCaptureReady => CurrentState != State.Captured && Trust >= captureThreshold;

        Izzy izzy;
        float lastRate;
        float scareCooldown;
        string floatText;
        float floatUntil;

        void Update()
        {
            if (izzy == null && (izzy = FindAnyObjectByType<Izzy>()) == null) return;

            float dt = Time.deltaTime;
            scareCooldown -= dt;
            Vector3 toIzzy = izzy.transform.position - transform.position;
            toIzzy.y = 0f;
            float dist = toIzzy.magnitude;

            switch (CurrentState)
            {
                case State.Idle: TickIdle(dt, dist); break;
                case State.Alert: TickAlert(dt, toIzzy, dist); break;
                // Ferida anda mais devagar atras da Izzy.
                case State.Captured: Follow(dt, toIzzy, dist, followDistance, hurt ? followSpeed * 0.6f : followSpeed); break;
                case State.Delivered: TickDelivered(dt); break;
            }
        }

        Transform newHome;

        // Entrega (GDD §8.1 passo 6): vai ate o dono e some "pra dentro de casa".
        public void HandOver(Transform owner)
        {
            newHome = owner;
            CurrentState = State.Delivered;
            Say($"*{catName} reconheceu a dona!*", 2.5f);
        }

        void TickDelivered(float dt)
        {
            Vector3 to = newHome.position - transform.position;
            to.y = 0f;
            Follow(dt, to, to.magnitude, 0.6f, followSpeed * 0.6f);
            if (to.magnitude <= 0.65f && Time.time >= floatUntil) gameObject.SetActive(false);
        }

        void TickIdle(float dt, float dist)
        {
            // Escoa devagar: recompensa voltar com paciencia em vez de zerar.
            Trust = Mathf.Max(0f, Trust - trustDecayPerSec * dt);
            if (dist <= detectionRadius) { CurrentState = State.Alert; Say("!", 1f); }
        }

        void TickAlert(float dt, Vector3 toIzzy, float dist)
        {
            // Histerese evita piscar Idle/Alert na borda do raio.
            if (dist > detectionRadius * 1.15f) { CurrentState = State.Idle; lastRate = 0f; return; }

            Face(toIzzy);
            bool moving = izzy.Velocity.sqrMagnitude > 0.01f;
            float rate;
            if (izzy.IsRunning && moving)
            {
                rate = -trustLossRun;
                if (scareCooldown <= 0f) { Say("*se assusta!*", 1.5f); scareCooldown = 3f; }
            }
            else if (dist > trustRange) rate = 0f;
            else if (izzy.IsCrouching) rate = trustGainCrouch;
            else if (moving) rate = trustGainWalk;
            else rate = trustGainIdle;

            Trust = Mathf.Clamp(Trust + rate * dt, 0f, 100f);
            lastRate = rate;

            if (temperament == Temperament.Curious && rate >= 0f)
                Follow(dt, toIzzy, dist, curiousStopDistance, curiousApproachSpeed);

            if (izzy.InteractPressed && dist <= trustRange) TryCapture();
        }

        void TryCapture()
        {
            if (!IsCaptureReady) { Say($"*{catName} se encolhe...*", 1.5f); return; }
            CurrentState = State.Captured;
            izzy.Play("PickUp");
            Say($"*{catName} confiou em voce!*", 2.5f);
            Debug.Log($"[StreetCat] {catName} capturado (confianca {Trust:F0}).");
        }

        void Follow(float dt, Vector3 toIzzy, float dist, float stopAt, float speed)
        {
            if (dist <= stopAt) return;
            Face(toIzzy);
            transform.position += toIzzy.normalized * Mathf.Min(speed * dt, dist - stopAt);
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        void Say(string text, float seconds) { floatText = text; floatUntil = Time.time + seconds; }

        void Start() => ApplyLook();

        public void Clean() { dirty = false; ApplyLook(); Say("*limpinha!*", 2f); }
        public void Heal() { hurt = false; ApplyLook(); Say("*ronrona aliviada*", 2f); }

        // Sujeira escurece a pelagem (MaterialPropertyBlock: nao altera o material compartilhado).
        void ApplyLook()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                var baseColor = r.sharedMaterial.GetColor("_BaseColor");
                block.SetColor("_BaseColor", dirty ? Color.Lerp(baseColor, new Color(0.35f, 0.3f, 0.28f), 0.55f) : baseColor);
                r.SetPropertyBlock(block);
            }
        }

        // Barra de Confianca + texto flutuante placeholder (GDD §15.3: verde >70, vermelho caindo, amarelo neutro).
        void OnGUI()
        {
            var cam = Camera.main;
            // No modo foto (Izzy congelada) o visor e' da camera: sem barra nem texto por cima.
            if (cam == null || izzy == null || izzy.Frozen) return;
            var s = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
            if (s.z < 0f) return;
            s.y = Screen.height - s.y;
            var prev = GUI.color;

            if (!Healthy && CurrentState != State.Delivered && CurrentState != State.Idle)
                GUI.Label(new Rect(s.x - 60f, s.y - 54f, 120f, 20f), HealthLabel, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.95f, 0.55f, 0.4f) } });

            if (Time.time < floatUntil)
                GUI.Label(new Rect(s.x - 100f, s.y - 34f, 200f, 22f), floatText, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });

            if (CurrentState == State.Alert)
            {
                const float W = 60f, H = 8f;
                var bg = new Rect(s.x - W / 2f, s.y - H / 2f, W, H);
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(bg, Texture2D.whiteTexture);
                GUI.color = IsCaptureReady ? new Color(0.45f, 0.8f, 0.4f) : lastRate < 0f ? new Color(0.85f, 0.3f, 0.25f) : new Color(0.92f, 0.78f, 0.35f);
                GUI.DrawTexture(new Rect(bg.x + 1f, bg.y + 1f, (W - 2f) * Trust / 100f, H - 2f), Texture2D.whiteTexture);
                if (IsCaptureReady) { GUI.color = Color.white; GUI.Label(new Rect(s.x - 60f, s.y + 6f, 120f, 22f), "[E] Pegar no colo"); }
            }
            GUI.color = prev;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
            Gizmos.color = new Color(0.4f, 0.8f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, trustRange);
        }
#endif
    }
}
