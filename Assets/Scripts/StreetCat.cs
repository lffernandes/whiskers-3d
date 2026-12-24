using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    /// <summary>Sujeira: leve sai no banho de casa; pesada, so no pet shop.</summary>
    public enum Dirt { Limpo, Leve, Pesada }

    // Gato de rua, mecanica 1 do GDD (§7.2, §8.3): Idle -> Alert (Izzy no raio) -> Captured (Confianca >= 70 + caixa pela roda, Interactions).
    // Portado do StreetCat 2D (E:\whiskers): mesma regra de Confianca, distancia agora no plano XZ.
    [RequireComponent(typeof(CatPartner))]
    public class StreetCat : MonoBehaviour
    {
        public enum State { Idle, Alert, Captured, Delivered }
        public enum Temperament { Calm, Curious }

        [Tooltip("Identidade unica do gato: nome e aparencia podem repetir.")]
        public string id;
        public string catName = "Gato de rua";
        [Tooltip("Copia dele num lugar de saida: so aparece se a Izzy chegar com ele na caixa. Solto la, volta pra onde foi visto por ultimo na ilha.")]
        public bool visitor;
        Vector3 spot;   // ultimo lugar dele na ilha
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
        // suja -> banho em casa (leve) ou no pet shop; ferida -> cura da mochila do mesmo nivel ou veterinario; doente -> so veterinario.
        public Dirt dirt;
        public bool dirty => dirt > Dirt.Limpo;
        public Injury injury;
        public bool sick;
        public bool Healthy => !dirty && injury == Injury.Nenhum && !sick;
        public string HealthLabel => Healthy ? "saudável" : string.Join(" · ", System.Linq.Enumerable.Where(new[] { dirt == Dirt.Leve ? "um pouco suja" : dirty ? "muito suja" : null, injury == Injury.Nenhum ? null : injury == Injury.Leve ? "ferida leve" : "ferida média", sick ? "doente" : null }, x => x != null));

        // Gato de rua dentro da caixa da Izzy (lojas e entrega perguntam). Gato de casa na caixa nao conta aqui.
        public static StreetCat Carried() => CatPartner.InCarrier != null ? CatPartner.InCarrier.Street : null;

        public State CurrentState
        {
            get => state;
            private set
            {
                state = value;
                var partner = GetComponent<CatPartner>();
                if (partner.Boxed != (value == State.Captured)) partner.SetBoxed(value == State.Captured);
            }
        }
        State state;
        Renderer[] renderers;
        public float Trust { get; private set; }
        bool IsCaptureReady => CurrentState != State.Captured && Trust >= captureThreshold;

        Izzy izzy;
        CatBody body;
        bool turning;
        float walkingHome;
        /// <summary>No meio de uma interacao com a Izzy: quem conduz e o Interactions.</summary>
        [System.NonSerialized] public bool held;
        /// <summary>Acabou de levar susto (Izzy correndo perto): nao aceita nada agora.</summary>
        public bool Scared => scareCooldown > 0f;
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

            if (held) { lastRate = 0f; return; }
            switch (CurrentState)
            {
                case State.Idle: TickIdle(dt, dist); break;
                case State.Alert: TickAlert(dt, toIzzy, dist); break;
                case State.Captured: break;   // viaja na caixa, nas costas da Izzy (Carrier)
                case State.Delivered: TickDelivered(dt); break;
            }
        }

        Transform newHome;

        // Entrega (GDD §8.1 passo 6): vai ate o tutor e some "pra dentro de casa".
        public void HandOver(Transform tutor)
        {
            StartCoroutine(JumpOut());
            newHome = tutor;
            walkingHome = 0f;
            CurrentState = State.Delivered;
            Say($"*{catName} reconheceu a tutora!*", 2.5f);
        }

        void TickDelivered(float dt)
        {
            Vector3 to = newHome.position - transform.position;
            to.y = 0f;
            if (body.airborne) return;   // ainda pulando da caixa
            body.Walk(newHome.position, followSpeed * 0.35f, 0.75f);
            walkingHome += dt;
            if ((to.magnitude <= 0.95f || walkingHome > 6f) && Time.time >= floatUntil) gameObject.SetActive(false);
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

            Watch(toIzzy);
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
                body.Walk(izzy.transform.position, curiousApproachSpeed, curiousStopDistance);
        }

        internal void BoxIn() => CurrentState = State.Captured;
        /// <summary>Saiu da caixa. A confianca continua: da pra por de novo.</summary>
        internal void BoxOut() => CurrentState = State.Alert;

        // Entrega: pula da caixa pro lado da Izzy (na frente dela, ou no primeiro lado livre).
        System.Collections.IEnumerator JumpOut()
        {
            var spot = izzy.transform.position + izzy.transform.forward * 0.9f;
            for (int i = 0; i < 8; i++)
            {
                var p = izzy.transform.position + Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 45f, 0f) * izzy.transform.forward * 0.9f;
                if (CatBody.Free(p)) { spot = p; break; }
            }
            body.airborne = true;
            yield return GetComponent<CatPartner>().Hop(spot);
            izzy.GetComponent<Inventory>().BoxOut();
        }

        // Acompanha a Izzy com a cabeca; so vira o corpo quando ela sai do alcance do pescoco.
        void Watch(Vector3 toIzzy)
        {
            body.LookAt(izzy.transform.position + Vector3.up * 1.1f);
            float off = Vector3.Angle(transform.forward, toIzzy);
            if (off > 50f) turning = true;
            if (turning && body.Face(toIzzy, 140f) < 6f) turning = false;
        }

        public void Say(string text, float seconds) { floatText = text; floatUntil = Time.time + seconds; }

        public void Write(SaveData d) => d.cats.Add(new SaveData.Cat { id = id, name = catName, state = CurrentState, trust = Trust, dirty = dirty, dirt = dirt, injury = injury, sick = sick, pos = visitor ? spot : transform.position });

        public void Read(SaveData d)
        {
            int i = d.cats.FindIndex(c => string.IsNullOrEmpty(c.id) ? c.name == catName : c.id == id);   // save antigo so tem o nome
            if (i < 0) return;   // gato novo, que nao existia nesse save
            var s = d.cats[i];
            Trust = s.trust; dirt = s.dirt > Dirt.Limpo ? s.dirt : s.dirty ? Dirt.Pesada : Dirt.Limpo; sick = s.sick;
            injury = s.injury > Injury.Nenhum ? s.injury : s.hurt ? Injury.Leve : Injury.Nenhum;   // save de antes dos niveis so tinha "hurt"
            if (visitor) spot = s.pos; else transform.position = s.pos;
            CurrentState = s.state;
            if (s.state == State.Delivered || visitor && s.state != State.Captured) gameObject.SetActive(false);   // ja mora com a tutora
        }

        void Awake() { renderers = GetComponentsInChildren<Renderer>(); body = GetComponent<CatBody>(); }
        void Start()
        {
            ApplyLook();
            if (visitor && CurrentState != State.Captured) gameObject.SetActive(false);   // Play direto na cena, sem jogo salvo
        }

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

        public void Clean() { dirt = Dirt.Limpo; ApplyLook(); Say("*limpinha!*", 2f); }
        /// <summary>Trata ferimento ate este nivel; mais grave continua.</summary>
        public void Heal(Injury level) { if (injury > level) return; injury = Injury.Nenhum; Say("*ronrona, bem melhor*", 2.5f); }
        public void Cure() { injury = Injury.Nenhum; sick = false; ApplyLook(); Say("*bem melhor depois do veterinário*", 2.5f); }

        // Sujeira escurece a pelagem (MaterialPropertyBlock: nao altera o material compartilhado).
        void ApplyLook()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                var baseColor = r.sharedMaterial.GetColor("_BaseColor");
                block.SetColor("_BaseColor", dirty ? Color.Lerp(baseColor, new Color(0.35f, 0.3f, 0.28f), dirt == Dirt.Leve ? 0.32f : 0.55f) : baseColor);
                r.SetPropertyBlock(block);
            }
        }

        // Etiqueta sobre o gato: fala, estado de saude, confianca e o "[E]" que abre a roda.
        VisualElement tag, health, trust, trustBar, trustFill, grab;
        string trustWord;
        Label bubble;

        void LateUpdate()
        {
            if (tag == null)
            {
                tag = Ui.El("tag away", Ui.Layer("world"));
                bubble = Ui.Text("", "bubble", tag);
                health = Ui.Chip("healing", "", "chip--rose", tag);
                trust = Ui.Chip("favorite", "", "", tag);   // a palavra diz o mesmo que a cor da barra
                trustBar = Ui.Bar("", tag, out trustFill);
                grab = Ui.El("chip", tag);
                Ui.Key("Interact", grab);
                Ui.Icon("pets", "", grab);
                Ui.Text(catName, "", grab);
            }
            // No modo foto e nas telas a Izzy fica congelada: nada por cima do gato.
            if (izzy == null || izzy.Frozen && !izzy.Acting) { Ui.Fade(tag, false); return; }
            bool talk = Time.time < floatUntil;
            bool sick = !Healthy && CurrentState != State.Delivered && CurrentState != State.Idle;
            bool alert = CurrentState == State.Alert;
            bool near = InteractionWheel.Target != null && InteractionWheel.Target.Street == this;
            if (!(talk || sick || alert || near)) { Ui.Fade(tag, false); return; }
            Ui.Show(bubble, talk);   // depois do retorno: sumindo, a etiqueta fica inteira ate apagar
            Ui.Show(health, sick);
            Ui.Show(trustBar, alert); Ui.Show(trust, alert);
            Ui.Show(grab, near);
            if (talk) bubble.text = floatText;
            if (sick) Ui.SetChip(health, HealthLabel);
            Ui.Fill(trustFill, Trust / 100f);
            string word = TrustWord;
            if (alert && word != trustWord) { trustWord = word; Ui.SetChip(trust, word); Ui.SetIcon(trust.Q(className: "icon"), IsCaptureReady ? "check" : "favorite"); }
            trustBar.EnableInClassList("bar--leaf", IsCaptureReady);
            trustBar.EnableInClassList("bar--terracotta", !IsCaptureReady && lastRate < 0f);
            Ui.Place(tag, transform.position + Vector3.up * 0.9f);
        }

        /// <summary>Confianca em palavras (etiqueta e diario).</summary>
        public string TrustWord => IsCaptureReady ? "Confia em você" : Scared || lastRate < 0f ? "Assustando" : Trust >= 40f ? "Se acostumando" : "Ainda não confia";

        void OnDestroy() => tag?.RemoveFromHierarchy();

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
