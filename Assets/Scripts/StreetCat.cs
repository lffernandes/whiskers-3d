using UnityEngine;
using UnityEngine.UIElements;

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

        // Saude (GDD §8.3 parametro 2): precisa de cuidado antes da foto valer. Cada problema tem seu lugar:
        // suja -> banho no pet shop; ferida (leve) -> curativo em casa ou veterinario; doente -> so veterinario.
        public bool dirty;
        public bool hurt;
        public bool sick;
        public bool Healthy => !dirty && !hurt && !sick;
        public string HealthLabel => Healthy ? "saudável" : string.Join(" · ", System.Linq.Enumerable.Where(new[] { dirty ? "suja" : null, hurt ? "ferida" : null, sick ? "doente" : null }, x => x != null));

        // Gato que esta no colo/seguindo a Izzy (no prototipo, no maximo um).
        // Guardado ao entrar/sair da caixa: HUD, casa e lojas perguntam todo quadro (auditoria item 4).
        public static StreetCat Carried() => carried;
        static StreetCat carried;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => carried = null;   // Play rapido nao recarrega o dominio

        public State CurrentState
        {
            get => state;
            private set
            {
                state = value;
                if (value == State.Captured) carried = this;
                else if (carried == this) carried = null;
            }
        }
        State state;
        Renderer[] renderers;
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
                // Viaja dentro da caixa de transporte, nas maos da Izzy (gato escondido, so a caixa aparece).
                case State.Captured: InBox(); break;
                case State.Delivered: TickDelivered(dt); break;
            }
        }

        Transform newHome;

        // Entrega (GDD §8.1 passo 6): vai ate o dono e some "pra dentro de casa".
        public void HandOver(Transform owner)
        {
            LeaveBox();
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

            if (dist <= trustRange && izzy.UseInteract()) TryCapture();
        }

        void TryCapture()
        {
            if (!IsCaptureReady) { Say($"*{catName} se encolhe...*", 1.5f); return; }
            var inv = izzy.GetComponent<Inventory>();
            if (inv != null && !inv.BoxIn(this)) return;
            CurrentState = State.Captured;
            izzy.Play("PickUp");
            Say($"*{catName} confiou em você!*", 2.5f);
            Debug.Log($"[StreetCat] {catName} capturado (confianca {Trust:F0}).");
        }

        void InBox()
        {
            var box = izzy.GetComponent<Inventory>()?.carrierModel;
            transform.position = box != null ? box.transform.position : izzy.transform.position;
            transform.rotation = izzy.transform.rotation;
            ShowBody(false);
        }

        void ShowBody(bool on) { foreach (var r in renderers) if (r.enabled != on) r.enabled = on; }

        // Sai da caixa do lado da Izzy (entrega ou soltar pra foto). A confianca continua: da pra pegar de novo.
        void LeaveBox()
        {
            transform.position = izzy.transform.position + izzy.transform.forward * 0.9f;
            ShowBody(true);
            izzy.GetComponent<Inventory>()?.BoxOut(this);
        }

        public void Release()
        {
            if (CurrentState != State.Captured) return;
            LeaveBox();
            CurrentState = State.Alert;
            Say($"*{catName} se espreguiça*", 2f);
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

        void Awake() => renderers = GetComponentsInChildren<Renderer>();
        void Start() => ApplyLook();

        // Item rapido da Izzy (racao, sache, varinha): confianca sobe na hora e o gato fica atento a ela.
        public void Offer(float trust, string text)
        {
            if (CurrentState == State.Delivered) return;
            if (CurrentState != State.Captured && trust > 0f)
            {
                Trust = Mathf.Clamp(Trust + trust, 0f, 100f);
                if (CurrentState == State.Idle) CurrentState = State.Alert;
            }
            Say(text, 2f);
        }

        public void Clean() { dirty = false; ApplyLook(); Say("*limpinha!*", 2f); }
        public void Heal() { hurt = false; ApplyLook(); Say("*ronrona aliviada*", 2f); }
        public void Cure() { hurt = false; sick = false; ApplyLook(); Say("*bem melhor depois do veterinário*", 2.5f); }

        // Sujeira escurece a pelagem (MaterialPropertyBlock: nao altera o material compartilhado).
        void ApplyLook()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                var baseColor = r.sharedMaterial.GetColor("_BaseColor");
                block.SetColor("_BaseColor", dirty ? Color.Lerp(baseColor, new Color(0.35f, 0.3f, 0.28f), 0.55f) : baseColor);
                r.SetPropertyBlock(block);
            }
        }

        // Etiqueta sobre o gato: fala, estado de saude, confianca e o "[E] Pegar no colo".
        VisualElement tag, health, trustBar, trustFill, grab;
        Label bubble, grabText;

        void LateUpdate()
        {
            if (tag == null)
            {
                tag = Ui.El("tag", Ui.Layer("world"));
                bubble = Ui.Text("", "bubble", tag);
                health = Ui.Chip("healing", "", "chip--rose", tag);
                trustBar = Ui.Bar("", tag, out trustFill);
                grab = Ui.El("chip", tag);
                Ui.Key("E", grab);
                Ui.Icon("pets", "", grab);
                grabText = Ui.Text("", "", grab);
            }
            // No modo foto e nas telas a Izzy fica congelada: nada por cima do gato.
            if (izzy == null || izzy.Frozen) { Ui.Show(tag, false); return; }
            bool talk = Time.time < floatUntil;
            bool sick = !Healthy && CurrentState != State.Delivered && CurrentState != State.Idle;
            bool alert = CurrentState == State.Alert;
            Ui.Show(bubble, talk);
            Ui.Show(health, sick);
            Ui.Show(trustBar, alert);
            Ui.Show(grab, alert && IsCaptureReady);
            if (!(talk || sick || alert)) { Ui.Show(tag, false); return; }
            if (talk) bubble.text = floatText;
            if (alert && IsCaptureReady) grabText.text = izzy.GetComponent<Inventory>()?.BoxLabel ?? "Pegar";
            if (sick) Ui.SetChip(health, HealthLabel);
            Ui.Fill(trustFill, Trust / 100f);
            trustBar.EnableInClassList("bar--leaf", IsCaptureReady);
            trustBar.EnableInClassList("bar--terracotta", !IsCaptureReady && lastRate < 0f);
            Ui.Place(tag, transform.position + Vector3.up * 0.9f);
        }

        void OnDestroy() { tag?.RemoveFromHierarchy(); if (carried == this) carried = null; }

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
