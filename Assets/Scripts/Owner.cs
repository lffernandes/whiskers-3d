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

        void Update()
        {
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
            izzy.GetComponent<Inventory>().Money += reward;
            phone.AddPost(ownerName, $"A {catName} voltou pra casa! Obrigada, Izzy. Mandei R$ {reward} pra voce.");
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Grow();
            Debug.Log($"[Owner] {catName} entregue para {ownerName} (+{reward}).");
        }

        float FlatDist(Vector3 p) { p.y = transform.position.y; return Vector3.Distance(p, transform.position); }

        // Missao no HUD (abaixo do relogio) + marcador na casa da dona, preso na borda quando fora da tela.
        VisualElement mission, marker;
        Label missionTitle, missionStep, markerText;

        void LateUpdate()
        {
            if (mission == null)
            {
                mission = Ui.El("card mission", Ui.Corner("hud-tl"));
                Ui.Icon("flag", "", mission);
                var col = Ui.El("grow", mission);
                missionTitle = Ui.Text("", "strong", col);
                missionStep = Ui.Text("", "caption", col);
                marker = Ui.El("tag", Ui.Layer("world"));
                var chip = Ui.El("chip marker", marker);
                Ui.Icon("home", "", chip);
                markerText = Ui.Text("", "", chip);
            }
            bool on = MissionActive && izzy != null && !izzy.Frozen && Camera.main != null;
            Ui.Show(mission, on);
            Ui.Show(marker, on);
            if (!on) return;

            bool carrying = cat != null && cat.CurrentState == StreetCat.State.Captured;
            float dist = FlatDist(izzy.transform.position);
            missionTitle.text = $"Levar a {catName} até a {ownerName}";
            missionStep.text = Asleep ? $"A {ownerName} está dormindo. Entregue de manhã ou à tarde."
                             : carrying ? $"Leve a {catName} até a casa marcada ({dist:F0} m)"
                             : $"Ponha a {catName} na caixa: agache perto (Ctrl) e aperte E";

            var cam = Camera.main;
            var panelSize = Ui.Root.layout.size;
            Vector3 world = transform.position + Vector3.up * 2.6f;
            bool behind = cam.WorldToViewportPoint(world).z < 0f;
            Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(marker.panel, world, cam);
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
            markerText.text = (offscreen ? $"{ownerName} · {dist:F0} m" : ownerName) + (Asleep ? " (zzz)" : "");
        }
    }
}
