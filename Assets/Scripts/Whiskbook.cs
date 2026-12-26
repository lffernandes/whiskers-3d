using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Celular + app Whiskbook (GDD §8.1 passo 5, §8.2 regra 3, §15.1). Q / Y abre e fecha.
    // Feed com pedidos de tutores; postar uma foto do album: o tutor so reconhece o proprio gato
    // em foto boa (nota >= PhotoMode.GoodPhoto). Reconhecido = pronto pra Entregar.
    // Tela inicial com apps: Whiskbook (feed), Pedidos, Fotos (publicar) e Mochila.
    public class Whiskbook : MonoBehaviour
    {
        public enum RequestState { Open, Recognized, Delivered }

        public class Request
        {
            public string tutor, catId, catName, text;   // catId = StreetCat.id
            public string lastSeen, lastSeenIn, home, homeIn;   // regiao da ultima pista e casa do tutor: ponto (Atlas) e cena
            public RequestState state;
        }

        public class Post { public string author, text; public Texture2D image; public int photo; }

        public float replyDelay = 3f;

        public readonly List<Request> Requests = new List<Request>
        {
            new Request { tutor = "Dona Cida", catId = "mel", catName = "Mel", text = "Alguém viu a Mel? Gata laranja, mansinha, sumiu perto da rua das casas. Tô desesperada :(",
                lastSeen = "rua", lastSeenIn = SaveGame.Game, home = "cida", homeIn = Worlds.City },
        };
        public readonly List<Post> Feed = new List<Post>();
        public bool Open { get; private set; }
        public string App { get; private set; } = "home";

        public Request Find(string catName) => Requests.Find(r => r.catName == catName);

        /// <summary>Pronto pra levar: o tutor reconheceu a foto, ou o gato certo ja esta na caixa.</summary>
        public static bool Active(Request r) => r != null && (r.state == RequestState.Recognized || r.state == RequestState.Open && Carrying(r));
        static bool Carrying(Request r) => StreetCat.Carried() is { } c && c.id == r.catId;

        public void AddPost(string author, string text)
        {
            Feed.Add(new Post { author = author, text = text });
            Notify($"{author}: {text}", "chat_bubble");
        }

        Izzy izzy;
        readonly HashSet<Texture2D> published = new HashSet<Texture2D>();
        public bool Published(Texture2D t) => published.Contains(t);
        readonly List<(float at, Request req, string reply, bool recognized)> pending = new List<(float, Request, string, bool)>();

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            foreach (var r in Requests) Feed.Add(new Post { author = r.tutor, text = r.text });
        }

        void Update()
        {
            if (Controls.Phone.WasPressedThisFrame() && (Open || !izzy.Busy)) SetOpen(!Open);
            else if (Controls.Journal.WasPressedThisFrame() && !Dialogue.IsOpen) { if (Open && App == "diario") SetOpen(false); else if (Open || !izzy.Busy) OpenAt("diario"); }
            if (Open && App == "diario") { if (Controls.TabNext.WasPressedThisFrame()) Page((page + 1) % 3); else if (Controls.TabPrevious.WasPressedThisFrame()) Page((page + 2) % 3); }

            // Resposta do tutor chega depois de um tempo, como notificacao (GDD §7.1 feedback 2).
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].at) continue;
                var (_, req, reply, recognized) = pending[i];
                pending.RemoveAt(i);
                if (recognized && req.state == RequestState.Open) req.state = RequestState.Recognized;
                AddPost(req.tutor, reply);
                if (Open) Sound.Notice();   // com o celular na mao o aviso do topo nao aparece
                Debug.Log($"[Whiskbook] {req.tutor} -> {req.state}: {reply}");
            }
        }

        public void SetOpen(bool on)
        {
            Open = on;
            izzy.Frozen = on;
            if (phone == null) Build();
            Sound.Ui(on ? "ui_diario" : "ui_fecha");
            Ui.Show(phone, true);
            phone.schedule.Execute(() => phone.EnableInClassList("phone--in", Open)).StartingIn(20);
            if (on) { Show("home"); Ui.Push(phone, Back); }
            else { Ui.Pop(phone); phone.schedule.Execute(() => { if (!Open) Ui.Show(phone, false); }).StartingIn(400); }   // guardado, nao recebe foco
        }

        // Voltar: da pagina pra tela inicial; da tela inicial, guarda o celular.
        void Back() { if (App != "home") { Show("home"); Sound.Ui("ui_volta"); } else SetOpen(false); }

        public void OpenAt(string app) { if (!Open) SetOpen(true); if (Open) Show(app); }

        public void Publish(PhotoMode.Photo photo)
        {
            // Mesma foto duas vezes nao gera pedido/resposta duplicada.
            if (!published.Add(photo.image)) { Notify("Essa foto já foi publicada", "photo_camera"); return; }
            Feed.Add(new Post { author = "Izzy", text = photo.catName != null ? "Achei esse gatinho na rua. É de alguém?" : "Olha que foto :)", image = photo.image, photo = photo.file });
            if (Open) { Show("feed"); Celebrate(); } else Notify("Foto publicada no Whiskbook", "photo_camera");

            foreach (var req in Requests)
            {
                if (req.state != RequestState.Open || photo.catName != req.catName) continue;
                // Gato sujo/ferido na foto: a tutora nao tem certeza (GDD §8.1: Tratar vem antes de Fotografar).
                bool good = photo.score >= PhotoMode.GoodPhoto && photo.catHealthy;
                string reply = photo.score >= PhotoMode.GoodPhoto && !photo.catHealthy
                    ? $"Parece a {req.catName}... mas ela tá tão judiada que nem tenho certeza. Cuida dela e manda outra foto?"
                    : good
                    ? $"É a {req.catName}!!! Meu Deus, obrigada! Você pode trazer ela aqui em casa? Te pago o que precisar."
                    : $"Parece a {req.catName}, mas não dá pra ver direito... consegue uma foto melhor?";
                pending.Add((Time.time + replyDelay, req, reply, good));
            }
        }

        /// <summary>Quantos gatos ja voltaram pra casa.</summary>
        public int HomeCount => Requests.FindAll(r => r.state == RequestState.Delivered).Count;
        /// <summary>Quem voltou depois de "before" entregas ("a Mel"); nulo = ninguem.</summary>
        public string HomeSince(int before) => HomeCount > before ? "a " + Requests.FindLast(r => r.state == RequestState.Delivered).catName : null;

        // ---------- publicar: a foto pousa, o fio vermelho costura a borda, a patinha carimba ----------
        const float LandFor = 0.4f, StitchFor = 0.7f, StampFall = 0.12f, StampSettle = 0.18f;
        VisualElement dim;

        void Celebrate()
        {
            var photo = body.Q(className: "photo");
            if (photo == null) return;
            var stitch = Ui.El("layer", photo); stitch.pickingMode = PickingMode.Ignore;
            var stamp = Ui.El("stamp", photo); Ui.Icon("pets", "", stamp);
            float sewn = 1f;
            stitch.generateVisualContent += m => Sew(m, stitch.contentRect, sewn);
            if (Prefs.Now.reduceMotion) return;
            float born = Time.unscaledTime;
            dim.AddToClassList("phone__dim--on");
            void Step()
            {
                float t = Time.unscaledTime - born, land = Ease.Settle(t / LandFor);
                photo.style.opacity = Mathf.Clamp01(t / 0.15f);
                photo.style.scale = new Scale(Vector2.one * Mathf.LerpUnclamped(1.3f, 1f, land));
                photo.style.translate = new Translate(0f, (1f - land) * 120f);
                float s = Ease.InOut((t - LandFor) / StitchFor);
                if (s != sewn) { sewn = s; stitch.MarkDirtyRepaint(); }
                float f = t - LandFor - StitchFor;
                stamp.style.opacity = f < 0f ? 0f : 1f;
                stamp.style.scale = new Scale(Vector2.one * (f < StampFall ? Mathf.Lerp(1.9f, 0.88f, f / StampFall) : Mathf.Lerp(0.88f, 1f, Ease.Out((f - StampFall) / StampSettle))));
                if (f > StampFall + StampSettle) dim.RemoveFromClassList("phone__dim--on");
            }
            Step();
            photo.schedule.Execute(Step).Every(16).Until(() => Time.unscaledTime - born > LandFor + StitchFor + StampFall + StampSettle + 0.1f);
        }

        // Pontos de costura em volta da foto, ate a fracao k do contorno.
        static void Sew(MeshGenerationContext m, Rect r, float k)
        {
            const float inset = 9f, dash = 13f, gap = 8f;
            float w = r.width - inset * 2f, h = r.height - inset * 2f, all = 2f * (w + h);
            Vector2 At(float d) => d < w ? new(inset + d, inset) : (d -= w) < h ? new(inset + w, inset + d) : (d -= h) < w ? new(inset + w - d, inset + h) : new(inset, inset + h - (d - w));
            var g = m.painter2D;
            g.strokeColor = new Color(0.76f, 0.227f, 0.2f); g.lineWidth = 4f; g.lineCap = LineCap.Round;
            for (float d = 0f; d + dash < all * k; d += dash + gap) { g.BeginPath(); g.MoveTo(At(d)); g.LineTo(At(d + dash)); g.Stroke(); }
        }

        // ---------- a resposta sendo escrita ----------
        const float ReadsFor = 0.8f;   // s ate ela comecar a digitar
        string Typing() { foreach (var p in pending) if (Time.time > p.at - replyDelay + ReadsFor) return p.req.tutor; return null; }
        string shownTyping;

        public void Write(SaveData d)
        {
            d.feedSeen = seenFeed;
            foreach (var r in Requests) d.requests.Add(new SaveData.Request { cat = r.catName, state = r.state });
            foreach (var p in Feed) d.feed.Add(new SaveData.Post { author = p.author, text = p.text, photo = p.photo });
            foreach (var (at, req, reply, recognized) in pending)
                d.replies.Add(new SaveData.Reply { cat = req.catName, text = reply, recognized = recognized, wait = Mathf.Max(0f, at - Time.time) });
        }

        public void Read(SaveData d)
        {
            seenFeed = d.feedSeen;
            Feed.Clear();
            foreach (var p in d.feed)
            {
                var image = PhotoMode.ImageOf(p.photo);
                if (image != null) published.Add(image);
                Feed.Add(new Post { author = p.author, text = p.text, image = image, photo = p.photo });
            }
            foreach (var r in Requests)
            {
                int i = d.requests.FindIndex(s => s.cat == r.catName);
                if (i >= 0) r.state = d.requests[i].state;
                else Feed.Add(new Post { author = r.tutor, text = r.text });   // pedido novo, que nao existia nesse save
            }
            foreach (var s in d.replies)
                if (Find(s.cat) is { } req) pending.Add((Time.time + s.wait, req, s.text, s.recognized));
        }

        public void Notify(string text, string icon = "notifications") => Ui.Toast(icon, text);

        // ---------- interface do celular ----------
        VisualElement phone, homeBtn;
        Label clock, title, money;
        ScrollView body;
        int seenFeed, shownFeed = -1, shownAlbum = -1;
        (int, GameTime.Period, int) shownStamp;

        void Build()
        {
            dim = Ui.El("layer phone__dim", Ui.Layer("phone")); dim.pickingMode = PickingMode.Ignore;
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
            body = Ui.Scroll(screen, "phone__body");
            var foot = Ui.El("phone__foot", screen);
            Ui.Hint("Submit", "Abrir", foot); Ui.Hint("Cancel", "Voltar", foot);
            Ui.Show(phone, false);
        }

        void LateUpdate()
        {
            if (phone == null) Build();
            if (!Open) return;
            var gt = GameTime.Instance;
            var wallet = GetComponent<Inventory>();
            var stamp = (gt.Day, gt.Current, wallet.Money);
            if (stamp != shownStamp)
            {
                shownStamp = stamp;
                clock.text = $"{GameTime.WeekDay(gt.Day)} · dia {gt.Day} · {GameTime.Name(gt.Current)}";
                money.text = $"R$ {wallet.Money}";
            }
            // Post novo ou foto nova com o app aberto: redesenha a tela atual.
            string typing = App == "feed" ? Typing() : null;
            if (shownFeed != Feed.Count || shownAlbum != PhotoMode.Taken || typing != shownTyping) Show(App);
        }

        public void Show(string app)
        {
            App = app;
            if (app == "feed") seenFeed = Feed.Count;
            shownFeed = Feed.Count;
            shownAlbum = PhotoMode.Taken;
            shownTyping = app == "feed" ? Typing() : null;
            dim.RemoveFromClassList("phone__dim--on");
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
                    AppButton(apps, "location_on", "Mapa", "app--leaf", "mapa", 0);
                    AppButton(apps, "book", "Diário", "app--lilac", "diario", 0);
                    AppButton(apps, "photo_camera", "Fotos", "app--sky", "fotos", 0);
                    AppButton(apps, "backpack", "Mochila", "app--rose", "mochila", 0);
                    break;

                case "diario": title.text = "Diário"; focus = BuildJournal(); break;

                case "feed":
                    title.text = "Whiskbook";
                    if (shownTyping != null)
                    {
                        var wait = Ui.El("card post typing", body);
                        Ui.Text(shownTyping.Substring(0, 1), "avatar", wait);
                        string who = shownTyping;
                        var dots = Ui.Text($"{who} está digitando...", "caption", wait);
                        if (!Prefs.Now.reduceMotion) dots.schedule.Execute(() => dots.text = $"{who} está digitando{"...".Substring(0, 1 + (int)(Time.unscaledTime * 2.5f) % 3)}").Every(200);
                    }
                    for (int i = Feed.Count - 1; i >= 0; i--)
                    {
                        var p = Feed[i];
                        var card = Card(body);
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
                        var card = Card(body);
                        var h = Ui.El("post__head", card);
                        Ui.Text(r.tutor.Substring(0, 1), "avatar", h);
                        Ui.Text($"{r.tutor} procura a {r.catName}", "strong grow", h);
                        Ui.Text(r.text, "caption", card);
                        var chip = r.state == RequestState.Open ? Ui.Chip("schedule", "Procurando", "chip--lilac", card)
                                 : r.state == RequestState.Recognized ? Ui.Chip("home", $"Levar a {r.catName} até a casa dela", "chip--honey", card)
                                 : Ui.Chip("check", "Entregue!", "chip--leaf", card);
                        chip.style.alignSelf = Align.FlexStart;
                        chip.style.marginTop = 8;
                        if (r.state == RequestState.Delivered) continue;
                        var tracker = GetComponent<Tracker>(); bool on = tracker.Tracks(r); var q = r;
                        var b = Ui.Btn(on ? "close" : "pets", on ? "Parar de acompanhar" : "Acompanhar", () => { tracker.Track(on ? null : q); Show("pedidos"); }, "", card);
                        b.style.marginTop = 8; focus ??= b;
                    }
                    break;

                case "fotos":
                    title.text = "Fotos";
                    if (PhotoMode.Album.Count == 0) { Ui.Text(Controls.Fill("Nenhuma foto ainda. Aperte {Photo} na rua para fotografar um gato."), "body", body); break; }
                    Ui.Text("Escolha uma foto para publicar no Whiskbook.", "caption", body).style.marginBottom = 10;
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

                case "mapa":
                    SetOpen(false);
                    GetComponent<MapScreen>().SetOpen(true);
                    return;

                case "mochila":
                    SetOpen(false);
                    GetComponent<BagScreen>().SetOpen(true);
                    return;
            }
            VisualElement target = focus ?? (VisualElement)body.Q(className: "post") ?? homeBtn;
            target.schedule.Execute(() => target.Focus());
        }

        // Cartao que recebe foco: e assim que o controle e o teclado rolam a lista.
        static VisualElement Card(VisualElement parent) { var c = Ui.El("card post", parent); c.focusable = true; return c; }

        // ---------- diario: so o que a Izzy ja viveu ----------
        int page;
        static readonly string[] Pages = { "Agora", "Gatos", "Conversas" };
        void Page(int k) { page = k; Show("diario"); }

        Button BuildJournal()
        {
            var tabs = Ui.El("tabs tabs--phone", body);
            Button on = null;
            for (int i = 0; i < Pages.Length; i++) { int k = i; var b = Ui.Btn(null, Pages[i], () => Page(k), "tab" + (i == page ? " tab--on" : ""), tabs); if (i == page) on = b; }
            var journal = GetComponent<Journal>();
            if (page == 0)
            {
                bool any = false;
                foreach (var r in Requests)
                {
                    if (r.state == RequestState.Delivered) continue;
                    any = true;
                    var c = Card(body); var g = GetComponent<Tracker>().StepOf(r);
                    Ui.Text(g.title, "strong", c); Ui.Text(g.objective, "body", c);
                    if (g.blocked != null) Ui.Text(g.blocked, "caption", c);
                }
                if (!any) Ui.Text("Nada marcado por enquanto.", "body", body);
            }
            else if (page == 1)
            {
                foreach (var cat in FindObjectsByType<StreetCat>(FindObjectsInactive.Include))
                {
                    if (!journal.Met.Contains(cat.catName)) continue;
                    var c = Card(body);
                    Ui.Text(cat.catName, "title", c);
                    var r = Find(cat.catName);
                    if (cat.CurrentState == StreetCat.State.Delivered) { Ui.Text($"Voltou para casa{(r != null ? $", com {r.tutor}" : "")}.", "body", c); continue; }
                    if (cat.CurrentState == StreetCat.State.Adopted) { Ui.Text($"Ganhou uma casa, com {cat.AdoptedBy}.", "body", c); continue; }
                    Ui.Text(r != null ? $"{r.tutor} está procurando." : cat.resident ? $"Mora na Praça dos Gatos até a adoção. Próxima feira: {Fair.When(GameTime.Instance.Day, GameTime.Instance.Current)}." : "Gato de rua. Ninguém procurou ainda. Pode ficar num abrigo da Praça dos Gatos.", "body", c);
                    var tags = Ui.El("row wrap", c);
                    Ui.Chip("favorite", cat.TrustWord, "", tags);
                    Ui.Chip("healing", cat.HealthLabel, cat.Healthy ? "chip--leaf" : "chip--rose", tags);
                    Ui.Bar("", c, out var fill); Ui.Fill(fill, cat.Trust / 100f);
                }
                Ui.Text("Os de casa", "section", body);
                foreach (var (n, about) in Journal.Home) { var c = Card(body); Ui.Text(n, "title", c); Ui.Text(about, "body", c); }
            }
            else
            {
                if (journal.Talks.Count == 0) Ui.Text("Nenhuma conversa ainda.", "body", body);
                for (int i = journal.Talks.Count - 1, day = 0; i >= 0; i--)
                {
                    var l = journal.Talks[i];
                    if (l.day != day) Ui.Text($"{GameTime.WeekDay(day = l.day)}, dia {day}", "section", body);
                    var c = Card(body);
                    Ui.Text(l.who, "caption strong", c); Ui.Text(l.text, "body", c);
                }
            }
            return on;
        }

        Button AppButton(VisualElement parent, string icon, string label, string cls, string app, int badge)
        {
            var b = Ui.Btn(icon, label, () => Show(app), "card app " + cls, parent);
            if (badge > 0) Ui.Text(badge.ToString(), "app__badge", b);
            return b;
        }
    }
}
