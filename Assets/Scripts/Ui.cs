using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Pecas da interface do jogo (UI Toolkit). O visual mora so em Assets/UI/Whiskers.uss:
    // aqui so se monta a arvore com as classes do guia; cada sistema monta a propria parte.
    public static class Ui
    {
        // Camadas, de baixo pra cima.
        static readonly string[] Order = { "world", "hud", "screens", "phone", "toasts" };
        static readonly Dictionary<string, VisualElement> layers = new();
        static readonly Dictionary<string, Texture2D> icons = new();
        static VisualElement root;
        static Label banner;
        static IVisualElementScheduledItem bannerOff;

        static UIDocument doc;
        static Vector2Int reference;

        public static VisualElement Root { get { Ensure(); return root; } }

        static void Ensure()
        {
            // Raiz da cena anterior (Play sem domain reload) fica sem painel: monta de novo.
            if (root != null && root.panel != null) return;
            doc = Array.Find(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude), d => d.sortingOrder == 0);   // 1 = tela de carregamento
            if (doc == null) throw new InvalidOperationException("Cena sem UIDocument: rode Whiskers/Build Greybox Rua.");
            // copia: mudar o tamanho da interface no Play nao pode mexer no asset
            reference = doc.panelSettings.referenceResolution;
            doc.panelSettings = UnityEngine.Object.Instantiate(doc.panelSettings);
            root = doc.rootVisualElement;
            root.Clear();
            layers.Clear();
            banner = null; stack.Clear(); waiting.Clear(); HoldToasts = false;
            foreach (var n in Order)
            {
                var l = El("layer", root);
                l.name = n;
                l.pickingMode = PickingMode.Ignore;
                layers[n] = l;
            }
            Restyle();
            Prefs.Changed -= Restyle; Prefs.Changed += Restyle;
            Controls.Changed -= Rekey; Controls.Changed += Rekey;
            root.RegisterCallback<GeometryChangedEvent>(_ => Inset());
            root.RegisterCallback<NavigationMoveEvent>(Gate, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(Gate, TrickleDown.TrickleDown);
        }

        // Preferencias que mexem no desenho: tamanho, contraste, animacao e aparencia das falas (classes no .uss).
        static void Restyle()
        {
            var p = Prefs.Now;
            doc.panelSettings.referenceResolution = new Vector2Int(reference.x * 100 / p.uiScale, reference.y * 100 / p.uiScale);
            root.EnableInClassList("big", p.uiScale > 100);
            root.EnableInClassList("calm", p.reduceMotion);
            root.EnableInClassList("contrast", p.highContrast);
            root.EnableInClassList("sub-125", p.subtitleScale == 125);
            root.EnableInClassList("sub-150", p.subtitleScale == 150);
            root.EnableInClassList("sub-soft", p.subtitleBack == 0);
            root.EnableInClassList("sub-half", p.subtitleBack == 1);
        }

        // Recorte e cantos arredondados da tela: o que o jogador le fica dentro da area segura; o mundo ocupa tudo.
        static void Inset()
        {
            var s = UnityEngine.Screen.safeArea;
            float k = root.layout.width / Mathf.Max(1f, UnityEngine.Screen.width);
            foreach (var n in new[] { "hud", "phone", "toasts" })
            {
                var l = layers[n].style;
                l.left = s.xMin * k; l.right = (UnityEngine.Screen.width - s.xMax) * k; l.bottom = s.yMin * k; l.top = (UnityEngine.Screen.height - s.yMax) * k;
            }
        }

        public static VisualElement Layer(string name) { Ensure(); return layers[name]; }

        // Cantos do HUD (hud-tl, hud-tr, hud-bl, hud-br), criados uma vez.
        public static VisualElement Corner(string cls)
        {
            var hud = Layer("hud");
            var c = hud.Q(className: cls);
            if (c == null) { c = El(cls, hud); c.pickingMode = PickingMode.Ignore; }
            return c;
        }

        public static VisualElement El(string classes, VisualElement parent = null) => Add(new VisualElement(), classes, parent);

        public static Label Text(string text, string classes = "", VisualElement parent = null)
        {
            var l = new Label(text);
            l.ClearClassList(); // sem o estilo padrao da Unity: so o guia
            return Add(l, classes, parent);
        }

        public static VisualElement Icon(string name, string classes = "", VisualElement parent = null)
        {
            var e = El("icon " + classes, parent);
            SetIcon(e, name);
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public static void SetIcon(VisualElement e, string name)
        {
            if (!icons.TryGetValue(name, out var tex) || tex == null)
            {
                tex = Resources.Load<Texture2D>("Icons/" + name);
                if (tex == null) Debug.LogWarning($"[Ui] icone {name} nao existe em Assets/UI/Resources/Icons");
                icons[name] = tex;
            }
            e.style.backgroundImage = tex;
        }

        public static Button Btn(string icon, string text, Action onClick, string classes = "", VisualElement parent = null)
        {
            var b = new Button(() => { Sound.Ui("ui_ok"); onClick?.Invoke(); });
            b.ClearClassList();
            b.RegisterCallback<FocusInEvent>(_ => Sound.Ui("ui_foco"));
            Add(b, "btn " + classes, parent);
            if (icon != null) Icon(icon, "", b);
            if (!string.IsNullOrEmpty(text)) Text(text, "", b);
            // um destaque so: o mouse por cima leva o foco junto
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledInHierarchy && b.focusable) b.Focus(); });
            return b;
        }

        public static VisualElement Chip(string icon, string text, string classes = "", VisualElement parent = null)
        {
            var c = El("chip " + classes, parent);
            if (icon != null) Icon(icon, "", c);
            Text(text, "", c);
            return c;
        }

        public static void SetChip(VisualElement chip, string text) => chip.Q<Label>().text = text;

        /// <summary>Tecla ou botao de uma acao (nome em Controls). Acompanha o aparelho em uso e as trocas do jogador.</summary>
        public static Label Key(string action, VisualElement parent) { var l = Text("", "key", parent); SetKey(l, action); return l; }
        public static void SetKey(Label l, string action) { if ((string)l.userData == action) return; l.userData = action; PaintKey(l, Controls.GlyphOf(action)); }
        public static void PaintKey(Label l, string glyph)
        {
            bool icon = glyph.StartsWith("@");
            l.text = icon ? "" : glyph;
            if (icon) SetIcon(l, glyph[1..]); else l.style.backgroundImage = StyleKeyword.None;
            l.EnableInClassList("key--icon", icon);
            l.EnableInClassList("key--pad", Controls.UsingPad);
        }
        static void Rekey() => root.Query<Label>(className: "key").ForEach(l => { if (l.userData is string a) PaintKey(l, Controls.GlyphOf(a)); });

        /// <summary>"[E] Escolher": tecla + palavra.</summary>
        public static VisualElement Hint(string action, string label, VisualElement parent, string icon = null)
        {
            var h = El("chip hint", parent);
            Key(action, h);
            if (icon != null) Icon(icon, "", h);
            Text(label, "", h);
            return h;
        }

        /// <summary>Janela do jogo na frente. Sem ela, a tela inicial fica muda.</summary>
        public static bool Awake => Application.isFocused || Application.isEditor;

        /// <summary>Folha de quadros em ciclo (enfeite). Parada com Reduzir animacoes.</summary>
        public static VisualElement Flipbook(string sheet, int cols, int rows, int count, float fps, string classes, VisualElement parent)
        {
            var window = El("flip " + classes, parent);
            var strip = El("flip__sheet", window);
            strip.style.width = Length.Percent(cols * 100f); strip.style.height = Length.Percent(rows * 100f);
            strip.style.backgroundImage = Resources.Load<Texture2D>(sheet);
            window.pickingMode = strip.pickingMode = PickingMode.Ignore;
            int n = 0;
            strip.schedule.Execute(() =>
            {
                if (Prefs.Now.reduceMotion) return;
                n = (n + 1) % count;
                strip.style.translate = new Translate(Length.Percent(-100f * (n % cols) / cols), Length.Percent(-100f * (n / cols) / rows));
            }).Every((long)(1000f / fps));
            return window;
        }

        /// <summary>Painel que sobrevive a troca de cena, por cima de tudo, com as mesmas preferencias de texto.</summary>
        public static VisualElement Overlay(GameObject owner)
        {
            Ensure();
            var d = owner.AddComponent<UIDocument>();
            var ps = UnityEngine.Object.Instantiate(doc.panelSettings);
            ps.sortingOrder = 100;
            d.panelSettings = ps; d.sortingOrder = 1;
            foreach (var c in new[] { "calm", "contrast" }) d.rootVisualElement.EnableInClassList(c, root.ClassListContains(c));
            return d.rootVisualElement;
        }

        /// <summary>Lista que rola sozinha ate o item em foco (controle e teclado).</summary>
        public static ScrollView Scroll(VisualElement parent, string classes = "")
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, focusable = false };
            s.Query<VisualElement>().ForEach(v => v.focusable = false);   // so os itens recebem foco, nunca a barra
            s.RegisterCallback<FocusInEvent>(e => { if (e.target is VisualElement v && v != s && s.contentContainer.Contains(v)) s.ScrollTo(v); });
            return Add(s, "scroll " + classes, parent);
        }

        /// <summary>Some e aparece suave (some = continua no lugar, sem empurrar os vizinhos).</summary>
        public static void Fade(VisualElement e, bool on) => e.EnableInClassList("away", !on);

        // ---------- pilha de telas: quem esta em cima recebe Voltar e segura o foco ----------
        sealed class Modal { public VisualElement root, under; public Action back; public Focusable cameFrom; public int frame; }
        static readonly List<Modal> stack = new();
        public static VisualElement Top => stack.Count > 0 ? stack[^1].root : null;

        /// <summary>Poe uma tela em cima. A de baixo para de responder e volta igual quando esta fechar.</summary>
        public static void Push(VisualElement e, Action back)
        {
            if (stack.Exists(m => m.root == e)) return;
            var under = stack.Count > 0 ? stack[^1].root : null;
            stack.Add(new Modal { root = e, back = back, under = under, cameFrom = Root.focusController?.focusedElement, frame = Time.frameCount });
            under?.SetEnabled(false);
            ready = 0;
            if (e.ClassListContains("scrim")) Sound.Ui("ui_abre");
        }

        // O botao que abriu a tela nao pode tambem escolher algo nela: navegacao so vale depois de tudo solto.
        static int ready;
        static bool Held(out VisualElement f) => (f = root.focusController?.focusedElement as VisualElement) != null && stack[^1].root.Contains(f);
        static void Settle() => ready = Controls.Submit.IsPressed() || Controls.Interact.IsPressed() || Controls.Direction.sqrMagnitude > 0.1f ? 0 : ready + 1;
        static void Gate(EventBase e)
        {
            if (!Loading.Busy && (stack.Count == 0 || ready >= 2 && Held(out _))) return;   // sem foco, quem devolve e o Tick
            root.focusController.IgnoreEvent(e);
            e.StopImmediatePropagation();
        }

        public static void Pop(VisualElement e)
        {
            int i = stack.FindIndex(m => m.root == e);
            if (i < 0) return;
            var m = stack[i];
            stack.RemoveAt(i);
            if (e.ClassListContains("scrim")) Sound.Ui("ui_fecha");
            Root.focusController?.focusedElement?.Blur();
            if (m.under == null) return;
            m.under.SetEnabled(true);
            if (m.cameFrom is VisualElement v && v.panel != null) v.schedule.Execute(() => v.Focus()); else FocusFirst(m.under);
        }

        public static void FocusFirst(VisualElement e) => e.schedule.Execute(() => { Button first = null; e.Query<Button>().ForEach(b => { if (first == null && b.focusable && b.enabledInHierarchy && Shown(b)) first = b; }); (first ?? e.Q(className: "card--read"))?.Focus(); });
        static bool Shown(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return false; return true; }

        /// <summary>Uma vez por quadro (Menus): Voltar e foco perdido.</summary>
        public static void Tick()
        {
            if (!HoldToasts && waiting.Count > 0) { var (i, t) = waiting[0]; waiting.RemoveAt(0); Toast(i, t); }
            if (stack.Count == 0 || Controls.Listening || Loading.Busy) return;
            if (ready < 2) Settle();
            var top = stack[^1];
            if (Controls.Cancel.WasPressedThisFrame() && top.frame != Time.frameCount) { top.back?.Invoke(); return; }
            // clicou no vazio ou o item em foco sumiu: a primeira direcao devolve o foco
            var step = Controls.Step;   // lido sempre: ele so conta aperto novo
            if (step != Vector2.zero && !Held(out _)) FocusFirst(top.root);
        }

        public static VisualElement Bar(string classes, VisualElement parent, out VisualElement fill)
        {
            var b = El("bar " + classes, parent);
            fill = El("bar__fill", b);
            return b;
        }

        public static void Fill(VisualElement fill, float t) => fill.style.width = Length.Percent(Mathf.Clamp01(t) * 100f);

        public static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // Prende um elemento (com classe .tag: ancorado embaixo, no centro) a um ponto do mundo.
        public static Vector2 ToPanel(Vector3 world) { var v = Camera.main.WorldToViewportPoint(world); return new Vector2(v.x * root.layout.width, (1f - v.y) * root.layout.height); }

        /// <summary>Etiqueta (.tag) no ponto do mundo, aparecendo com fade; Fade(e, false) some com ela onde esta.</summary>
        public static bool Place(VisualElement e, Vector3 world)
        {
            var cam = Camera.main;
            var at = cam != null ? cam.WorldToViewportPoint(world) : Vector3.zero;
            bool visible = e.panel != null && at.z > 0f;
            Show(e, visible);
            if (!visible) return false;
            Fade(e, true);
            var p = ToPanel(world);
            e.style.left = p.x;
            e.style.top = p.y;
            return true;
        }

        // Tela centralizada sobre o jogo (mochila, loja, cuidado): fundo escurecido + cartao.
        public sealed class Screen
        {
            public VisualElement scrim, card, head, body, foot;
            public Label title;
            public Action back;
            public bool Visible => scrim.style.display != DisplayStyle.None;
            public void Show(bool on)
            {
                Ui.Show(scrim, on);
                if (on) Push(scrim, back); else Pop(scrim);
            }
        }

        /// <summary>Tela padrao: titulo em cima; embaixo, sempre no mesmo canto, escolher e voltar.</summary>
        public static Screen NewScreen(string icon, string title, Action back)
        {
            var s = new Screen { back = back };
            s.scrim = El("layer scrim", Layer("screens"));
            s.card = El("card screen", s.scrim);
            s.head = El("screen__head", s.card);
            Icon(icon, "icon--xl", s.head);
            s.title = Text(title, "title grow", s.head);
            Thread(s.card);
            s.body = Scroll(s.card, "screen__body");
            s.foot = El("screen__foot", s.card);
            Foot(s.foot, back);
            Show(s.scrim, false);
            return s;
        }

        /// <summary>Rodape igual em toda tela. Voltar tambem e clicavel.</summary>
        public static void Foot(VisualElement foot, Action back)
        {
            El("grow", foot);
            Hint("Submit", "Escolher", foot);
            var h = Hint("Cancel", "Voltar", foot);
            h.AddToClassList("hint--click");
            h.RegisterCallback<ClickEvent>(_ => back());
        }

        // O fio vermelho (docs/identidade-visual.md, Interface): costura desenhada a mao, um pouco torta de proposito.
        public static VisualElement Thread(VisualElement parent)
        {
            var t = El("thread", parent);
            t.pickingMode = PickingMode.Ignore;
            t.generateVisualContent += c =>
            {
                var p = c.painter2D;
                float w = t.contentRect.width, y = t.contentRect.height / 2f;
                p.strokeColor = t.resolvedStyle.color; p.lineWidth = 4f; p.lineCap = LineCap.Round;
                float Y(float x) => y + Mathf.Sin(x * 0.021f) * 2.6f + Mathf.Sin(x * 0.067f + 1f) * 1.2f;
                for (float x = 4f; x < w - 12f; x += 26f) { p.BeginPath(); p.MoveTo(new Vector2(x, Y(x))); p.LineTo(new Vector2(x + 14f, Y(x + 14f))); p.Stroke(); }
            };
            return t;
        }

        /// <summary>Pergunta antes de algo caro ou sem volta. O foco comeca no "nao".</summary>
        public static void Confirm(string icon, string title, string text, string yes, string no, Action onYes, Action onNo = null)
        {
            Screen s = null;
            void Close() { s.Show(false); s.scrim.RemoveFromHierarchy(); }
            void No() { Close(); onNo?.Invoke(); }
            s = NewScreen(icon, title, No);
            s.card.AddToClassList("screen--ask");
            Text(text, "body", s.body);
            var row = El("row ask", s.body);
            var stay = Btn(null, no, No, "grow", row);
            Btn(null, yes, () => { Close(); onYes(); }, "btn--primary grow", row);
            s.Show(true);
            stay.schedule.Execute(() => stay.Focus());
        }

        // Faixa do topo ("Pet Shop", "Casa da Dona Cida") ao entrar num lugar.
        public static void Banner(string icon, string text)
        {
            Ensure();
            if (banner == null)
            {
                var wrap = El("banner", Layer("hud"));
                wrap.pickingMode = PickingMode.Ignore;
                var card = El("card", wrap);
                Icon(icon, "icon--l", card);
                banner = Text("", "title", card);
            }
            var w = banner.parent.parent;
            SetIcon(banner.parent.Q(className: "icon"), icon);
            banner.text = text;
            w.AddToClassList("banner--in");
            bannerOff?.Pause();
            bannerOff = w.schedule.Execute(() => w.RemoveFromClassList("banner--in")).StartingIn(3500);
        }

        // Notificacao que desliza no topo e some sozinha. Maximo 3 na tela.
        // Durante conversa ou menu os avisos esperam a vez (HoldToasts); aviso igual ao que esta na tela nao repete.
        public static bool HoldToasts;
        static readonly List<(string icon, string text)> waiting = new();
        public static void Toast(string icon, string text)
        {
            if (HoldToasts) { if (!waiting.Contains((icon, text))) waiting.Add((icon, text)); return; }
            var host = Layer("toasts").Q(className: "toasts") ?? El("toasts", Layer("toasts"));
            host.pickingMode = PickingMode.Ignore;
            foreach (var o in host.Children()) if ((string)o.userData == text) return;
            while (host.childCount >= 3) host.RemoveAt(0);
            var t = El("card toast", host);
            t.userData = text;
            Sound.Notice();
            var badge = El("toast__badge", t);
            Icon(icon, "", badge);
            Text(text, "body grow", t);
            t.schedule.Execute(() => t.AddToClassList("toast--in")).StartingIn(20);
            long read = 2500 + text.Length * 55;   // texto maior fica mais tempo
            t.schedule.Execute(() => t.RemoveFromClassList("toast--in")).StartingIn(read);
            t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(read + 300);
        }

        // Dica presa no mundo: [E] + icone + texto (porta, balcao).
        public sealed class Prompt
        {
            readonly VisualElement tag, icon;
            readonly Label key, text;

            public Prompt()
            {
                tag = El("tag away", Layer("world"));
                var chip = El("chip", tag);
                key = Key("Interact", chip);
                icon = Icon("home", "", chip);
                text = Text("", "", chip);
            }

            public void Set(Vector3 world, string iconName, string label, bool withKey = true, string action = "Interact", int below = 0)
            {
                tag.style.marginTop = below;   // duas dicas no mesmo gato: uma embaixo da outra
                Ui.Show(key, withKey);
                SetKey(key, action);
                SetIcon(icon, iconName);
                text.text = label;
                Place(tag, world);
            }

            public void Hide() => Ui.Fade(tag, false);
            public void Remove() => tag.RemoveFromHierarchy();
        }

        static T Add<T>(T e, string classes, VisualElement parent) where T : VisualElement
        {
            foreach (var c in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) e.AddToClassList(c);
            parent?.Add(e);
            return e;
        }
    }
}
