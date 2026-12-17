using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Tela de cuidado (GDD §8.1 passo 3 Tratar, §15.1 "Cuidado do gato", §16.4 mini-games de cuidado).
    // Aberta pela porta de casa com um gato no colo. Cada cuidado = segurar o botao ate encher:
    // mouse/toque segurando em cima, ou controle/teclado segurando A/Enter com o botao focado.
    public class CareMenu : MonoBehaviour
    {
        public float holdSeconds = 2f;

        public bool IsOpen => cat != null;

        Izzy izzy;
        StreetCat cat;
        float progress;
        string doing, pointerOn;
        bool released; // o A que abriu a tela nao conta como segurar

        Inventory inv;
        Ui.Screen screen;
        VisualElement health;
        Button closeBtn;

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            inv = GetComponent<Inventory>();
        }

        void Start()
        {
            screen = Ui.NewScreen("pets", "");
            screen.card.style.width = 720;
            health = Ui.Chip("healing", "", "chip--rose");
            screen.head.Add(health);
            Ui.Text("Segure o botão até encher. Soltar no meio recomeça.", "caption grow", screen.foot);
            closeBtn = Ui.Btn("close", "Fechar", Close, "", screen.foot);
        }

        // Cada cuidado gasta o item certo (GDD §8.1 d: tratar com itens corretos do inventario).
        static string ItemFor(string action) => action == "banho" ? "shampoo" : "curativo";

        public void Open(StreetCat c)
        {
            cat = c;
            progress = 0f;
            doing = null;
            released = false;
            izzy.Frozen = true;
            screen.Show(true);
            Refresh();
        }

        public void Close()
        {
            cat = null;
            izzy.Frozen = false;
            screen.Show(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Close(); return; }

            // Qual cuidado esta sendo segurado: ponteiro em cima, ou botao focado + A/Enter/Espaco seguro.
            string held = pointerOn;
            bool submitHeld = (pad != null && pad.buttonSouth.isPressed) || (kb != null && (kb.enterKey.isPressed || kb.spaceKey.isPressed));
            if (!submitHeld) released = true;
            if (held == null && submitHeld && released && screen.body.focusController?.focusedElement is VisualElement f) held = f.userData as string;

            if (held != null && (doing == null || doing == held))
            {
                doing = held;
                progress += Time.unscaledDeltaTime / holdSeconds;
                if (progress >= 1f) { progress = 0f; doing = null; pointerOn = null; Apply(held); if (IsOpen) Refresh(); return; }
            }
            else if (held == null && doing != null) { doing = null; progress = 0f; }

            foreach (var b in screen.body.Children())
                Ui.Fill(b.Q(className: "hold__fill"), (string)b.userData == doing ? progress : 0f);
        }

        // Aplica o cuidado direto (usado ao completar o segurar; tambem serve pra teste automatico).
        public void Apply(string action)
        {
            if (inv != null && !inv.Take(ItemFor(action))) { Debug.Log($"[Care] sem {ItemFor(action)}"); return; }
            if (action == "banho") cat.Clean();
            else if (action == "curativo") cat.Heal();
            Debug.Log($"[Care] {cat.catName}: {action} -> {cat.HealthLabel}");
            if (cat.Healthy) Close();
        }

        void Refresh()
        {
            screen.title.text = $"Cuidar da {cat.catName}";
            Ui.SetChip(health, cat.HealthLabel);
            screen.body.Clear();
            if (cat.dirty) HoldButton("banho", "water_drop", "Dar banho", "pet shop ou no veterinário");
            if (cat.hurt) HoldButton("curativo", "healing", "Fazer curativo", "veterinário");
            Button first = null;
            foreach (var b in screen.body.Children()) if (b.enabledSelf) { first = (Button)b; break; }
            var target = first ?? closeBtn;
            target.schedule.Execute(() => target.Focus());
        }

        void HoldButton(string action, string icon, string label, string where)
        {
            var item = Items.Get(ItemFor(action));
            int n = inv != null ? inv.Count(item.id) : 1;
            var b = Ui.Btn(null, null, null, "hold", screen.body);
            b.userData = action;
            Ui.El("hold__fill", b);
            Ui.Icon(icon, "", b);
            var col = Ui.El("grow", b);
            Ui.Text(label, "title", col);
            Ui.Text(n > 0 ? $"Usa 1 {item.name.ToLower()} (tem {n})" : $"Sem {item.name.ToLower()}: compre no {where}", "caption", col);
            b.SetEnabled(n > 0);
            // TrickleDown: o Button captura o ponteiro e nao deixaria esses eventos chegarem aqui.
            b.RegisterCallback<PointerDownEvent>(_ => pointerOn = action, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => pointerOn = null, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerLeaveEvent>(_ => pointerOn = null);
        }
    }
}
