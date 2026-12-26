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
        public enum State { Idle, Alert, Captured, Delivered, Sheltered, Adopted }   // o save guarda o numero: estado novo entra no fim
        public enum Temperament { Calm, Curious }

        [Tooltip("Identidade unica do gato: nome e aparencia podem repetir.")]
        public string id;
        public string catName = "Gato de rua";
        [Tooltip("Copia dele num lugar de saida: so aparece se a Izzy chegar com ele na caixa. Solto la, volta pra onde foi visto por ultimo na ilha.")]
        public bool visitor;
        Vector3 spot;   // ultimo lugar dele na ilha
        /// <summary>Acolhido na praca: mora la ate a adocao, mesmo quando viaja na caixa da Izzy.</summary>
        [System.NonSerialized] public bool resident;
        string shelterId;
        /// <summary>Quem adotou (nulo = ninguem).</summary>
        public string AdoptedBy { get; private set; }
        /// <summary>Ja tem casa: de volta com o tutor ou adotado.</summary>
        public bool Gone => CurrentState is State.Delivered or State.Adopted;
        /// <summary>Tutor que procura exatamente este gato (nulo = nenhum): esse volta pra casa, nao vai pro abrigo.</summary>
        public string SoughtBy => FindAnyObjectByType<Whiskbook>() is { } book && book.Requests.Find(r => r.catId == id && r.state != Whiskbook.RequestState.Delivered) is { } q ? q.tutor : null;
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
                bool lived = state == State.Sheltered;
                state = value;
                if (value == State.Sheltered && !lived) (TryGetComponent<HouseCat>(out var h) ? h : gameObject.AddComponent<HouseCat>()).Live(true, Plaza.Instance);
                else if (lived && value != State.Sheltered) GetComponent<HouseCat>().Live(false, null);
                if (Partner.Boxed != (value == State.Captured)) Partner.SetBoxed(value == State.Captured);
            }
        }
        State state;
        Renderer[] renderers;
        public float Trust { get; private set; }
        bool IsCaptureReady => CurrentState != State.Captured && Trust >= captureThreshold;

        CatPartner partner;
        CatPartner Partner => partner != null ? partner : partner = GetComponent<CatPartner>();
        Izzy izzy;
        CatBody body;
        bool turning;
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
                case State.Delivered: TickDelivered(dist); break;
                case State.Sheltered: break;   // vive na praca (HouseCat)
                case State.Adopted: if (dist > 14f || !Fair.Open) gameObject.SetActive(false); break;
            }
        }

        bool promised;   // a entrega ja vale (e foi gravada), so falta a cena acabar
        /// <summary>Daqui em diante ele e do tutor: fechar o jogo no meio do reencontro nao desfaz nem repete.</summary>
        public void Promise() => promised = true;

        /// <summary>Fim do reencontro: mora com o tutor. Fica do lado dele ate a Izzy se afastar; sumir na frente dela seria um corte.</summary>
        public void HandOver() { promised = false; CurrentState = State.Delivered; }

        /// <summary>Passa a morar na praca, com abrigo se houver vaga. O mesmo gato, com tudo o que ele ja era.</summary>
        internal Shelter TakeIn(string wanted)
        {
            resident = true;
            var s = Plaza.Instance.House(this, wanted);
            shelterId = s != null ? s.id : null;
            return s;
        }
        /// <summary>Ja esta solto na praca: comeca a vida la.</summary>
        internal void Settled() => CurrentState = State.Sheltered;

        string adopting;
        /// <summary>A adocao vale (e e gravada) agora; a cena so mostra.</summary>
        public void PromiseAdoption(string tutor) => adopting = tutor;
        /// <summary>Foi adotado: sai da praca e do abrigo, e nunca mais volta a rua.</summary>
        internal void Adopted()
        {
            AdoptedBy = adopting ?? AdoptedBy; adopting = null;
            if (Plaza.Instance != null) Plaza.Instance.Vacate(this);
            resident = false; shelterId = null;
            CurrentState = State.Adopted;
        }

        void TickDelivered(float dist)
        {
            if (dist > 14f || GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite) gameObject.SetActive(false);
        }

        // Passar de "ainda nao" pra "confia em voce": para, pisca devagar, da meio passo e levanta o rabo.
        const float StepAt = 0.8f, MomentEnd = 1.4f;
        float moment = -99f;
        void Gain(float trust)
        {
            bool before = Trust >= captureThreshold;
            Trust = Mathf.Clamp(Trust + trust, 0f, 100f);
            if (before || Trust < captureThreshold) return;
            moment = Time.time;
            Partner.Voice("trinado", 0.55f);
            if (TryGetComponent<CatAnimator>(out var a)) a.Trusting();
        }

        void TickIdle(float dt, float dist)
        {
            body.Coast(curiousApproachSpeed);   // vinha andando e a Izzy se afastou: freia
            // Escoa devagar: recompensa voltar com paciencia em vez de zerar.
            Trust = Mathf.Max(0f, Trust - trustDecayPerSec * dt);
            if (dist <= detectionRadius) { CurrentState = State.Alert; Say("!", 1f); Partner.Voice(temperament == Temperament.Curious ? "trinado" : null, 0.45f); }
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
                if (scareCooldown <= 0f) { Say("*se assusta!*", 1.5f); scareCooldown = 3f; Partner.Voice("bufo", 0.4f); }
            }
            else if (dist > trustRange) rate = 0f;
            else if (izzy.IsCrouching) rate = trustGainCrouch;
            else if (moving) rate = trustGainWalk;
            else rate = trustGainIdle;

            Gain(rate * dt);
            lastRate = rate;
            if (Time.time < moment + MomentEnd)
            {
                if (Time.time > moment + StepAt) body.Walk(izzy.transform.position, 0.6f, 1.05f);   // meio passo, por vontade dele
                return;
            }

            if (temperament == Temperament.Curious && rate >= 0f)
                body.Walk(izzy.transform.position, curiousApproachSpeed, curiousStopDistance);
        }

        internal void BoxIn() => CurrentState = State.Captured;
        /// <summary>Saiu da caixa. A confianca continua: da pra por de novo.</summary>
        internal void BoxOut() => CurrentState = resident && Plaza.Near(transform.position) ? State.Sheltered : State.Alert;

        // Acompanha a Izzy com a cabeca; so vira o corpo quando ela sai do alcance do pescoco.
        void Watch(Vector3 toIzzy)
        {
            body.LookAt(izzy.transform.position + Vector3.up * 1.1f);
            float off = Vector3.Angle(transform.forward, toIzzy);
            if (off > 50f) turning = true;
            if (turning && body.Face(toIzzy, 140f) < 6f) turning = false;
        }

        public void Say(string text, float seconds) { floatText = text; floatUntil = Time.time + seconds; }

        public void Write(SaveData d) => d.cats.Add(new SaveData.Cat { id = id, name = catName, state = promised ? State.Delivered : adopting != null ? State.Adopted : CurrentState, resident = resident && adopting == null, shelter = adopting == null ? shelterId : null, tutor = adopting ?? AdoptedBy, trust = Trust, dirty = dirty, dirt = dirt, injury = injury, sick = sick, pos = visitor ? spot : transform.position });

        public void Read(SaveData d)
        {
            int i = d.cats.FindIndex(c => string.IsNullOrEmpty(c.id) ? c.name == catName : c.id == id);   // save antigo so tem o nome
            if (i < 0) return;   // gato novo, que nao existia nesse save
            var s = d.cats[i];
            Trust = s.trust; dirt = s.dirt > Dirt.Limpo ? s.dirt : s.dirty ? Dirt.Pesada : Dirt.Limpo; sick = s.sick;
            injury = s.injury > Injury.Nenhum ? s.injury : s.hurt ? Injury.Leve : Injury.Nenhum;   // save de antes dos niveis so tinha "hurt"
            if (visitor) spot = s.pos; else transform.position = s.pos;
            resident = s.resident; shelterId = s.shelter; AdoptedBy = string.IsNullOrEmpty(s.tutor) ? null : s.tutor;
            if (resident && !visitor && Plaza.Instance != null)
            {
                var home = TakeIn(shelterId);
                if (s.state != State.Captured) { transform.position = home != null ? home.door.position : Plaza.Instance.way.position; s.state = State.Sheltered; }   // nunca preso numa parede nem de volta na rua
            }
            CurrentState = s.state;
            if (Gone || visitor && s.state != State.Captured) gameObject.SetActive(false);   // ja mora com a tutora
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
            if (Gone) return;
            if (CurrentState != State.Captured && trust > 0f)
            {
                Gain(trust);
                if (CurrentState == State.Idle) CurrentState = State.Alert;
            }
            Say(text, 2f);
        }

        public void Clean() { dirt = Dirt.Limpo; ApplyLook(); Say("*limpinha!*", 2f); }
        /// <summary>Trata ferimento ate este nivel; mais grave continua.</summary>
        public void Heal(Injury level) { if (injury > level) return; injury = Injury.Nenhum; Say("*ronrona, bem melhor*", 2.5f); Partner.Purr(3.5f); }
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
        VisualElement tag, health, sickIcon, trust, trustBar, trustFill, grab;
        float shownTrust, healthUntil; bool seen;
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
                sickIcon = Ui.Icon("healing", "icon--rose", trust);   // o que ele tem aparece por extenso quando ela o encontra e no diario
                trustBar = Ui.Bar("bar--fio", tag, out trustFill);
                grab = Ui.El("chip", tag);
                Ui.Key("Interact", grab);
                Ui.Icon("pets", "", grab);
                Ui.Text(catName, "", grab);
            }
            // No modo foto e nas telas a Izzy fica congelada: nada por cima do gato.
            if (izzy == null || izzy.Frozen && !izzy.Acting || Interactions.Scene) { Ui.Fade(tag, false); return; }
            bool talk = Time.time < floatUntil;
            bool sick = !Healthy && (CurrentState is State.Alert or State.Captured);
            bool alert = CurrentState == State.Alert;
            if (alert && !seen) { seen = true; healthUntil = Time.time + 4f; } else if (!alert) seen = false;
            bool near = InteractionWheel.Target != null && InteractionWheel.Target.Street == this;
            if (!(talk || sick || alert || near)) { Ui.Fade(tag, false); return; }
            Ui.Show(bubble, talk);   // depois do retorno: sumindo, a etiqueta fica inteira ate apagar
            // uma coisa de cada vez: fala, depois o que ele tem, depois a confianca
            bool tell = sick && !talk && (!alert || Time.time < healthUntil), bond = alert && !talk && !tell;
            Ui.Show(health, tell);
            Ui.Show(trustBar, bond); Ui.Show(trust, bond);
            Ui.Show(sickIcon, sick);
            Ui.Show(grab, near);
            if (talk) bubble.text = floatText;
            if (tell) Ui.SetChip(health, HealthLabel);
            shownTrust = Mathf.Lerp(shownTrust, Trust, 1f - Mathf.Exp(-12f * Time.deltaTime));
            Ui.Fill(trustFill, shownTrust / 100f);
            string word = TrustWord;
            if (alert && word != trustWord) { trustWord = word; Ui.SetChip(trust, word); Ui.SetIcon(trust.Q(className: "icon"), IsCaptureReady ? "check" : word == "Assustando" ? "close" : "favorite"); }
            // vermelho e o vinculo: cheia ou vazia, a barra nao troca de cor. Susto: treme e troca o icone
            trust.style.translate = new Translate(lastRate < 0f && !Prefs.Now.reduceMotion ? Mathf.Sin(Time.time * 45f) * 3f : 0f, 0f);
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
