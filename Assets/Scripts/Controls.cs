using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Todos os comandos do jogo, por intencao (GDD §4.2.3, §15.2). As acoes e as teclas padrao moram em
    // Assets/InputSystem_Actions.inputactions; o que o jogador trocou fica em Prefs. Ninguem le tecla direto.
    // Mapa UI (navegar, confirmar, voltar) e fixo: nenhuma troca consegue trancar o jogador num menu.
    public static class Controls
    {
        public static InputAction Move, Look, Interact, Sprint, Crouch, QuickItem, QuickPrevious, QuickNext, Inventory, Phone, Journal, Map, Photo, Inspect, Lantern, Pause;
        public static InputAction Shoot, Post, ZoomIn, ZoomOut;
        public static InputAction Navigate, Submit, Cancel, TabPrevious, TabNext;

        /// <summary>Ultimo aparelho usado: decide os simbolos mostrados.</summary>
        public static bool UsingPad { get; private set; }
        /// <summary>Trocou de aparelho ou de tecla: quem mostra comando se atualiza.</summary>
        public static event Action Changed;
        /// <summary>Esperando a tecla nova na tela de controles.</summary>
        public static bool Listening => rebind != null || Time.frameCount <= listenedFrame + 1;

        static InputActionRebindingExtensions.RebindingOperation rebind;
        static int listenedFrame = -9;
        static readonly Dictionary<string, InputAction> byName = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Changed = null; UsingPad = false; listenedFrame = -9;
            rebind?.Dispose(); rebind = null;
            var asset = InputSystem.actions;
            byName.Clear();
            foreach (var map in asset.actionMaps) foreach (var a in map.actions) byName[a.name] = a;
            Move = byName["Move"]; Look = byName["Look"]; Interact = byName["Interact"]; Sprint = byName["Sprint"]; Crouch = byName["Crouch"];
            QuickItem = byName["QuickItem"]; QuickPrevious = byName["QuickPrevious"]; QuickNext = byName["QuickNext"];
            Inventory = byName["Inventory"]; Phone = byName["Phone"]; Journal = byName["Journal"]; Map = byName["Map"]; Photo = byName["Photo"];
            Inspect = byName["Inspect"]; Lantern = byName["Lantern"]; Pause = byName["Pause"];
            Shoot = byName["Shoot"]; Post = byName["Post"]; ZoomIn = byName["ZoomIn"]; ZoomOut = byName["ZoomOut"];
            Navigate = byName["Navigate"]; Submit = byName["Submit"]; Cancel = byName["Cancel"]; TabPrevious = byName["TabPrevious"]; TabNext = byName["TabNext"];
            asset.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(Prefs.Now.bindings)) asset.LoadBindingOverridesFromJson(Prefs.Now.bindings);
            asset.Enable();
            InputSystem.onActionChange -= OnAction;
            InputSystem.onActionChange += OnAction;
        }

        static void OnAction(object o, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || o is not InputAction a || a.activeControl == null) return;
            var d = a.activeControl.device;
            if (d is Mouse && (a == Look || a.name == "Point")) return;   // esbarrar no mouse nao troca os simbolos
            bool pad = d is Gamepad;
            if (!pad && d is not Keyboard && d is not Mouse || pad == UsingPad) return;
            UsingPad = pad;
            Cursor.visible = !pad;
            Changed?.Invoke();
        }

        /// <summary>Confirmar fora dos botoes da tela (roda, mira, fala): interagir ou confirmar.</summary>
        public static bool Confirm => Interact.WasPressedThisFrame() || Submit.WasPressedThisFrame();

        // ---------- direcao em passos (roda, listas): um passo por empurrao, sem repetir segurando ----------
        static Vector2 lastDir, step; static int stepFrame = -1;
        public static Vector2 Direction { get { var m = Move.ReadValue<Vector2>(); var n = Navigate.ReadValue<Vector2>(); return m.sqrMagnitude >= n.sqrMagnitude ? m : n; } }
        public static Vector2 Step
        {
            get
            {
                if (stepFrame == Time.frameCount) return step;
                bool stale = stepFrame < Time.frameCount - 1;   // ninguem lia: o que ja estava apertado nao conta
                stepFrame = Time.frameCount;
                var d = Direction; if (d.magnitude < 0.6f) d = Vector2.zero;
                step = !stale && d != Vector2.zero && (lastDir == Vector2.zero || Vector2.Angle(d, lastDir) > 30f) ? d : Vector2.zero;
                lastDir = d;
                return step;
            }
        }

        // ---------- simbolos ----------
        static readonly Dictionary<string, string> keyNames = new()
        {
            ["escape"] = "Esc", ["tab"] = "Tab", ["enter"] = "Enter", ["numpadEnter"] = "Enter", ["space"] = "Espaço", ["leftShift"] = "Shift", ["rightShift"] = "Shift dir.",
            ["leftCtrl"] = "Ctrl", ["rightCtrl"] = "Ctrl dir.", ["leftAlt"] = "Alt", ["rightAlt"] = "Alt Gr", ["backspace"] = "Apagar", ["delete"] = "Del", ["insert"] = "Ins", ["home"] = "Home", ["end"] = "End",
            ["pageUp"] = "PgUp", ["pageDown"] = "PgDn", ["capsLock"] = "Caps", ["upArrow"] = "@arrow_up", ["downArrow"] = "@arrow_down", ["leftArrow"] = "@arrow_left", ["rightArrow"] = "@arrow_right",
        };
        // na ordem: Xbox, PlayStation, Switch. "@" = icone em Resources/Icons
        static readonly Dictionary<string, string[]> padNames = new()
        {
            ["buttonSouth"] = new[] { "A", "@pad_cross", "B" }, ["buttonEast"] = new[] { "B", "@pad_circle", "A" }, ["buttonWest"] = new[] { "X", "@pad_square", "Y" }, ["buttonNorth"] = new[] { "Y", "@pad_triangle", "X" },
            ["leftShoulder"] = new[] { "LB", "L1", "L" }, ["rightShoulder"] = new[] { "RB", "R1", "R" }, ["leftTrigger"] = new[] { "LT", "L2", "ZL" }, ["rightTrigger"] = new[] { "RT", "R2", "ZR" },
            ["start"] = new[] { "Menu", "Options", "+" }, ["select"] = new[] { "View", "Create", "-" }, ["leftStickPress"] = new[] { "LS", "L3", "LS" }, ["rightStickPress"] = new[] { "RS", "R3", "RS" },
            ["dpad/up"] = new[] { "@pad_up" }, ["dpad/down"] = new[] { "@pad_down" }, ["dpad/left"] = new[] { "@pad_left" }, ["dpad/right"] = new[] { "@pad_right" },
            ["leftStick"] = new[] { "Analógico esq." }, ["rightStick"] = new[] { "Analógico dir." },
        };

        static int Family
        {
            get
            {
                var pad = Gamepad.current;
                if (pad == null) return 0;
                if (pad is UnityEngine.InputSystem.DualShock.DualShockGamepad) return 1;
                return pad.layout.Contains("Switch") || pad.layout.Contains("NPad") ? 2 : 0;
            }
        }

        /// <summary>Texto da tecla ou botao de um caminho ("@nome" = icone).</summary>
        public static string Glyph(string path)
        {
            if (string.IsNullOrEmpty(path)) return "?";
            int cut = path.IndexOf('/');
            string control = path[(cut + 1)..];
            if (path.StartsWith("<Gamepad>")) return padNames.TryGetValue(control, out var n) ? n[Mathf.Min(Family, n.Length - 1)] : control;
            if (keyNames.TryGetValue(control, out var k)) return k;
            // o nome impresso na tecla muda com o layout (ABNT, AZERTY)
            var key = InputSystem.FindControl(path);
            string s = key != null ? key.displayName : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            return s.Length == 1 ? s.ToUpperInvariant() : s;
        }

        /// <summary>Primeira tecla/botao da acao no aparelho pedido.</summary>
        public static int Binding(InputAction a, bool pad)
        {
            for (int i = 0; i < a.bindings.Count; i++)
                if (!a.bindings[i].isComposite && a.bindings[i].effectivePath.StartsWith("<Gamepad>") == pad) return i;
            return -1;
        }

        public static string Glyph(InputAction a, bool pad) { int i = Binding(a, pad); return i < 0 ? "?" : Glyph(a.bindings[i].effectivePath); }
        /// <summary>Simbolo da acao no aparelho em uso agora.</summary>
        public static string GlyphOf(string action) => byName.TryGetValue(action, out var a) ? Glyph(a, UsingPad) : action;

        static readonly Dictionary<string, string> iconWords = new()
        {
            ["@pad_cross"] = "Xis", ["@pad_circle"] = "Círculo", ["@pad_square"] = "Quadrado", ["@pad_triangle"] = "Triângulo",
            ["@pad_up"] = "Direcional para cima", ["@pad_down"] = "Direcional para baixo", ["@pad_left"] = "Direcional para a esquerda", ["@pad_right"] = "Direcional para a direita",
            ["@arrow_up"] = "Seta para cima", ["@arrow_down"] = "Seta para baixo", ["@arrow_left"] = "Seta para a esquerda", ["@arrow_right"] = "Seta para a direita",
        };
        /// <summary>Nome por extenso, pra caber no meio de uma frase.</summary>
        public static string Word(string glyph) => iconWords.TryGetValue(glyph, out var w) ? w : glyph;
        /// <summary>Troca "{Crouch}" pela tecla atual: texto do jogo nunca cita tecla fixa.</summary>
        public static string Fill(string text) => text == null || text.IndexOf('{') < 0 ? text : Regex.Replace(text, @"\{(\w+)\}", m => byName.ContainsKey(m.Groups[1].Value) ? Word(GlyphOf(m.Groups[1].Value)) : m.Value);

        // ---------- troca de teclas ----------
        /// <summary>Espera a proxima tecla (ou botao) e troca. done(null) = desistiu; done(nome) = a acao que ficou com a tecla antiga ("" = nenhuma).</summary>
        public static void Rebind(InputAction action, int index, bool pad, Action<string> done)
        {
            if (rebind != null) return;
            string before = action.bindings[index].effectivePath;
            action.actionMap.Disable();
            void End(string result)
            {
                rebind.Dispose(); rebind = null;
                listenedFrame = Time.frameCount;   // o Esc que desistiu nao fecha a tela
                action.actionMap.Enable();
                done(result);
            }
            rebind = action.PerformInteractiveRebinding(index)
                .WithControlsHavingToMatchPath(pad ? "<Gamepad>" : "<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey").WithControlsExcluding("<Keyboard>/leftMeta").WithControlsExcluding("<Keyboard>/rightMeta").WithControlsExcluding("<Keyboard>/contextMenu")
                .WithControlsExcluding("<Gamepad>/leftStick").WithControlsExcluding("<Gamepad>/rightStick")
                .WithExpectedControlType("Button").WithCancelingThrough("<Keyboard>/escape").WithTimeout(6f).OnMatchWaitForAnother(0.05f)
                .WithMatchingEventsBeingSuppressed()
                .OnCancel(_ => End(null))
                .OnComplete(_ => { string swapped = Swap(action, index, before); Store(); End(swapped); });
            rebind.Start();
        }

        /// <summary>Tecla ja usada por outra acao do mesmo grupo: as duas trocam, nenhuma fica sem tecla.</summary>
        public static string Swap(InputAction action, int index, string before)
        {
            string now = action.bindings[index].effectivePath;
            if (now == before) return "";
            foreach (var other in action.actionMap.actions)
                for (int i = 0; i < other.bindings.Count; i++)
                {
                    if (other == action && i == index || other.bindings[i].isComposite || other.bindings[i].effectivePath != now) continue;
                    other.ApplyBindingOverride(i, before);
                    return other.name;
                }
            return "";
        }

        public static void ResetBindings() { InputSystem.actions.RemoveAllBindingOverrides(); Store(); }
        static void Store() { Prefs.Now.bindings = InputSystem.actions.SaveBindingOverridesAsJson(); Prefs.Save(); Changed?.Invoke(); }
    }
}
