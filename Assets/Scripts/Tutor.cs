using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Tutor do gato de um pedido do Whiskbook (GDD §8.1 passo 6, Entregar). Foto reconhecida ou gato certo na caixa:
    // objetivo na tela + farol sobre a casa + seta na borda. A entrega e falar com ele levando o gato; a foto so adianta o aviso.
    // Diverge do GDD §1.2 (la o tutor busca na casa da Izzy): aqui a Izzy leva, pedido do autor em 17/12.
    [DefaultExecutionOrder(-5)]   // antes da roda do gato, que usa o mesmo E (como o Spot)
    public class Tutor : MonoBehaviour
    {
        public string tutorName = "Dona Cida";
        public string catName = "Mel";
        public int reward = 50;

        Whiskbook phone;
        Izzy izzy;
        StreetCat cat;
        YarnTrail trail;
        Transform body;

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>();
            phone = izzy != null ? izzy.GetComponent<Whiskbook>() : null;
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) if (Req != null && c.id == Req.catId) cat = c;
            trail = GetComponentInChildren<YarnTrail>();
        }

        Whiskbook.Request Req => phone != null ? phone.Find(catName) : null;
        bool Carrying => cat != null && StreetCat.Carried() == cat;
        bool MissionActive => Whiskbook.Active(Req);
        bool Guiding => MissionActive && Tracker.Instance != null && Tracker.Instance.Tracks(Req);   // a etiqueta e do pedido acompanhado; o fio vermelho e da casa

        // A tutora dorme a noite (GDD §1.5: locais e pessoas com horario): some da porta e nao recebe.
        bool Asleep => GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite;

        // Conversar na porta de casa. shortcut: falas no codigo; virar dados quando houver mais de um morador com conversa.
        Ui.Prompt prompt;
        // de noite so responde a quem chega com o gato dela: explica quando da pra entregar
        bool CanTalk => izzy != null && Req != null && (!Asleep || CanDeliver) && !izzy.Busy && FlatDist(izzy.transform.position) <= 2.2f && InteractionWheel.Target == null;

        bool CanDeliver => Carrying && Req != null && Req.state != Whiskbook.RequestState.Delivered;

        /// <summary>O E na porta: entrega o gato certo de dia; de noite explica; sem ele, conversa.</summary>
        public void Interact()
        {
            if (!CanDeliver) izzy.GetComponent<Dialogue>().Play(transform, Lines());
            else if (Asleep) Ui.Toast("bedtime", $"A {tutorName} está dormindo. As entregas voltam de manhã.");
            else if (!cat.Healthy) izzy.GetComponent<Dialogue>().Play(transform, new Dialogue.Beat(tutorName, $"É a {catName}! Mas olha como ela está: {cat.HealthLabel.Replace(" · ", ", ")}."), new Dialogue.Beat(tutorName, "Cuida dela primeiro, por favor? O pet shop dá banho e o veterinário trata. Depois você me traz ela."));
            else Deliver();
        }

        Dialogue.Beat[] Lines()
        {
            Dialogue.Beat Say(string t) => new(tutorName, t);
            if (Req.state == Whiskbook.RequestState.Delivered) return new[] { Say($"A {catName} está ótima aqui em casa. Obrigada, Izzy!") };
            if (StreetCat.Carried() != null) return new[] { Say($"Que gatinho lindo! Mas não é a {catName}.") };
            if (Req.state == Whiskbook.RequestState.Recognized) return new[] { Say($"É a {catName} na sua foto, tenho certeza!"), Say("Você pode trazer ela aqui em casa? Te pago o que precisar.") };
            return new[] { Say($"Izzy, você viu a {catName} por aí? Ela sumiu e eu estou desesperada.")
                .Ask("Como ela é?", Say("Laranja, mansinha. Sumiu perto da rua das casas."), Say("Se achar, traz ela aqui em casa. Se preferir, publica uma foto no Whiskbook que eu digo se é ela."))
                .Ask("Vou ficar de olho.", Say("Obrigada! Se achar, pode trazer ela aqui em casa.")) };
        }

        void Update()
        {
            if (CanTalk && izzy.UseInteract()) Interact();
            if (trail != null) trail.On = MissionActive && !Asleep;
            if (body == null) body = transform.Find("Body");
            if (body != null && body.gameObject.activeSelf == Asleep) body.gameObject.SetActive(!Asleep);
        }

        void Deliver()
        {
            // Tudo vale e e gravado agora; a cena so mostra. O valor e o aviso aparecem no fim dela (Hud e avisos esperam Interactions.Scene).
            Req.state = Whiskbook.RequestState.Delivered;
            cat.Promise();
            izzy.GetComponent<Inventory>().Money += reward;
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Grow();
            if (!izzy.GetComponent<Interactions>().Deliver(this, cat)) { cat.HandOver(); izzy.GetComponent<Inventory>().BoxOut(); }
            phone.AddPost(tutorName, $"A {catName} voltou pra casa! Obrigada, Izzy. Mandei R$ {reward} pra você.");
            SaveNow();   // gato, dinheiro e missao no mesmo arquivo: fechar o jogo agora nao perde nem repete a entrega
            Debug.Log($"[Tutor] {catName} entregue para {tutorName} (+{reward}).");
        }

        static void SaveNow() => FindAnyObjectByType<SaveGame>()?.Save();
        /// <summary>A cena acabou (ou foi pulada).</summary>
        internal void Welcomed() => SaveNow();

        // ---- gestos do reencontro: maos no peito, depois ajoelhada fazendo carinho na gata ----
        Animator anim; Dweller.Arm armL, armR; Transform chest;
        CatPartner hugged; float heart, heartGoal, petting;
        Light warm;

        bool Ready()
        {
            if (anim == null && (anim = GetComponentInChildren<Animator>()) != null && anim.isHuman)
            {
                Dweller.Arm Of(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) => new() { shoulder = anim.GetBoneTransform(a), elbow = anim.GetBoneTransform(b), hand = anim.GetBoneTransform(c) };
                armL = Of(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                armR = Of(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
            }
            return chest != null;
        }

        internal void HandsToChest(bool on) { if (Ready()) heartGoal = on ? 1f : 0f; }

        internal void Kneel(CatPartner cat)
        {
            if (!Ready()) return;
            hugged = cat;
            anim.CrossFadeInFixedTime("Carinho", 0.8f, 0);
            if (warm != null) return;
            warm = new GameObject("Calor da casa").AddComponent<Light>();
            warm.transform.SetParent(transform, false); warm.transform.localPosition = new Vector3(0.4f, 1.7f, 0.5f);
            warm.type = LightType.Point; warm.color = new Color(1f, 0.79f, 0.47f); warm.range = 4.5f; warm.intensity = 0f; warm.shadows = LightShadows.None;
        }

        internal void Rise()
        {
            heartGoal = 0f; 
            if (hugged != null) anim.CrossFadeInFixedTime("Parada", 0.7f, 0);
            hugged = null;
        }

        // Depois do Animator: os bracos vao por cima do clipe.
        void Gestures()
        {
            if (chest == null) return;
            float dt = Time.deltaTime;
            heart = Mathf.MoveTowards(heart, hugged != null ? 0f : heartGoal, dt / 0.3f);
            petting = Mathf.MoveTowards(petting, hugged != null ? 1f : 0f, dt / 0.6f);
            if (warm != null) { warm.intensity = Mathf.MoveTowards(warm.intensity, hugged != null ? 1.1f : 0f, dt / 1.5f); if (warm.intensity <= 0f && hugged == null) { Destroy(warm.gameObject); warm = null; } }
            var fwd = transform.forward; var side = transform.right;
            if (heart > 0f)
            {
                float k = Ease.InOut(heart);
                Dweller.Reach(armL, Vector3.Lerp(armL.hand.position, chest.position + fwd * 0.17f + Vector3.up * 0.02f - side * 0.03f, k), -side);
                Dweller.Reach(armR, Vector3.Lerp(armR.hand.position, chest.position + fwd * 0.19f - Vector3.up * 0.01f + side * 0.03f, k), side);
            }
            if (petting > 0f && hugged != null)
            {
                var (at, n) = hugged.PetPoint(0.5f - 0.5f * Mathf.Cos(Time.time * 2.8f));
                Dweller.Reach(armR, Vector3.Lerp(armR.hand.position, at + n * 0.05f - fwd * 0.06f, Ease.InOut(petting)), side);
            }
        }

        float FlatDist(Vector3 p) { p.y = transform.position.y; return Vector3.Distance(p, transform.position); }

        // Marcador na casa da tutora, preso na borda quando fora da tela.
        VisualElement marker;
        Label markerText;
        int shownMeters = -1; bool shownOff, shownSleep;

        void LateUpdate()
        {
            Gestures();
            if (marker == null)
            {
                prompt = new Ui.Prompt();
                marker = Ui.El("tag away", Ui.Layer("world"));
                var chip = Ui.El("chip marker", marker);
                Ui.Icon("home", "", chip);
                markerText = Ui.Text("", "", chip);
            }
            if (CanTalk) prompt.Set(transform.position + Vector3.up * 2f, CanDeliver ? "home" : "chat_bubble", CanDeliver ? $"Entregar a {catName}" : "Conversar"); else prompt.Hide();
            bool on = Guiding && izzy != null && !izzy.Frozen && Camera.main != null;
            Ui.Fade(marker, on);
            if (!on) return;

            float dist = FlatDist(izzy.transform.position);

            var cam = Camera.main;
            var panelSize = Ui.Root.layout.size;
            Vector3 world = transform.position + Vector3.up * 2.6f;
            bool behind = cam.WorldToViewportPoint(world).z < 0f;
            Vector2 p = Ui.ToPanel(world);
            if (behind) p = panelSize - p;
            const float mx = 130f, my = 70f;
            bool offscreen = behind || p.x < mx || p.x > panelSize.x - mx || p.y < my || p.y > panelSize.y - 20f;
            if (offscreen)
            {
                Vector2 c = panelSize / 2f, d = (p - c).normalized;
                float k = Mathf.Min((c.x - mx) / Mathf.Max(Mathf.Abs(d.x), 0.001f), (c.y - my) / Mathf.Max(Mathf.Abs(d.y), 0.001f));
                p = c + d * k;
            }
            marker.style.left = Mathf.Clamp(p.x, mx, panelSize.x - mx);
            marker.style.top = Mathf.Clamp(p.y, my, panelSize.y - 20f);
            int meters = Mathf.RoundToInt(dist);
            if (meters == shownMeters && offscreen == shownOff && Asleep == shownSleep) return;
            shownMeters = meters; shownOff = offscreen; shownSleep = Asleep;
            markerText.text = (offscreen ? $"{tutorName} · {meters} m" : tutorName) + (Asleep ? " (dormindo)" : "");
        }
    }
}
