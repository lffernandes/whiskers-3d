using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Dono de um pedido do Whiskbook (GDD §8.1 passo 6, Entregar). Quando o pedido vira Recognized:
    // objetivo na tela + farol sobre a casa + seta na borda; Izzy chega com o gato no colo -> entrega.
    // Diverge do GDD §1.2 (la o dono busca na casa da Izzy): aqui a Izzy leva, pedido do autor em 17/12.
    public class Owner : MonoBehaviour
    {
        public string ownerName = "Dona Cida";
        public string catName = "Mel";
        public float deliverRadius = 2.5f;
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
            foreach (var c in FindObjectsByType<StreetCat>()) if (c.catName == catName) cat = c;
            var b = transform.Find("Farol");
            beacon = b != null ? b.gameObject : null;
        }

        Whiskbook.Request Req => phone != null ? phone.Find(catName) : null;
        bool MissionActive => Req != null && Req.state == Whiskbook.RequestState.Recognized;

        // A dona dorme a noite (GDD §1.5: locais e pessoas com horario): some da porta e nao recebe.
        bool Asleep => GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite;

        /// <summary>O que falta fazer por esta pessoa (HUD e diario). Nulo = nada pendente.</summary>
        public (string title, string step)? Goal
        {
            get
            {
                if (Req == null || Req.state == Whiskbook.RequestState.Delivered) return null;
                if (!MissionActive) return ($"Encontrar a {catName}", $"{ownerName} está procurando a {catName}. {Req.text}");
                bool carrying = cat != null && cat.CurrentState == StreetCat.State.Captured;
                return ($"Levar a {catName} até a {ownerName}",
                    Asleep ? $"A {ownerName} está dormindo. Dá para entregar de manhã ou à tarde."
                    : carrying ? $"A casa dela está marcada no caminho."
                    : Controls.Fill($"Coloque a {catName} na caixa: agache por perto com {{Crouch}} para ganhar confiança."));
            }
        }

        // Conversar na porta de casa. shortcut: falas no codigo; virar dados quando houver mais de um morador com conversa.
        Ui.Prompt prompt;
        bool CanTalk => izzy != null && Req != null && !Asleep && !izzy.Busy && FlatDist(izzy.transform.position) <= 2.2f && InteractionWheel.Target == null;

        Dialogue.Beat[] Lines()
        {
            Dialogue.Beat Say(string t) => new(ownerName, t);
            if (Req.state == Whiskbook.RequestState.Delivered) return new[] { Say($"A {catName} está ótima aqui em casa. Obrigada, Izzy!") };
            if (Req.state == Whiskbook.RequestState.Recognized) return new[] { Say($"É a {catName} na sua foto, tenho certeza!"), Say("Você pode trazer ela aqui em casa? Te pago o que precisar.") };
            return new[] { Say($"Izzy, você viu a {catName} por aí? Ela sumiu e eu estou desesperada.")
                .Ask("Como ela é?", Say("Laranja, mansinha. Sumiu perto da rua das casas."), Say("Se achar, publica uma foto boa no Whiskbook. Eu reconheço na hora."))
                .Ask("Vou ficar de olho.", Say("Obrigada! Se achar, publica uma foto boa no Whiskbook.")) };
        }

        void Update()
        {
            if (CanTalk && izzy.UseInteract()) izzy.GetComponent<Dialogue>().Play(transform, Lines());
            if (beacon != null) beacon.SetActive(MissionActive && !Asleep);
            if (body == null) body = transform.Find("Body");
            if (body != null && body.gameObject.activeSelf == Asleep) body.gameObject.SetActive(!Asleep);
            if (!MissionActive || Asleep || cat == null || cat.CurrentState != StreetCat.State.Captured) return;

            if (FlatDist(izzy.transform.position) <= deliverRadius && FlatDist(cat.transform.position) <= deliverRadius + 1.5f)
                Deliver();
        }

        public void Deliver()
        {
            Req.state = Whiskbook.RequestState.Delivered;
            cat.HandOver(transform);
            izzy.Play("Interact");
            var hands = izzy.GetComponentInChildren<IzzyHands>();
            if (hands != null) { hands.LookAt(null); hands.Wave(transform, 0.9f, 1.9f); }
            izzy.GetComponent<Inventory>().Money += reward;
            phone.AddPost(ownerName, $"A {catName} voltou pra casa! Obrigada, Izzy. Mandei R$ {reward} pra voce.");
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Grow();
            Debug.Log($"[Owner] {catName} entregue para {ownerName} (+{reward}).");
        }

        float FlatDist(Vector3 p) { p.y = transform.position.y; return Vector3.Distance(p, transform.position); }

        // Missao no HUD (abaixo do relogio) + marcador na casa da dona, preso na borda quando fora da tela.
        VisualElement mission, marker;
        Label missionTitle, missionStep, markerText;
        (string, string) shownGoal;
        float stepUntil;
        int shownMeters = -1; bool shownOff, shownSleep;

        void LateUpdate()
        {
            if (mission == null)
            {
                mission = Ui.El("card mission", Ui.Corner("hud-tl"));
                Ui.Icon("flag", "", mission);
                var col = Ui.El("grow", mission);
                missionTitle = Ui.Text("", "strong", col);
                missionStep = Ui.Text("", "caption", col);
                prompt = new Ui.Prompt();
                marker = Ui.El("tag", Ui.Layer("world"));
                var chip = Ui.El("chip marker", marker);
                Ui.Icon("home", "", chip);
                markerText = Ui.Text("", "", chip);
            }
            if (CanTalk) prompt.Set(transform.position + Vector3.up * 2f, "chat_bubble", "Conversar"); else prompt.Hide();
            bool on = MissionActive && izzy != null && !izzy.Frozen && Camera.main != null;
            Ui.Show(mission, on);
            Ui.Show(marker, on);
            if (!on) return;

            float dist = FlatDist(izzy.transform.position);
            var goal = Goal.Value;
            if (goal != shownGoal)
            {
                shownGoal = goal;
                missionTitle.text = goal.title; missionStep.text = goal.step;
                stepUntil = Time.time + 9f;
            }
            Ui.Show(missionStep, Time.time < stepUntil);   // le uma vez; depois fica so o titulo (o resto esta no diario)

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
            markerText.text = (offscreen ? $"{ownerName} · {meters} m" : ownerName) + (Asleep ? " (dormindo)" : "");
        }
    }
}
