using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Celular + app Whiskbook (GDD §8.1 passo 5, §8.2 regra 3, §15.1). Q / Y abre e fecha.
    // Feed com pedidos de donos; postar uma foto do album: o dono so reconhece o proprio gato
    // em foto boa (nota >= PhotoMode.GoodPhoto). Reconhecido = pronto pra Entregar (proximo passo).
    // shortcut: UI em OnGUI clicavel por mouse/toque, sem navegacao por gamepad; vira UI Toolkit quando a arte do celular existir.
    public class Whiskbook : MonoBehaviour
    {
        public enum RequestState { Open, Recognized, Delivered }

        public class Request
        {
            public string owner, catName, text;
            public RequestState state;
        }

        public class Post { public string author, text; public Texture2D image; }

        public float replyDelay = 3f;

        public readonly List<Request> Requests = new List<Request>
        {
            new Request { owner = "Dona Cida", catName = "Mel", text = "Alguem viu a Mel? Gata laranja, mansinha, sumiu perto da rua das casas. To desesperada :(" },
        };
        public readonly List<Post> Feed = new List<Post>();
        public bool Open { get; private set; }
        // shortcut: dinheiro mora aqui ate existir PlayerState (GDD §16.5).
        public int Money { get; set; }

        public Request Find(string catName) => Requests.Find(r => r.catName == catName);

        public void AddPost(string author, string text)
        {
            Feed.Add(new Post { author = author, text = text });
            Notify($"{author}: {text}");
        }

        Izzy izzy;
        Vector2 scroll;
        string notice;
        float noticeUntil;
        readonly HashSet<Texture2D> published = new HashSet<Texture2D>();
        readonly List<(float at, Request req, string reply, bool recognized)> pending = new List<(float, Request, string, bool)>();

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            foreach (var r in Requests) Feed.Add(new Post { author = r.owner, text = r.text });
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var photo = GetComponent<PhotoMode>();
            bool toggle = (kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            var care = GetComponent<CareMenu>();
            if (toggle && (photo == null || !photo.Active) && (care == null || !care.IsOpen)) SetOpen(!Open);
            if (Open && kb != null && kb.escapeKey.wasPressedThisFrame) SetOpen(false);

            // Resposta do dono chega depois de um tempo, como notificacao (GDD §7.1 feedback 2).
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].at) continue;
                var (_, req, reply, recognized) = pending[i];
                pending.RemoveAt(i);
                if (recognized && req.state == RequestState.Open) req.state = RequestState.Recognized;
                AddPost(req.owner, reply);
                Debug.Log($"[Whiskbook] {req.owner} -> {req.state}: {reply}");
            }
        }

        public void SetOpen(bool on)
        {
            Open = on;
            izzy.Frozen = on;
        }

        public void Publish(PhotoMode.Photo photo)
        {
            // Mesma foto duas vezes nao gera pedido/resposta duplicada.
            if (!published.Add(photo.image)) { Notify("Essa foto ja foi publicada"); return; }
            Feed.Add(new Post { author = "Izzy", text = photo.catName != null ? "Achei esse gatinho na rua. E de alguem?" : "Olha que foto :)", image = photo.image });
            Notify("Foto publicada no Whiskbook");

            foreach (var req in Requests)
            {
                if (req.state != RequestState.Open || photo.catName != req.catName) continue;
                // Gato sujo/ferido na foto: dona nao tem certeza (GDD §8.1: Tratar vem antes de Fotografar).
                bool good = photo.score >= PhotoMode.GoodPhoto && photo.catHealthy;
                string reply = photo.score >= PhotoMode.GoodPhoto && !photo.catHealthy
                    ? $"Parece a {req.catName}... mas ela ta tao judiada que nem tenho certeza. Cuida dela e manda outra foto?"
                    : good
                    ? $"E a {req.catName}!!! Meu Deus, obrigada! Voce pode trazer ela aqui em casa? Te pago o que precisar."
                    : $"Parece a {req.catName}, mas nao da pra ver direito... consegue uma foto melhor?";
                pending.Add((Time.time + replyDelay, req, reply, good));
            }
        }

        public void Notify(string text) { notice = text; noticeUntil = Time.time + 4f; }

        void OnGUI()
        {
            if (Time.time < noticeUntil)
            {
                var r = new Rect(Screen.width / 2f - 260f, Screen.height - 70f, 520f, 44f);
                GUI.color = new Color(0.24f, 0.21f, 0.25f, 0.9f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 12f, r.y + 4f, r.width - 24f, r.height - 8f), notice, new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleLeft });
            }

            if (!Open) return;

            // Celular em pe no lado direito da tela.
            float h = Screen.height * 0.9f, w = h * 0.5f;
            var phone = new Rect(Screen.width - w - 30f, (Screen.height - h) / 2f, w, h);
            GUI.color = new Color(0.24f, 0.21f, 0.25f);
            GUI.DrawTexture(new Rect(phone.x - 8f, phone.y - 8f, phone.width + 16f, phone.height + 16f), Texture2D.whiteTexture);
            GUI.color = new Color(0.98f, 0.96f, 0.92f);
            GUI.DrawTexture(phone, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var dark = new GUIStyle(GUI.skin.label) { wordWrap = true, normal = { textColor = new Color(0.2f, 0.18f, 0.22f) } };
            var title = new GUIStyle(dark) { fontStyle = FontStyle.Bold, fontSize = 18 };
            GUILayout.BeginArea(new Rect(phone.x + 10f, phone.y + 10f, phone.width - 20f, phone.height - 20f));
            GUILayout.Label($"Whiskbook        R$ {Money}", title);
            // Largura fixa + so rolagem vertical: sem isso o texto nao quebra linha e sobra barra horizontal.
            float innerW = phone.width - 44f;
            var fit = GUILayout.Width(innerW);
            scroll = GUILayout.BeginScrollView(scroll, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);

            GUILayout.Label("Pedidos", new GUIStyle(dark) { fontStyle = FontStyle.Bold });
            foreach (var req in Requests)
                GUILayout.Label($"{req.owner} procura {req.catName}: {(req.state == RequestState.Open ? "aberto" : req.state == RequestState.Recognized ? "reconheceu! levar o gato" : "entregue")}", dark, fit);

            GUILayout.Space(8f);
            GUILayout.Label("Feed", new GUIStyle(dark) { fontStyle = FontStyle.Bold });
            for (int i = Feed.Count - 1; i >= 0; i--)
            {
                var p = Feed[i];
                GUILayout.Label($"<b>{p.author}</b>: {p.text}", new GUIStyle(dark) { richText = true }, fit);
                if (p.image != null) GUI.DrawTexture(GUILayoutUtility.GetRect(innerW, innerW * 9f / 16f, fit), p.image, ScaleMode.ScaleToFit);
                GUILayout.Space(6f);
            }

            GUILayout.Space(8f);
            GUILayout.Label("Suas fotos (clique pra publicar)", new GUIStyle(dark) { fontStyle = FontStyle.Bold });
            if (PhotoMode.Album.Count == 0) GUILayout.Label("Nenhuma foto ainda. Aperte F na rua pra fotografar.", dark, fit);
            for (int i = PhotoMode.Album.Count - 1; i >= 0; i--)
            {
                var ph = PhotoMode.Album[i];
                string caption = ph.catName != null ? $"{ph.catName}, nota {ph.score}" : "sem gato";
                // Miniatura 16:9 a esquerda, legenda a direita; o retangulo inteiro e' o botao.
                var row = GUILayoutUtility.GetRect(innerW, innerW * 0.3f, fit);
                if (GUI.Button(row, GUIContent.none)) Publish(ph);
                GUI.DrawTexture(new Rect(row.x + 4f, row.y + 4f, (row.height - 8f) * 16f / 9f, row.height - 8f), ph.image, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(row.x + (row.height - 8f) * 16f / 9f + 12f, row.y, row.width, row.height), caption, new GUIStyle(dark) { alignment = TextAnchor.MiddleLeft });
            }

            GUILayout.EndScrollView();
            GUILayout.Label("[Q] fechar", dark);
            GUILayout.EndArea();
        }
    }
}
