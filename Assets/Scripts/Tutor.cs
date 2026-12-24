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
        GameObject beacon;
        Transform body;

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>();
            phone = izzy != null ? izzy.GetComponent<Whiskbook>() : null;
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) if (Req != null && c.id == Req.catId) cat = c;
            var b = transform.Find("Farol");
            beacon = b != null ? b.gameObject : null;
        }

        Whiskbook.Request Req => phone != null ? phone.Find(catName) : null;
        bool Carrying => cat != null && StreetCat.Carried() == cat;
        bool MissionActive => Whiskbook.Active(Req);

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
            if (beacon != null) beacon.SetActive(MissionActive && !Asleep);
            if (body == null) body = transform.Find("Body");
            if (body != null && body.gameObject.activeSelf == Asleep) body.gameObject.SetActive(!Asleep);
        }

        void Deliver()
        {
            Req.state = Whiskbook.RequestState.Delivered;
            cat.HandOver(transform);
            izzy.Play("Interact");
            var hands = izzy.GetComponentInChildren<IzzyHands>();
            if (hands != null) { hands.LookAt(null); hands.Wave(transform, 0.9f, 1.9f); }
            izzy.GetComponent<Inventory>().Money += reward;
            phone.AddPost(tutorName, $"A {catName} voltou pra casa! Obrigada, Izzy. Mandei R$ {reward} pra você.");
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Grow();
            FindAnyObjectByType<SaveGame>()?.Save();   // gato, dinheiro e missao no mesmo arquivo: fechar o jogo agora nao perde nem repete a entrega
            Debug.Log($"[Tutor] {catName} entregue para {tutorName} (+{reward}).");
        }

        float FlatDist(Vector3 p) { p.y = transform.position.y; return Vector3.Distance(p, transform.position); }

        // Marcador na casa da tutora, preso na borda quando fora da tela.
        VisualElement marker;
        Label markerText;
        int shownMeters = -1; bool shownOff, shownSleep;

        void LateUpdate()
        {
            if (marker == null)
            {
                prompt = new Ui.Prompt();
                marker = Ui.El("tag away", Ui.Layer("world"));
                var chip = Ui.El("chip marker", marker);
                Ui.Icon("home", "", chip);
                markerText = Ui.Text("", "", chip);
            }
            if (CanTalk) prompt.Set(transform.position + Vector3.up * 2f, CanDeliver ? "home" : "chat_bubble", CanDeliver ? $"Entregar a {catName}" : "Conversar"); else prompt.Hide();
            bool on = MissionActive && izzy != null && !izzy.Frozen && Camera.main != null;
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
