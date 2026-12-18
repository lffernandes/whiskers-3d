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

        public static VisualElement Root { get { Ensure(); return root; } }

        static void Ensure()
        {
            // Raiz da cena anterior (Play sem domain reload) fica sem painel: monta de novo.
            if (root != null && root.panel != null) return;
            var doc = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            if (doc == null) throw new InvalidOperationException("Cena sem UIDocument: rode Whiskers/Build Greybox Rua.");
            root = doc.rootVisualElement;
            root.Clear();
            layers.Clear();
            banner = null;
            foreach (var n in Order)
            {
                var l = El("layer", root);
                l.name = n;
                l.pickingMode = PickingMode.Ignore;
                layers[n] = l;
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
            var b = new Button(onClick);
            b.ClearClassList();
            Add(b, "btn " + classes, parent);
            if (icon != null) Icon(icon, "", b);
            if (!string.IsNullOrEmpty(text)) Text(text, "", b);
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

        public static Label Key(string key, VisualElement parent) => Text(key, "key", parent);

        public static VisualElement Bar(string classes, VisualElement parent, out VisualElement fill)
        {
            var b = El("bar " + classes, parent);
            fill = El("bar__fill", b);
            return b;
        }

        public static void Fill(VisualElement fill, float t) => fill.style.width = Length.Percent(Mathf.Clamp01(t) * 100f);

        public static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // Prende um elemento (com classe .tag: ancorado embaixo, no centro) a um ponto do mundo.
        public static bool Place(VisualElement e, Vector3 world)
        {
            var cam = Camera.main;
            bool visible = cam != null && e.panel != null && cam.WorldToViewportPoint(world).z > 0f;
            Show(e, visible);
            if (!visible) return false;
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(e.panel, world, cam);
            e.style.left = p.x;
            e.style.top = p.y;
            return true;
        }

        // Tela centralizada sobre o jogo (mochila, loja, cuidado): fundo escurecido + cartao.
        public sealed class Screen
        {
            public VisualElement scrim, card, head, body, foot;
            public Label title;
            public bool Visible => scrim.style.display != DisplayStyle.None;
            public void Show(bool on)
            {
                Ui.Show(scrim, on);
                if (!on) Root.focusController?.focusedElement?.Blur();
            }
        }

        public static Screen NewScreen(string icon, string title)
        {
            var s = new Screen();
            s.scrim = El("layer scrim", Layer("screens"));
            s.card = El("card screen", s.scrim);
            s.head = El("screen__head", s.card);
            Icon(icon, "icon--xl", s.head);
            s.title = Text(title, "title grow", s.head);
            s.body = El("", s.card);
            s.foot = El("screen__foot", s.card);
            Show(s.scrim, false);
            return s;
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
        public static void Toast(string icon, string text)
        {
            var host = Layer("toasts").Q(className: "toasts") ?? El("toasts", Layer("toasts"));
            host.pickingMode = PickingMode.Ignore;
            while (host.childCount >= 3) host.RemoveAt(0);
            var t = El("card toast", host);
            var badge = El("toast__badge", t);
            Icon(icon, "", badge);
            Text(text, "body grow", t);
            t.schedule.Execute(() => t.AddToClassList("toast--in")).StartingIn(20);
            t.schedule.Execute(() => t.RemoveFromClassList("toast--in")).StartingIn(4000);
            t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(4300);
        }

        // Dica presa no mundo: [E] + icone + texto (porta, balcao).
        public sealed class Prompt
        {
            readonly VisualElement tag, icon;
            readonly Label key, text;

            public Prompt()
            {
                tag = El("tag", Layer("world"));
                var chip = El("chip", tag);
                key = Key("E", chip);
                icon = Icon("home", "", chip);
                text = Text("", "", chip);
                Ui.Show(tag, false);
            }

            public void Set(Vector3 world, string iconName, string label, bool withKey = true, string keyName = "E")
            {
                Ui.Show(key, withKey);
                key.text = keyName;
                SetIcon(icon, iconName);
                text.text = label;
                Place(tag, world);
            }

            public void Hide() => Ui.Show(tag, false);
        }

        static T Add<T>(T e, string classes, VisualElement parent) where T : VisualElement
        {
            foreach (var c in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) e.AddToClassList(c);
            parent?.Add(e);
            return e;
        }
    }
}
