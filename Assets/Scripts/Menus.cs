using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Menu principal, pausa, configuracoes e creditos (GDD §15.1, §15.2). Na cena Titulo (sem Izzy) abre o menu principal
    // sobre a ilustracao; na cidade o SaveGame chama Begin e aqui ficam a entrada no jogo e a pausa.
    [DefaultExecutionOrder(-20)]   // decide antes da Izzy ler os comandos
    public class Menus : MonoBehaviour
    {
        public static bool Playing { get; private set; }        // esta na cidade, com o controle na mao
        public static bool Paused { get; private set; }
        public static bool Open => !Playing || Paused;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = Paused = false; }

        Izzy izzy; SaveGame save; TopDownCamera view;
        VisualElement title;
        Ui.Screen pause, settings, credits;
        bool wasFrozen;
        float pitch, distance;

        void Awake() { Playing = Paused = false; Time.timeScale = 1f; Prefs.Pace(false); }
        void Start() { if (save == null) Loading.Boot(); }   // vindo da cidade o Loading ja esta aberto e chama Prepare

        public bool NeedsTitle => save == null && title == null;

        /// <summary>Carrega e monta a tela inicial embaixo do papel. Cada recurso pronto e um passo; o video andando e o ultimo.</summary>
        public IEnumerator Prepare(Action<float> report)
        {
            var asks = TitleArt.Ask();
            for (float sum = 0f; sum < asks.Length;)
            {
                sum = 0f;
                foreach (var a in asks) sum += a.isDone ? 1f : Mathf.Min(a.progress, 0.99f);
                report(sum / (asks.Length + 1f));
                yield return null;
            }
            BuildTitle();
            for (float t = 0f; t < 4f && !TitleArt.Ready; t += Time.unscaledDeltaTime) yield return null;
            if (!TitleArt.Ready) Debug.LogWarning("[Titulo] O video nao comecou em 4 s, fica a capa ate ele andar.");
            report(1f);
        }

        // A cidade acabou de montar, ainda coberta pela tela de carregamento: Izzy parada e camera um pouco mais perto.
        public void Begin(SaveGame s)
        {
            save = s;
            izzy = GetComponent<Izzy>();
            view = Camera.main != null ? Camera.main.GetComponent<TopDownCamera>() : null;
            if (view != null) { pitch = view.pitch; distance = view.distance; }
            if (!Loading.Busy) { Playing = true; return; }      // Play direto na cidade
            Ui.Fade(Ui.Layer("hud"), false); Ui.Fade(Ui.Layer("world"), false);   // antes do primeiro desenho: nasce escondida
            if (view != null && !Prefs.Now.reduceMotion && Prefs.Now.cameraSway) { view.pitch = pitch * 0.85f; view.distance = distance * 0.8f; }
            izzy.Frozen = true;
        }

        void Update()
        {
            if (NeedsTitle) return;
            if (save == null) Prefs.Pace(idle: !Application.isFocused);
            if (!Loading.Busy && Loading.Trouble is { } why)
            {
                Loading.Trouble = null;
                Ui.Confirm("close", why.title, why.text, "Tentar de novo", save == null ? "Ficar no menu" : "Continuar jogando", save == null ? SaveGame.Again : save.Leave);
            }
            if (save != null && !Playing && !Loading.Busy) Enter();
            Ui.HoldToasts = Open || Interactions.Scene || Dialogue.IsOpen || Ui.Top != null || izzy.Frozen && !izzy.Acting;   // o aviso espera a conversa ou o menu acabar
            if (Playing && !Loading.Busy && !Controls.Listening && Controls.Pause.WasPressedThisFrame())
            {
                if (Paused) { if (Ui.Top == pause.scrim && !Controls.Cancel.WasPressedThisFrame()) Pause(false); }   // Esc ja e o Voltar da tela
                else if (Dialogue.IsOpen || !izzy.Busy) { Pause(true); return; }
            }
            Ui.Tick();
        }

        void Enter()
        {
            Playing = true;
            if (view != null) { view.pitch = pitch; view.distance = distance; }   // a camera volta amortecida
            izzy.Frozen = Ferry.Sailing;   // chegando de barco: quem solta e o barco
        }

        // ---------- HUD: some inteira quando outra tela esta com a Izzy ----------
        void LateUpdate()
        {
            bool on = Playing && !Paused && izzy != null && (!izzy.Frozen || izzy.Acting);
            Ui.Fade(Ui.Layer("hud"), on && !Interactions.Scene);
            Ui.Fade(Ui.Layer("world"), on);
            Ui.Fade(Ui.Layer("toasts"), !Ui.HoldToasts);
        }

        // ---------- menu principal ----------
        void BuildTitle()
        {
            title = Ui.El("layer title-screen", Ui.Layer("screens"));
            TitleArt.Build(title);
            var col = Ui.El("title-screen__col", title);
            var logo = Ui.Text("Whiskers", "logo", col);
            col.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                logo.style.fontSize = Mathf.Min(116f, col.layout.width * 0.215f, col.layout.height * 0.13f);
                col.EnableInClassList("short", col.layout.height < 560f);   // tela muito larga com texto grande
            });
            Ui.Thread(col).AddToClassList("thread--logo");
            var saved = SaveGame.Peek();
            bool broken = SaveGame.Unreadable;
            if (saved != null)
            {
                var b = Ui.Btn("pets", null, () => SaveGame.Enter(false), "btn--big btn--primary", col);
                var t = Ui.El("", b);
                Ui.Text("Continuar", "left", t);
                Ui.Text($"{GameTime.WeekDay(saved.day)}, dia {saved.day} · {GameTime.Name(saved.period).ToLower()}", "caption", t);
            }
            else if (broken)
            {
                var b = Ui.Btn("pets", null, () => { }, "btn--big btn--why", col);
                var t = Ui.El("", b);
                Ui.Text("Continuar", "left", t);
                Ui.Text("O jogo salvo não abre", "caption", t);
                b.SetEnabled(false);
            }
            Ui.Btn("star", "Novo jogo", () => NewGame(saved != null, broken), "btn--big" + (saved != null ? "" : " btn--primary"), col);
            Ui.Btn("settings", "Configurações", ShowSettings, "btn--big", col);
            Ui.Btn("book", "Créditos", ShowCredits, "btn--big", col);
            if (!Application.isConsolePlatform) Ui.Btn("close", "Sair", Quit, "btn--big", col);
            var foot = Ui.El("row title-screen__foot", col);
            Ui.Hint("Submit", "Escolher", foot);
            Ui.Push(title, null);
            Ui.FocusFirst(title);
            if (!Prefs.Now.welcomed) ShowSettings();
        }

        static void NewGame(bool saved, bool broken)
        {
            if (saved) Ui.Confirm("star", "Começar de novo?", "O jogo salvo será apagado: dias, itens, amizades e álbum recomeçam do zero. Não dá pra desfazer.", "Apagar e começar", "Ficar com o meu", () => SaveGame.Enter(true));
            else if (broken) Ui.Confirm("star", "Começar de novo?", "O jogo salvo não abre: está danificado ou é de outra versão. Ele fica guardado numa cópia e um jogo novo começa do zero.", "Começar", "Voltar", () => SaveGame.Enter(true));
            else SaveGame.Enter(true);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- pausa ----------
        public void Pause(bool on)
        {
            if (Paused == on) return;
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            if (on)
            {
                wasFrozen = izzy.Frozen;   // pausou no meio de uma conversa
                izzy.Frozen = true;
                pause ??= BuildPause();
            }
            pause.Show(on);
            if (on) Ui.FocusFirst(pause.body); else izzy.Frozen = wasFrozen;
        }

        Ui.Screen BuildPause()
        {
            var s = Ui.NewScreen("pause", "Pausa", () => Pause(false));
            s.card.AddToClassList("screen--menu");
            Ui.Btn("arrow_right", "Voltar ao jogo", () => Pause(false), "btn--big btn--primary", s.body);
            // conversa no meio: mochila e diario esperam ela acabar
            void Go(Action open) { Pause(false); if (!izzy.Frozen) open(); }
            var bag = Ui.Btn("backpack", "Mochila", () => Go(() => GetComponent<BagScreen>().SetOpen(true)), "btn--big", s.body);
            var book = Ui.Btn("book", "Diário", () => Go(() => GetComponent<Whiskbook>().OpenAt("diario")), "btn--big", s.body);
            Ui.Btn("settings", "Configurações", ShowSettings, "btn--big", s.body);
            Ui.Btn("home", "Salvar e ir para o menu", () => Ui.Confirm("home", "Ir para o menu?", "O jogo é salvo antes. A Izzy recomeça em casa, no mesmo período.", "Salvar e sair", "Continuar jogando", ToTitle), "btn--big", s.body);
            s.scrim.RegisterCallback<GeometryChangedEvent>(_ => { bag.SetEnabled(!wasFrozen); book.SetEnabled(!wasFrozen); });
            return s;
        }

        void ToTitle()
        {
            if (!save.Save()) { Ui.Confirm("close", "Não consegui salvar", "Veja se há espaço livre no aparelho e tente de novo.", "Entendi", "Voltar", () => { }); return; }
            save.Leave();
        }

        // ---------- creditos ----------
        void ShowCredits()
        {
            if (credits == null)
            {
                credits = Ui.NewScreen("book", "Créditos", () => credits.Show(false));
                foreach (var (what, who) in new[] {
                    ("Um jogo de", "lz.fernandes"),
                    ("Letra", "Fredoka, The Fredoka Project Authors (SIL Open Font License 1.1)"),
                    ("Símbolos", "Material Symbols, Google (Apache License 2.0)"),
                    ("Animações de base", "Quaternius (CC0)"),
                    ("Texturas", "Poly Haven (CC0)"),
                    ("Música e sons", "Gerados com ACE-Step 1.5 e MOSS-SoundEffect 2.0. Passos na grama: Fantozzi (CC0)"),
                    ("Feito com", "Unity e Blender") })
                {
                    var c = Ui.El("card card--dim option card--read", credits.body); c.focusable = true;
                    Ui.Text(what, "strong option__name", c); Ui.Text(who, "body grow", c);
                }
            }
            credits.Show(true);
            Ui.FocusFirst(credits.body);
        }

        // ---------- configuracoes ----------
        static readonly (string id, string name)[] Tabs = { ("texto", "Texto e falas"), ("conforto", "Conforto"), ("som", "Som e tela"), ("controles", "Controles") };
        int tab;
        Button ready;
        VisualElement tabs, sample;
        Label note;

        public void ShowSettings()
        {
            if (settings == null)
            {
                settings = Ui.NewScreen("settings", "Configurações", CloseSettings);
                settings.card.AddToClassList("screen--tall");
                tabs = Ui.El("tabs");
                settings.card.Insert(2, tabs);
                Ui.Key("TabPrevious", tabs);
                for (int i = 0; i < Tabs.Length; i++) { int k = i; var b = Ui.Btn(null, Tabs[i].name, () => Tab(k), "tab", tabs); b.focusable = false; }
                Ui.Key("TabNext", tabs);
                note = Ui.Text("", "caption settings__note");
                settings.card.Insert(settings.card.IndexOf(settings.foot), note);
                ready = Ui.Btn("check", "Tudo certo", CloseSettings, "btn--primary");
                settings.foot.Insert(0, ready);
                settings.scrim.schedule.Execute(() =>
                {
                    if (!settings.Visible || Controls.Listening || !settings.scrim.enabledInHierarchy) return;
                    if (Controls.TabNext.WasPressedThisFrame()) Tab((tab + 1) % Tabs.Length);
                    else if (Controls.TabPrevious.WasPressedThisFrame()) Tab((tab + Tabs.Length - 1) % Tabs.Length);
                }).Every(0);
            }
            // primeira vez: as mesmas opcoes, antes de qualquer cena; fechar ja vale como resposta
            bool first = !Prefs.Now.welcomed;
            settings.title.text = first ? "Antes de começar" : "Configurações";
            Ui.Show(ready, first);
            settings.Show(true);
            Tab(tab);
        }

        void CloseSettings()
        {
            if (!Prefs.Now.welcomed) { Prefs.Now.welcomed = true; Prefs.Save(); }
            settings.Show(false);
        }

        void Tab(int k)
        {
            if (tab != k) Sound.Ui("ui_aba");
            tab = k;
            int i = 0;
            tabs.Query<Button>().ForEach(b => b.EnableInClassList("tab--on", i++ == k));
            settings.body.Clear();
            note.text = "";
            var p = Prefs.Now;
            string[] onOff = { "Não", "Sim" };
            switch (Tabs[k].id)
            {
                case "texto":
                    Row("Tamanho da interface", "Aumenta menus, avisos e textos do jogo.", new[] { "100%", "125%", "150%" }, () => (p.uiScale - 100) / 25, v => p.uiScale = 100 + v * 25);
                    Row("Tamanho das falas", "Só as conversas e os balões.", new[] { "100%", "125%", "150%" }, () => (p.subtitleScale - 100) / 25, v => p.subtitleScale = 100 + v * 25);
                    Row("Fundo das falas", "Quanto o cenário aparece atrás do texto.", new[] { "Leve", "Médio", "Cheio" }, () => p.subtitleBack, v => p.subtitleBack = v);
                    Flip("Mostrar quem fala", "Nome e inicial de quem está falando.", () => p.speakerName, v => p.speakerName = v);
                    Row("Velocidade do texto", "Rapidez com que a fala aparece.", new[] { "Devagar", "Normal", "Rápida", "Na hora" }, () => p.textSpeed, v => p.textSpeed = v);
                    Flip("Avançar sozinho", "A conversa segue depois do tempo de leitura. Escolhas sempre esperam.", () => p.autoAdvance, v => p.autoAdvance = v);
                    Flip("Contraste alto", "Texto preto, papel mais claro e contornos fortes.", () => p.highContrast, v => p.highContrast = v);
                    sample = Ui.El("card talk__card talk__card--sample", settings.body);
                    var who = Ui.El("talk__who", sample);
                    Ui.Text("D", "avatar", who); Ui.Text("Dona Cida", "strong", who);
                    Ui.Text("É assim que as falas vão aparecer.", "talk__text", sample);
                    PaintSample();
                    break;
                case "conforto":
                    Row("Sensibilidade da câmera", "Modo foto: mouse e analógico direito.", new[] { "50%", "75%", "100%", "125%", "150%", "200%" }, () => Mathf.Max(0, Array.IndexOf(Sens, p.sensitivity)), v => p.sensitivity = Sens[v]);
                    Flip("Inverter câmera na vertical", "Empurrar para cima olha para baixo.", () => p.invertY, v => p.invertY = v);
                    Flip("Balanço da câmera", "Respiração leve, giro lento ao ver de perto e movimento da tela inicial.", () => p.cameraSway, v => p.cameraSway = v);
                    Flip("Reduzir animações", "Telas aparecem na hora e a tela inicial fica parada.", () => p.reduceMotion, v => p.reduceMotion = v);
                    Flip("Brilho das luzes", "Halo suave em janelas, lampiões e velas.", () => p.glow, v => p.glow = v);
                    Flip("Foco suave", "Desfoca o fundo ao fotografar gatos, conversar e entregar. Andando, tudo fica nítido.", () => p.softFocus, v => p.softFocus = v);
                    Flip("Dicas sempre visíveis", "Mantém os atalhos na tela, mesmo andando.", () => p.hintsAlways, v => p.hintsAlways = v);
                    Row("Pegadas da missão", "Mostram no chão o caminho da missão acompanhada. Sem elas, siga pelo mapa e pelo texto.", new[] { "Desligadas", "Curtas", "Completas" }, () => p.trail, v => p.trail = v);
                    Row("Correr", "", HoldOr, () => p.runToggle ? 1 : 0, v => p.runToggle = v == 1);
                    Row("Agachar", "", HoldOr, () => p.crouchToggle ? 1 : 0, v => p.crouchToggle = v == 1);
                    Row("Cuidar do gato", "Banho e consulta nos balcões.", HoldOr, () => p.careToggle ? 1 : 0, v => p.careToggle = v == 1);
                    break;
                case "som":
                    var steps = new string[11]; for (int n = 0; n < 11; n++) steps[n] = n * 10 + "%";
                    Row("Volume geral", "Todos os sons do jogo.", steps, () => p.volume / 10, v => p.volume = v * 10);
                    Row("Música", "A trilha de cada lugar.", steps, () => p.music / 10, v => p.music = v * 10);
                    Row("Efeitos", "Passos, objetos e brinquedos.", steps, () => p.effects / 10, v => p.effects = v * 10);
                    Row("Ambiente", "Vento, mar, pássaros e a fonte da praça.", steps, () => p.ambience / 10, v => p.ambience = v * 10);
                    Row("Interface", "Toques dos menus e avisos.", steps, () => p.ui / 10, v => p.ui = v * 10);
                    Row("Vozes dos gatos", "Miados e ronronados.", steps, () => p.voice / 10, v => p.voice = v * 10);
                    if (!Application.isConsolePlatform) Flip("Sincronização vertical", "Acompanha o monitor: imagem sem cortes e menos trabalho para a placa de vídeo.", () => p.vsync, v => p.vsync = v);
                    if (!Application.isConsolePlatform) Flip("Tela cheia", "Janela sem borda do tamanho do monitor.", () => p.fullscreen, v => p.fullscreen = v);
                    break;
                case "controles": BuildKeys(); break;
            }
            if (Tabs[k].id != "controles") Ui.Btn(null, "Restaurar padrões", () => Ui.Confirm("settings", "Restaurar opções?", "Texto, conforto, som e tela voltam ao padrão. As teclas continuam como estão.", "Restaurar", "Manter as minhas", () => { Prefs.Restore(); Tab(tab); }), "", settings.body);
            Ui.FocusFirst(settings.body);
        }

        static readonly int[] Sens = { 50, 75, 100, 125, 150, 200 };
        static readonly string[] HoldOr = { "Segurar", "Alternar" };

        void PaintSample() => Ui.Show(sample.Q(className: "talk__who"), Prefs.Now.speakerName);

        void Flip(string name, string about, Func<bool> get, Action<bool> set) => Row(name, about, new[] { "Não", "Sim" }, () => get() ? 1 : 0, v => set(v == 1));

        // Uma linha de opcao: esquerda/direita trocam, confirmar vai pra proxima, mouse clica na linha ou nas setas.
        void Row(string name, string about, string[] values, Func<int> get, Action<int> set)
        {
            Label value = null;
            void Go(int d)
            {
                int n = values.Length;
                set((get() + d + n) % n);
                Sound.Ui("ui_foco");
                value.text = values[get()];
                Prefs.Save();
                if (tab == 0) PaintSample();
            }
            var b = Ui.Btn(null, null, () => Go(1), "option", settings.body);
            Ui.Text(name, "strong option__name", b);
            Ui.El("grow", b);
            var prev = Ui.Icon("arrow_left", "icon--s option__arrow", b); prev.pickingMode = PickingMode.Position;
            value = Ui.Text(values[get()], "option__value", b);
            var next = Ui.Icon("arrow_right", "icon--s option__arrow", b);
            prev.RegisterCallback<PointerDownEvent>(e => { e.StopImmediatePropagation(); Go(-1); }, TrickleDown.TrickleDown);
            b.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction is not (NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right)) return;
                Go(e.direction == NavigationMoveEvent.Direction.Left ? -1 : 1);
                b.focusController.IgnoreEvent(e);
                e.StopPropagation();
            });
            b.RegisterCallback<FocusInEvent>(_ => note.text = about);
        }

        // ---------- troca de teclas ----------
        static readonly (string action, int part, string label)[] Rows =
        {
            ("Move", 1, "Andar para cima"), ("Move", 2, "Andar para baixo"), ("Move", 3, "Andar para a esquerda"), ("Move", 4, "Andar para a direita"),
            ("Interact", 0, "Interagir"), ("Sprint", 0, "Correr"), ("Crouch", 0, "Agachar"),
            ("QuickItem", 0, "Usar item rápido"), ("QuickPrevious", 0, "Item rápido anterior"), ("QuickNext", 0, "Próximo item rápido"),
            ("Inventory", 0, "Mochila"), ("Phone", 0, "Celular"), ("Journal", 0, "Diário"), ("Map", 0, "Mapa"), ("Photo", 0, "Câmera fotográfica"), ("Inspect", 0, "Ver de perto"), ("Lantern", 0, "Lanterna"), ("Pause", 0, "Pausar"),
            ("Shoot", 0, "Câmera: fotografar"), ("Post", 0, "Câmera: publicar"), ("ZoomIn", 0, "Câmera: aproximar"), ("ZoomOut", 0, "Câmera: afastar"),
        };
        public static string NameOf(string action) => Array.Find(Rows, r => r.action == action).label ?? action;

        void BuildKeys()
        {
            const string About = "Escolha um comando e aperte a tecla nova. Nos menus, navegar, escolher e voltar não mudam.";
            note.text = About;
            var head = Ui.El("row bind bind--head", settings.body);
            Ui.Text("Comando", "caption grow", head); Ui.Text("Teclado", "caption bind__col", head); Ui.Text("Controle", "caption bind__col", head);
            foreach (var (name, part, label) in Rows)
            {
                var a = InputSystem.actions.FindAction(name);
                var row = Ui.El("row bind", settings.body);
                Ui.Text(label, "strong grow", row);
                for (int c = 0; c < 2; c++)
                {
                    bool pad = c == 1;
                    if (pad && part > 0) { Ui.PaintKey(Ui.Text("", "key bind__fixed", Ui.El("bind__col", row)), Controls.Glyph("<Gamepad>/leftStick")); continue; }   // analogico e fixo
                    int index = part > 0 ? part : Controls.Binding(a, pad);
                    Label k = null;
                    var b = Ui.Btn(null, null, () =>
                    {
                        Ui.PaintKey(k, "...");
                        note.text = pad ? "Aperte o botão novo no controle. Para desistir, espere 6 segundos." : "Aperte a tecla nova. Esc desiste.";
                        Controls.Rebind(a, index, pad, taken =>
                        {
                            Repaint();
                            note.text = taken == null ? About : taken == "" ? $"{label}: trocado." : $"{label}: trocado. {NameOf(taken)} ficou com a tecla antiga.";
                        });
                    }, "bind__col bind__btn", row);
                    k = Ui.Text("", "key", b);
                    b.userData = (Action)(() => Ui.PaintKey(k, Controls.Glyph(a.bindings[index].effectivePath)));
                    ((Action)b.userData)();
                }
            }
            Ui.Btn(null, "Restaurar padrões", () => Ui.Confirm("settings", "Restaurar controles?", "Todas as teclas e botões voltam ao padrão.", "Restaurar", "Manter os meus", () => { Controls.ResetBindings(); Repaint(); note.text = "Controles no padrão."; }), "", settings.body);
        }

        void Repaint() => settings.body.Query<Button>(className: "bind__btn").ForEach(b => ((Action)b.userData)());
    }
}
