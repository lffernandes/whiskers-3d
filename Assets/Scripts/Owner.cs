using UnityEngine;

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
            var body = transform.Find("Body");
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
            phone.Money += reward;
            phone.AddPost(ownerName, $"A {catName} voltou pra casa! Obrigada, Izzy. Mandei R$ {reward} pra voce.");
            Debug.Log($"[Owner] {catName} entregue para {ownerName} (+{reward}).");
        }

        float FlatDist(Vector3 p) { p.y = transform.position.y; return Vector3.Distance(p, transform.position); }

        void OnGUI()
        {
            if (!MissionActive || izzy == null || izzy.Frozen) return;
            var cam = Camera.main;
            if (cam == null) return;

            // Objetivo (canto superior esquerdo) com o passo atual.
            bool carrying = cat != null && cat.CurrentState == StreetCat.State.Captured;
            float dist = FlatDist(izzy.transform.position);
            string step = Asleep ? $"A {ownerName} esta dormindo. Entregue de manha ou a tarde."
                        : carrying ? $"Leve a {catName} ate a casa marcada ({dist:F0} m)"
                        : $"Pegue a {catName} no colo: agache perto (Ctrl) e aperte E";
            // Abaixo do HUD do tempo (GameTime ocupa o topo esquerdo).
            var box = new Rect(16f, 72f, 380f, 56f);
            GUI.color = new Color(0.24f, 0.21f, 0.25f, 0.85f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 10f, box.y + 6f, box.width - 20f, 22f), $"<b>Missao: levar a {catName} ate a {ownerName}</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUI.Label(new Rect(box.x + 10f, box.y + 28f, box.width - 20f, 22f), step);

            // Marcador: sobre a dona quando visivel, preso na borda quando fora da tela.
            Vector3 s = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.4f);
            bool behind = s.z < 0f;
            if (behind) s = -s;
            Vector2 p = new Vector2(s.x, Screen.height - s.y);
            const float m = 40f;
            bool offscreen = behind || p.x < m || p.x > Screen.width - m || p.y < m || p.y > Screen.height - m;
            if (offscreen)
            {
                Vector2 c = new Vector2(Screen.width, Screen.height) / 2f, d = (p - c).normalized;
                float k = Mathf.Min((Screen.width / 2f - m) / Mathf.Max(Mathf.Abs(d.x), 0.001f), (Screen.height / 2f - m) / Mathf.Max(Mathf.Abs(d.y), 0.001f));
                p = c + d * k;
            }
            // Etiqueta tem 180x28: mantem ela inteira dentro da tela.
            p.x = Mathf.Clamp(p.x, 94f, Screen.width - 94f);
            p.y = Mathf.Clamp(p.y, 18f, Screen.height - 18f);
            var tag = new Rect(p.x - 90f, p.y - 14f, 180f, 28f);
            GUI.color = new Color(0.95f, 0.78f, 0.3f, 0.95f);
            GUI.DrawTexture(tag, Texture2D.whiteTexture);
            GUI.color = new Color(0.24f, 0.21f, 0.25f);
            GUI.Label(tag, (offscreen ? $"{ownerName} {dist:F0} m" : ownerName) + (Asleep ? " (zzz)" : ""), new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.24f, 0.21f, 0.25f) } });
            GUI.color = Color.white;
        }
    }
}
