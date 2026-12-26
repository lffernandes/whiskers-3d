using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // O lado do gato em qualquer interacao com a Izzy, igual pra gato de rua (StreetCat) e de casa (HouseCat).
    // Nao guarda confianca nem estado proprio: pergunta e devolve pra quem ja guarda (StreetCat, HouseCat).
    // Enquanto Engaged, a vida normal do gato para e so quem engatou mexe nele.
    public class CatPartner : MonoBehaviour
    {
        /// <summary>Gato dentro da caixa da Izzy (no maximo um).</summary>
        public static CatPartner InCarrier { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => InCarrier = null;   // Play rapido nao recarrega o dominio

        StreetCat street; HouseCat house; CatBody body; CatAnimator poser; Izzy izzy;
        public StreetCat Street => street != null ? street : street = GetComponent<StreetCat>();
        /// <summary>A vida solta dele; gato de rua so tem depois de acolhido (StreetCat liga e desliga).</summary>
        public HouseCat House { get { if (house == null) house = GetComponent<HouseCat>(); return house != null && house.enabled ? house : null; } }
        public CatBody Body => body != null ? body : body = GetComponent<CatBody>();
        CatVoice voice;
        /// <summary>Vocalizacao dele (CatVoice.Say); sem nome, o miado proprio.</summary>
        public void Voice(string sound = null, float volume = 0.6f) { if (voice != null || TryGetComponent(out voice)) voice.Say(sound, volume, true); }
        public void Purr(float seconds) { if (voice != null || TryGetComponent(out voice)) voice.PurrFor(seconds); }
        CatAnimator Poser => poser != null ? poser : poser = GetComponent<CatAnimator>();
        Izzy Player => izzy != null ? izzy : izzy = FindAnyObjectByType<Izzy>();

        public string Name => Street != null ? Street.catName : name;
        public bool Boxed => InCarrier == this;
        public bool Engaged { get; private set; }
        /// <summary>Da pra comecar algo com ele agora: no chao, acordado e livre.</summary>
        public bool Free => isActiveAndEnabled && !Engaged && !Boxed && Body != null && !Body.airborne && !Body.perched && (Street == null || !Street.Gone);
        public bool Scared => Street != null && Street.Scared;
        public bool Trusts(float level) => Street == null || Street.Trust >= level;

        // ---- quem manda no gato -------------------------------------------------------------------------
        /// <summary>Para e presta atencao na Izzy (roda aberta), sem prender o gato numa acao.</summary>
        public void Attend(bool on) { if (!Engaged && !Boxed && House != null) House.Hold(on); }

        public bool Engage()
        {
            if (!Free) return false;
            Engaged = true;
            Control(true);
            return true;
        }

        public void Disengage()
        {
            if (!Engaged) return;
            if (session != null) StopCoroutine(session);
            session = null;
            faceIzzy = false;
            DropToy();
            if (meal != null) Destroy(meal);
            Engaged = false;
            Control(false);
        }

        void Control(bool on)
        {
            if (Street != null) Street.held = on;
            if (House != null && !Boxed) House.Hold(on);
            Pose(Boxed ? 10 : -1);
            if (Poser != null) Poser.quiet = on || Boxed;
            Body.held = on;
            Body.airborne = false;
            if (Player != null) Body.IgnoreCollision(Player.GetComponent<CharacterController>(), on);   // a mao dela chega perto
        }

        void OnDisable() { if (Engaged) Disengage(); }   // sumiu pelo relogio no meio
        void OnDestroy() { if (Boxed) InCarrier = null; bubble?.RemoveFromHierarchy(); }

        /// <summary>Chamado por quem guarda o estado (StreetCat.CurrentState, HouseCat): entrou ou saiu da caixa.</summary>
        internal void SetBoxed(bool on)
        {
            if (on) InCarrier = this;
            else if (Boxed) InCarrier = null;
            if (Poser == null) return;   // teste sem modelo
            foreach (var s in GetComponentsInChildren<HairSpring>()) s.enabled = !on;   // la dentro nao sobra lugar pra balancar: vale a pose
            Poser.quiet = on || Engaged;
            Pose(on ? 10 : -1);
        }

        public void EnterBox() { if (Street != null) Street.BoxIn(); else House.Boxed = true; }
        public void ExitBox() { if (Street != null) Street.BoxOut(); else House.Boxed = false; }

        // ---- gestos -------------------------------------------------------------------------------------
        bool faceIzzy;
        public void FaceIzzy(bool on) => faceIzzy = on;
        public void Pose(int p) { if (Poser != null) Poser.poseOverride = p; }
        public event Action<string> AnimEvent { add { if (Poser != null) Poser.Event += value; } remove { if (Poser != null) Poser.Event -= value; } }

        void Update()
        {
            if (!faceIzzy || Player == null) return;
            var to = Player.transform.position - transform.position;
            Body.LookAt(Player.transform.position + Vector3.up * 0.9f);
            Body.Face(to, 150f);
        }

        /// <summary>Pelo por onde a mao passa: entre as orelhas (k = 0) ate a nuca (k = 1), e pra que lado ele aponta.</summary>
        public (Vector3 at, Vector3 normal) PetPoint(float k) => Body.Fur(Mathf.Lerp(5f, -45f, k));

        public void Offer(float trust, string text) { if (Street != null) Street.Offer(trust, text); else Say(text); }

        public void Say(string text, float seconds = 2f)
        {
            if (Street != null) { Street.Say(text, seconds); return; }
            bubbleUntil = Time.time + seconds;
            bubble ??= Ui.El("tag away", Ui.Layer("world"));
            bubble.Clear();
            Ui.Text(text, "bubble", bubble);
        }

        VisualElement bubble;   // gato de casa nao tem etiqueta propria
        float bubbleUntil;
        void LateUpdate()
        {
            if (bubble == null) return;
            if (Time.time < bubbleUntil) Ui.Place(bubble, transform.position + Vector3.up * 0.9f); else Ui.Fade(bubble, false);
        }

        /// <summary>Coracoes (ou gotas, brilhos) pequenos subindo do gato.</summary>
        public void Hearts(int n, string icon = "favorite", string tint = "icon--terracotta")
        {
            for (int i = 0; i < n; i++)
            {
                var h = Ui.El("tag", Ui.Layer("world"));
                Ui.Icon(icon, tint, h);
                float born = Time.time + i * 0.35f, side = (i % 2 == 0 ? 1f : -1f) * 0.12f;
                h.style.opacity = 0f; h.style.transitionDuration = new System.Collections.Generic.List<TimeValue> { new(0f) };   // ja anima quadro a quadro
                var cat = transform;
                h.schedule.Execute(() =>
                {
                    float t = (Time.time - born) / 1.1f;
                    if (t >= 1f || cat == null) { h.RemoveFromHierarchy(); return; }
                    if (t < 0f) return;
                    if (Ui.Place(h, cat.position + Vector3.up * (0.5f + 0.35f * Ease.Out(t)) + Camera.main.transform.right * side)) h.style.opacity = Mathf.Sin(t * Mathf.PI);
                }).Every(16).Until(() => h.parent == null);
            }
        }

        // ---- movimento curto, em linha reta (chegar no pote, entrar na caixa) ------------------------------
        public IEnumerator Glide(Vector3 to, float speed, float stopAt = 0.03f, float maxTime = 5f, Func<Vector3, float> height = null)
        {
            Pose(-1);
            for (float t = 0f; t < maxTime; t += Time.deltaTime)
            {
                var d = to - transform.position; d.y = 0f;
                if (d.magnitude <= stopAt) yield break;
                float off = Body.Face(d);
                float v = speed * Mathf.Clamp(d.magnitude * 5f, 0.35f, 1f) * Mathf.InverseLerp(70f, 20f, off);
                var p = transform.position + Vector3.ClampMagnitude(d, v * Time.deltaTime);
                if (height != null) p.y = height(p);
                transform.position = p;
                yield return null;
            }
        }

        /// <summary>Pulo em parabola ate um ponto livre.</summary>
        public IEnumerator Hop(Vector3 land)
        {
            var from = transform.position;
            float total = Perch.Flight(from, land);
            Body.Halt();
            Body.airborne = true;
            if (Poser != null) { Poser.Pace = 0.38f / total; Poser.PlayAction(4); }
            for (float t = 0f; t < total; t += Time.deltaTime) { transform.position = Perch.Arc(from, land, t, out _); yield return null; }
            transform.position = land;
            Body.airborne = false;
            Sound.Play("salto", 0.76f, this);
            if (Poser != null) Poser.Pace = 1f;
        }

        public IEnumerator WalkInto(Carrier box)
        {
            Body.airborne = true;   // a altura e do piso da caixa, nao do chao
            yield return Glide(box.Entry, 0.6f, 0.05f, 4f, box.FloorAt);
            yield return Glide(box.seat.position + box.seat.forward * 0.11f, 0.42f, 0.02f, 4f, box.FloorAt);   // focinho antes do fundo
            Pose(10);
            Sound.Play("acomoda", 0.76f, this);
            for (float t = 0f; t < 1.6f && Body.Face(box.seat.forward, 230f) > 3f; t += Time.deltaTime)
            {
                transform.position = Vector3.MoveTowards(transform.position, box.seat.position, 0.13f * Time.deltaTime);
                yield return null;
            }
        }

        public IEnumerator StepOut(Carrier box, Vector3 spot)
        {
            Body.airborne = true;
            yield return Glide(spot, 0.6f, 0.05f, 4f, box.FloorAt);
            Body.airborne = false;
        }

        // ---- o que o gato faz sozinho depois que a Izzy ja fez a parte dela -------------------------------
        Coroutine session;
        void Begin(IEnumerator body) { if (session != null) StopCoroutine(session); session = StartCoroutine(Session(body)); }
        IEnumerator Session(IEnumerator body) { yield return body; session = null; Disengage(); }

        public bool Ate { get; private set; }
        GameObject meal;

        public void StartMeal(GameObject bowl, Item food) { Ate = false; meal = bowl; Begin(Meal(bowl, food)); }

        IEnumerator Meal(GameObject bowl, Item food)
        {
            faceIzzy = false;
            var at = bowl.transform.position;
            Body.LookAt(at);
            yield return new WaitForSeconds(Trusts(70f) ? 0.2f : 0.9f);   // desconfiado pensa antes
            var side = transform.position - at; side.y = 0f;
            yield return Glide(at + side.normalized * 0.44f, Trusts(70f) ? 0.55f : 0.3f);
            for (float t = 0f; t < 0.8f && Body.Face(at - transform.position) > 5f; t += Time.deltaTime) yield return null;
            Pose(7);
            Sound.Play("fareja", 0.66f, this);
            yield return Until("cheirou", 1.9f);
            Pose(8);
            yield return Until("mordida", 1.2f);
            Ate = true;
            Sound.Play(food.id == "sache" ? "mastiga_umido" : "mastiga_seco", 0.95f, this);
            Offer(food.trust, $"*come {food.name.ToLower()}*");
            Hearts(2);
            var stuff = bowl.transform.childCount > 0 ? bowl.transform.GetChild(bowl.transform.childCount - 1) : null;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                if (stuff != null) stuff.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.45f, 0.3f, 0.45f), t / 3.4f);
                yield return null;
            }
            Pose(-1);
            Voice("trinado", 0.6f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { bowl.transform.localScale = Vector3.one * (1f - t / 0.35f); yield return null; }
            if (food.id == "catnip") yield return Frolic();
        }

        // Catnip: deita, rola de costas duas vezes e fica ronronando.
        IEnumerator Frolic()
        {
            Pose(2);
            Say("*rola de alegria*", 3f);
            Purr(9f);
            yield return new WaitForSeconds(0.7f);
            for (int k = 0; k < 2 && Poser != null; k++)
            {
                Poser.PlayAction(5);
                Hearts(2);
                yield return new WaitForSeconds(0.4f);   // o clipe entra
                while (Poser.Busy) yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            Pose(-1);
        }

        bool heard;
        IEnumerator Until(string e, float max)
        {
            heard = false;
            void Hear(string s) { if (s == e) heard = true; }
            AnimEvent += Hear;
            for (float t = 0f; t < max && !heard; t += Time.deltaTime) yield return null;   // sem o evento, segue pelo tempo
            AnimEvent -= Hear;
        }

        ToyItem toy;
        void DropToy() { if (toy != null) toy.Drop(); toy = null; }

        public void StartChase(ToyItem t, Inventory inv) { Begin(Chase(t, inv)); }

        IEnumerator Chase(ToyItem thrown, Inventory inv)
        {
            faceIzzy = false;
            var def = thrown.item.toy;
            // acompanha com a cabeca, depois corre
            for (float t = 0f; t < 0.4f && thrown != null; t += Time.deltaTime) { Body.LookAt(thrown.transform.position); Body.Face(thrown.transform.position - transform.position, 240f); yield return null; }
            Pose(-1);
            float best = float.MaxValue, stuck = 0f;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (thrown == null) yield break;
                var to = thrown.transform.position - transform.position;
                float high = to.y; to.y = 0f;
                if (to.magnitude < 0.95f && thrown.Settled && Mathf.Abs(high) < 0.4f) break;
                if (to.magnitude < best - 0.05f) { best = to.magnitude; stuck = 0f; } else stuck += Time.deltaTime;
                if (stuck > 2.2f || t > 9f || Far) { yield return GiveUp(thrown); yield break; }
                Body.Walk(thrown.Ground, def.chaseSpeed, 0.75f);
                Body.LookAt(thrown.transform.position);
                yield return null;
            }
            Body.Halt();
            // encolhe e cai com as patas em cima dele
            Pose(5);
            for (float t = 0f; t < 0.35f && thrown != null; t += Time.deltaTime) { Body.Face(thrown.transform.position - transform.position, 260f); Body.LookAt(thrown.transform.position); yield return null; }
            if (thrown == null) yield break;
            Pose(9);
            var gap = thrown.Ground - transform.position; gap.y = 0f;
            if (gap.magnitude > 0.5f)
            {
                var land = transform.position + gap.normalized * (gap.magnitude - 0.3f);
                if (CatBody.Free(land)) yield return Hop(land);
                if (thrown == null) yield break;
            }
            toy = thrown;
            toy.Catch(this);
            Sound.Play("patada", 0.76f, this);
            inv.Played(this, thrown.item);
            Hearts(2);
            void Tap(string e) { if (e.StartsWith("patada") && toy != null) toy.Nudge(e.EndsWith("E") ? -1f : 1f); }
            AnimEvent += Tap;
            for (float t = 0f; t < def.seconds && toy != null && !Far; t += Time.deltaTime) { Body.LookAt(toy.transform.position); yield return null; }
            AnimEvent -= Tap;
            if (toy == null) yield break;
            if (def.kind == PlayKind.Buscar && !Far)
            {
                Pose(3);
                yield return new WaitForSeconds(0.3f);
                if (toy == null) yield break;
                toy.Carry(this);
                Pose(-1);
                for (float t = 0f; t < 10f && toy != null && !Far && !Body.Walk(Player.transform.position, 1.2f, 1.05f); t += Time.deltaTime) yield return null;
                while (!Body.Coast(1.2f)) yield return null;
                Pose(3);   // abaixa pra soltar
                yield return new WaitForSeconds(0.35f);
            }
            DropToy();
            Pose(1);
            faceIzzy = !Far;
            yield return new WaitForSeconds(1.6f);
        }

        bool Far => Player == null || Vector3.Distance(Player.transform.position, transform.position) > 14f;

        IEnumerator GiveUp(ToyItem t)
        {
            Body.Halt();
            Pose(1);
            Say("*não alcança*", 2.5f);
            Voice();
            if (t != null) t.Hint();
            yield return new WaitForSeconds(1.4f);
        }

        // Varinha: persegue a ponta que a Izzy mexe; cada patada conta. Roda dentro da acao da Izzy.
        public int Taps { get; private set; }
        public IEnumerator ChaseLure(Transform lure, Toy def)
        {
            faceIzzy = false;
            Taps = 0;
            void Tap(string e) { if (e.StartsWith("patada") && Flat(lure.position) < 0.62f) { Taps++; Sound.Play("pena", 0.66f, this); } }
            AnimEvent += Tap;
            bool near = false;
            try
            {
                while (lure != null)
                {
                    float d = Flat(lure.position);
                    near = near ? d < 0.68f : d < 0.5f;
                    Body.LookAt(lure.position);
                    if (near) { Pose(9); Body.Face(lure.position - transform.position, 240f); }
                    else { Pose(d < 1f ? 3 : -1); Body.Walk(new Vector3(lure.position.x, transform.position.y, lure.position.z), d < 1f ? 0.4f : def.chaseSpeed, 0.42f); }
                    yield return null;
                }
            }
            finally { AnimEvent -= Tap; }
        }

        float Flat(Vector3 p) { p -= transform.position; p.y = 0f; return p.magnitude; }

        // ---- faixa do curativo --------------------------------------------------------------------------
        GameObject bandage;
        public Transform HurtPaw => Body.FrontLeg;
        public void Bandage()
        {
            if (bandage != null || HurtPaw == null) return;
            bandage = Props.Spawn("Faixa", HurtPaw);
            if (bandage == null) return;
            var paw = HurtPaw.childCount > 0 ? HurtPaw.GetChild(0).position : HurtPaw.position - Vector3.up * 0.05f;
            bandage.transform.SetPositionAndRotation(Vector3.Lerp(HurtPaw.position, paw, 0.72f), Quaternion.FromToRotation(Vector3.up, HurtPaw.position - paw) * transform.rotation);
        }
    }
}
