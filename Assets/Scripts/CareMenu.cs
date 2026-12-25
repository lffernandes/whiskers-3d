using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Tela de cuidado (GDD §8.1 passo 3 Tratar, §15.1 "Cuidado do gato", §16.4 mini-games de cuidado).
    // Cada lugar trata uma coisa (pedido do autor, 17/12): banho no pet shop (sujeira leve tambem na bacia de casa, CatCorner), gato doente so no veterinario (que tambem
    // cuida de ferida). Servico e' pago. Ferimento com item da mochila e pela roda, com o gato fora da caixa (Interactions).
    // Aberta com um gato na caixa, no balcao. Cada cuidado = segurar o botao ate encher:
    // mouse/toque segurando em cima, ou controle/teclado segurando A/Enter com o botao focado.
    public class CareMenu : MonoBehaviour
    {
        public enum Place { PetShop, Veterinario }

        public float holdSeconds = 2f;
        public int bathPrice = 15;
        public int vetPrice = 30;

        public bool IsOpen => cat != null;

        Izzy izzy;
        StreetCat cat;
        Place place;
        float progress;
        string doing, pointerOn, lastHeld, tapped;
        bool released; // o A que abriu a tela nao conta como segurar

        Inventory inv;
        Ui.Screen screen;
        VisualElement health;
        Label howTo;
        bool going;   // modo alternar: um toque comeca, outro para

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            inv = GetComponent<Inventory>();
        }

        void Start()
        {
            screen = Ui.NewScreen("pets", "", Close);
            screen.card.AddToClassList("screen--menu");
            health = Ui.Chip("healing", "", "chip--rose");
            screen.head.Add(health);
            howTo = Ui.Text("", "caption");
            screen.card.Insert(screen.card.IndexOf(screen.foot), howTo);
        }

        // O que este lugar consegue resolver no gato.
        public static bool CanTreat(Place p, StreetCat c) =>
            p == Place.PetShop ? c.dirty : c.injury > Injury.Nenhum || c.sick;

        public void Open(StreetCat c, Place where)
        {
            cat = c;
            place = where;
            progress = 0f;
            doing = null;
            released = false; going = false; lastHeld = null;
            howTo.text = Prefs.Now.careToggle ? "Confirme para começar. Confirmar de novo para." : "Segure o botão até encher. Soltar no meio recomeça.";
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
            // Qual cuidado esta sendo segurado: ponteiro em cima, ou botao focado + A/Enter/Espaco seguro.
            string held = pointerOn;
            bool submitHeld = Controls.Submit.IsPressed();
            if (!submitHeld) released = true;
            if (held == null && submitHeld && released && screen.body.focusController?.focusedElement is VisualElement f) held = f.userData as string;
            if (Prefs.Now.careToggle)
            {
                bool tap = held != null && lastHeld == null;
                lastHeld = held;
                if (tap) { going = !going; tapped = held; }
                held = going ? tapped : null;
            }

            if (held != null && (doing == null || doing == held))
            {
                doing = held;
                progress += Time.unscaledDeltaTime / holdSeconds;
                if (progress >= 1f) { progress = 0f; doing = null; pointerOn = null; going = false; Apply(held); if (IsOpen) Refresh(); return; }
            }
            else if (held == null && doing != null) { doing = null; progress = 0f; }

            foreach (var b in screen.body.Children())
                if (b.userData is string a) Ui.Fill(b.Q(className: "hold__fill"), a == doing ? progress : 0f);
        }

        // Aplica o cuidado direto (usado ao completar o segurar; tambem serve pra teste automatico).
        public void Apply(string action)
        {
            int price = Price(action);
            if (price > 0)
            {
                if (inv == null || inv.Money < price) { Debug.Log($"[Care] sem dinheiro pra {action}"); return; }
                inv.Money -= price;
            }
            if (action == "banho") { cat.Clean(); Sound.Play("agua", 0.85f); }
            else if (action == "consulta") { cat.Cure(); Sound.Play("gaze", 0.77f); }
            Debug.Log($"[Care] {cat.catName}: {action} -> {cat.HealthLabel}");
            if (!CanTreat(place, cat)) Close();
        }

        int Price(string action) => action == "banho" ? bathPrice : action == "consulta" ? vetPrice : 0;

        void Refresh()
        {
            screen.title.text = place == Place.PetShop ? $"Banho da {cat.catName}" : $"Consulta da {cat.catName}";
            Ui.SetIcon(screen.head.Q(className: "icon"), place == Place.PetShop ? "water_drop" : "medical_services");
            Ui.SetChip(health, cat.HealthLabel);
            screen.body.Clear();
            int money = inv != null ? inv.Money : 0;
            switch (place)
            {
                case Place.PetShop:
                    if (cat.dirty) HoldButton("banho", "water_drop", $"Dar banho · R$ {bathPrice}", money >= bathPrice ? "Banho com secador no pet shop" : $"Falta dinheiro (tem R$ {money})", money >= bathPrice);
                    break;
                case Place.Veterinario:
                    if (CanTreat(place, cat)) HoldButton("consulta", "medical_services", $"Consulta · R$ {vetPrice}", money >= vetPrice ? "Exame, remédio e curativo, tudo aqui" : $"Falta dinheiro (tem R$ {money})", money >= vetPrice);
                    break;
            }
            // O que este lugar nao resolve: diz pra onde levar (guia o jogador sem popup).
            if (place != Place.PetShop && cat.dirty) Pending("water_drop", cat.dirt == Dirt.Leve ? "Um pouco suja: banho em casa ou no pet shop" : "Muito suja: banho só no pet shop");
            if (place != Place.Veterinario && cat.sick) Pending("medical_services", "Doente: leve ao veterinário, na cidade");
            Button first = null;
            foreach (var b in screen.body.Children()) if (b is Button bt && bt.enabledSelf) { first = bt; break; }
            var target = first;
            target?.schedule.Execute(() => target.Focus());
        }

        void Pending(string icon, string text)
        {
            var c = Ui.Chip(icon, text, "chip--lilac", screen.body);
            c.style.alignSelf = Align.FlexStart;
            c.style.marginBottom = 8;
        }

        void HoldButton(string action, string icon, string label, string detail, bool enabled)
        {
            var b = Ui.Btn(null, null, null, "hold", screen.body);
            b.userData = action;
            Ui.El("hold__fill", b);
            Ui.Icon(icon, "", b);
            var col = Ui.El("grow", b);
            Ui.Text(label, "title", col);
            Ui.Text(detail, "caption", col);
            b.SetEnabled(enabled);
            // TrickleDown: o Button captura o ponteiro e nao deixaria esses eventos chegarem aqui.
            b.RegisterCallback<PointerDownEvent>(_ => pointerOn = action, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => pointerOn = null, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerLeaveEvent>(_ => pointerOn = null);
        }
    }
}
