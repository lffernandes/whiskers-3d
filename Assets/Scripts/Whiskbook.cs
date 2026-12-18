using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Celular + app Whiskbook (GDD §8.1 passo 5, §8.2 regra 3, §15.1). Q / Y abre e fecha.
    // Feed com pedidos de donos; postar uma foto do album: o dono so reconhece o proprio gato
    // em foto boa (nota >= PhotoMode.GoodPhoto). Reconhecido = pronto pra Entregar.
    // Tela inicial com apps: Whiskbook (feed), Pedidos, Fotos (publicar) e Mochila.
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
            new Request { owner = "Dona Cida", catName = "Mel", text = "Alguém viu a Mel? Gata laranja, mansinha, sumiu perto da rua das casas. Tô desesperada :(" },
        };
        public readonly List<Post> Feed = new List<Post>();
        public bool Open { get; private set; }
        public string App { get; private set; } = "home";

        public Request Find(string catName) => Requests.Find(r => r.catName == catName);

        public void AddPost(string author, string text)
        {
            Feed.Add(new Post { author = author, text = text });
            Notify($"{author}: {text}", "chat_bubble");
        }

        Izzy izzy;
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
            var inv = GetComponent<Inventory>();
            if (toggle && !ViewMode.Active && (photo == null || !photo.Active) && (care == null || !care.IsOpen) && (inv == null || !inv.IsOpen) && !Shop.AnyOpen) SetOpen(!Open);
            // Esc / B: volta pra tela inicial; na tela inicial, guarda o celular.
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (Open && back) { if (App != "home") Show("home"); else SetOpen(false); }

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
            if (phone == null) Build();
            phone.EnableInClassList("phone--in", on);
            if (on) Show("home");
            else Ui.Root.focusController?.focusedElement?.Blur();
        }

        public void Publish(PhotoMode.Photo photo)
        {
            // Mesma foto duas vezes nao gera pedido/resposta duplicada.
            if (!published.Add(photo.image)) { Notify("Essa foto já foi publicada", "photo_camera"); return; }
            Feed.Add(new Post { author = "Izzy", text = photo.catName != null ? "Achei esse gatinho na rua. É de alguém?" : "Olha que foto :)", image = photo.image });
            Notify("Foto publicada no Whiskbook", "photo_camera");

            foreach (var req in Requests)
            {
                if (req.state != RequestState.Open || photo.catName != req.catName) continue;
                // Gato sujo/ferido na foto: dona nao tem certeza (GDD §8.1: Tratar vem antes de Fotografar).
                bool good = photo.score >= PhotoMode.GoodPhoto && photo.catHealthy;
                string reply = photo.score >= PhotoMode.GoodPhoto && !photo.catHealthy
                    ? $"Parece a {req.catName}... mas ela tá tão judiada que nem tenho certeza. Cuida dela e manda outra foto?"
                    : good
                    ? $"É a {req.catName}!!! Meu Deus, obrigada! Você pode trazer ela aqui em casa? Te pago o que precisar."
                    : $"Parece a {req.catName}, mas não dá pra ver direito... consegue uma foto melhor?";
                pending.Add((Time.time + replyDelay, req, reply, good));
            }
        }

        public void Notify(string text, string icon = "notifications") => Ui.Toast(icon, text);

        // ---------- interface do celular ----------
        VisualElement phone, homeBtn;
        Label clock, title, money;
        ScrollView body;
        int seenFeed, shownFeed = -1, shownAlbum = -1;

        void Build()
        {
            phone = Ui.El("phone", Ui.Layer("phone"));
            var screen = Ui.El("phone__screen", phone);
            var status = Ui.El("phone__status", screen);
            clock = Ui.Text("", "grow", status);
            money = Ui.Text("", "", status);
            Ui.Icon("battery", "", status);
            var head = Ui.El("phone__head", screen);
            homeBtn = Ui.Btn("arrow_back", null, () => Show("home"), "btn--round", head);
            title = Ui.Text("", "title grow", head);
            Ui.Btn("close", null, () => SetOpen(false), "btn--round", head);
            body = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            body.AddToClassList("phone__body");
            screen.Add(body);
            Ui.El("phone__pill", Ui.El("phone__foot", screen));
        }

        void LateUpdate()
        {
            if (phone == null) Build();
            if (!Open) return;
            var gt = GameTime.Instance;
            clock.text = gt != null ? $"{GameTime.WeekDay(gt.Day)} · {gt.Day} · {GameTime.Name(gt.Current)}" : "";
            var wallet = GetComponent<Inventory>();
            money.text = $"R$ {(wallet != null ? wallet.Money : 0)}";
            // Post novo ou foto nova com o app aberto: redesenha a tela atual.
            if (shownFeed != Feed.Count || shownAlbum != PhotoMode.Album.Count) Show(App);
        }

        public void Show(string app)
        {
            App = app;
            if (app == "feed") seenFeed = Feed.Count;
            shownFeed = Feed.Count;
            shownAlbum = PhotoMode.Album.Count;
            Ui.Show(homeBtn, app != "home");
            body.Clear();
            Button focus = null;
            switch (app)
            {
                case "home":
                    title.text = "Celular";
                    var apps = Ui.El("apps", body);
                    int recognized = Requests.FindAll(r => r.state == RequestState.Recognized).Count;
                    focus = AppButton(apps, "forum", "Whiskbook", "app--rose", "feed", Feed.Count - seenFeed);
                    AppButton(apps, "task_alt", "Pedidos", "app--honey", "pedidos", recognized);
                    AppButton(apps, "photo_camera", "Fotos", "app--sky", "fotos", 0);
                    AppButton(apps, "backpack", "Mochila", "app--leaf", "mochila", 0);
                    break;

                case "feed":
                    title.text = "Whiskbook";
                    for (int i = Feed.Count - 1; i >= 0; i--)
                    {
                        var p = Feed[i];
                        var card = Ui.El("card post", body);
                        var h = Ui.El("post__head", card);
                        Ui.Text(p.author.Substring(0, 1), "avatar" + (p.author == "Izzy" ? " avatar--izzy" : ""), h);
                        Ui.Text(p.author, "strong", h);
                        Ui.Text(p.text, "body", card);
                        if (p.image != null) Ui.El("photo", card).style.backgroundImage = p.image;
                    }
                    break;

                case "pedidos":
                    title.text = "Pedidos";
                    foreach (var r in Requests)
                    {
                        var card = Ui.El("card post", body);
                        var h = Ui.El("post__head", card);
                        Ui.Text(r.owner.Substring(0, 1), "avatar", h);
                        Ui.Text($"{r.owner} procura a {r.catName}", "strong grow", h);
                        Ui.Text(r.text, "caption", card);
                        var chip = r.state == RequestState.Open ? Ui.Chip("schedule", "Procurando", "chip--lilac", card)
                                 : r.state == RequestState.Recognized ? Ui.Chip("home", $"Levar a {r.catName} até a casa dela", "chip--honey", card)
                                 : Ui.Chip("check", "Entregue!", "chip--leaf", card);
                        chip.style.alignSelf = Align.FlexStart;
                        chip.style.marginTop = 8;
                    }
                    break;

                case "fotos":
                    title.text = "Fotos";
                    if (PhotoMode.Album.Count == 0) { Ui.Text("Nenhuma foto ainda. Aperte F na rua pra fotografar um gato.", "body", body); break; }
                    Ui.Text("Toque numa foto pra publicar no Whiskbook.", "caption", body).style.marginBottom = 10;
                    var album = Ui.El("album", body);
                    for (int i = PhotoMode.Album.Count - 1; i >= 0; i--)
                    {
                        var ph = PhotoMode.Album[i];
                        bool done = published.Contains(ph.image);
                        var b = Ui.Btn(null, null, () => Publish(ph), "card card--dim", album);
                        Ui.El("photo", b).style.backgroundImage = ph.image;
                        Ui.Text(ph.catName != null ? $"{ph.catName} · nota {ph.score}" : "Sem gato", "strong", b);
                        Ui.Text(done ? "publicada" : ph.score >= PhotoMode.GoodPhoto ? "foto boa!" : "dá pra melhorar", "caption", b);
                        focus ??= b;
                    }
                    break;

                case "mochila":
                    SetOpen(false);
                    GetComponent<Inventory>()?.SetOpen(true);
                    return;
            }
            focus ??= homeBtn.style.display == DisplayStyle.None ? null : (Button)homeBtn;
            var target = focus;
            target?.schedule.Execute(() => target.Focus());
        }

        Button AppButton(VisualElement parent, string icon, string label, string cls, string app, int badge)
        {
            var b = Ui.Btn(icon, label, () => Show(app), "card app " + cls, parent);
            if (badge > 0) Ui.Text(badge.ToString(), "app__badge", b);
            return b;
        }
    }
}
