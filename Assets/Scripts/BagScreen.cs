using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Tela da mochila: secoes a esquerda, o item em foco a direita com o que da pra fazer com ele. As regras sao do Inventory.
    [RequireComponent(typeof(Inventory))]
    public class BagScreen : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        Izzy izzy; Inventory inv;
        Ui.Screen screen;
        VisualElement list, detail;
        string selected = "racao";

        void Awake() { izzy = GetComponent<Izzy>(); inv = GetComponent<Inventory>(); }

        void Update()
        {
            if (Controls.Inventory.WasPressedThisFrame() && (IsOpen ? !Controls.Listening : !izzy.Busy)) SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            if (screen == null) Build();
            IsOpen = open;
            izzy.Frozen = open;
            if (open) { if (inv.Owned(selected) == 0) selected = inv.Quick; Refresh(); }
            screen.Show(open);
            if (open) Sound.Ui("ui_mochila");
        }

        void Build()
        {
            screen = Ui.NewScreen("backpack", "Mochila", () => SetOpen(false));
            screen.head.Add(Ui.Chip("payments", "", "chip--honey"));
            screen.card.AddToClassList("screen--tall"); screen.card.AddToClassList("screen--bag");
            // a lista rola; o detalhe fica parado ao lado
            var row = Ui.El("row bag");
            screen.card.Insert(screen.card.IndexOf(screen.body), row);
            screen.body.AddToClassList("bag__list");
            row.Add(screen.body);
            list = screen.body;
            detail = Ui.Scroll(row, "card card--dim detail");
        }

        void Refresh()
        {
            Ui.SetChip(screen.head.Q(className: "chip"), $"R$ {inv.Money}");
            list.Clear();
            Button focus = null;
            foreach (Items.Category c in System.Enum.GetValues(typeof(Items.Category)))
            {
                VisualElement grid = null;
                foreach (var item in Items.All)
                {
                    int n = inv.Owned(item.id);
                    if (n == 0 || Items.CategoryOf(item) != c) continue;
                    if (grid == null) { Ui.Text(Items.NameOf(c), "section", list); grid = Ui.El("grid", list); }
                    var it = item;
                    var b = Ui.Btn(item.icon, null, () => FocusAction(), "card slot", grid);
                    b.userData = item.id;
                    Ui.Text(item.name, "slot__name", b);
                    if (item.kind == ItemKind.Consumivel) Ui.Text($"x{n}", "slot__count", b);
                    else if (item.uses > 0) Ui.Text($"{inv.UsesLeft(item.id)}/{item.uses}", "slot__count", b);
                    else if (inv.Count(item.id) == 0) Ui.Text("em uso", "slot__count", b);
                    if (item.id == inv.Quick) Ui.Icon("star", "slot__star", b);
                    b.RegisterCallback<FocusInEvent>(_ => { if (selected != it.id) { selected = it.id; ShowDetail(); } });
                    if (item.id == selected || focus == null) focus = b;
                }
            }
            if (focus == null) Ui.Text("Mochila vazia.", "body", list); else selected = (string)focus.userData;
            ShowDetail();
            var target = focus;
            target?.schedule.Execute(() => target.Focus());
        }

        // Confirmar no item leva pro botao dele, quando ha um.
        void FocusAction() => detail.Q<Button>()?.Focus();

        void ShowDetail()
        {
            list.Query<Button>(className: "slot").ForEach(b => b.EnableInClassList("slot--selected", (string)b.userData == selected));
            detail.Clear();
            var sel = Items.Get(selected);
            Ui.Show(detail, sel != null && inv.Owned(sel.id) > 0);
            if (sel == null || inv.Owned(sel.id) == 0) return;
            Ui.Icon(sel.icon, "", detail);
            Ui.Text(sel.name, "title", detail);
            var tags = Ui.El("row wrap", detail);
            int free = inv.Count(sel.id), owned = inv.Owned(sel.id);
            Ui.Chip(free == 0 ? "schedule" : "check", free == 0 ? "Em uso" : sel.kind == ItemKind.Consumivel ? $"Tem {owned}" : "Pronto para usar", free == 0 ? "chip--lilac" : "chip--leaf", tags);
            if (sel.trust > 0f) Ui.Chip("favorite", $"+{sel.trust:0} confiança", "chip--rose", tags);
            Ui.Text(Controls.Fill(sel.description), "body", detail);
            if (sel.uses > 0)
            {
                var life = Ui.El("row", detail);
                life.style.alignSelf = Align.Stretch;
                Ui.Bar(inv.UsesLeft(sel.id) <= 1 ? "bar--terracotta grow" : "bar--leaf grow", life, out var fill);
                Ui.Fill(fill, inv.UsesLeft(sel.id) / (float)sel.uses);
                Ui.Text($"{inv.UsesLeft(sel.id)}/{sel.uses} usos", "caption sp", life);
                var inside = CatPartner.InCarrier;
                if (sel.id == "caixa" && inside != null)
                    Ui.Btn("pets", $"Tirar {inside.Name} da caixa", () => { SetOpen(false); GetComponent<Interactions>().TakeOut(); }, "btn--primary", detail);
                else if (sel.id == "caixa")
                    Ui.Btn("inventory_2", inv.BoxEquipped ? "Guardar na mochila" : "Pôr nas costas", () => { if (inv.EquipBox(!inv.BoxEquipped)) Sound.Ui("ui_item"); else Sound.Ui("ui_nao"); Refresh(); }, "btn--primary", detail);
            }
            if (sel.id == "lanterna")
            {
                var lamp = GetComponent<Lantern>();
                var charge = Ui.El("row", detail);
                charge.style.alignSelf = Align.Stretch;
                Ui.Bar(lamp.Low ? "bar--terracotta grow" : "bar--leaf grow", charge, out var level);
                Ui.Fill(level, lamp.Battery / 100f);
                Ui.Text(lamp.Charge, "caption sp", charge);
                Ui.Btn("flashlight", lamp.Out ? "Guardar na mochila" : "Levar na mão", () => { lamp.Carry(!lamp.Out); Sound.Ui("ui_item"); Refresh(); }, "btn--primary", detail);
            }
            if (sel.trust <= 0f) return;
            if (sel.id == inv.Quick) { var c = Ui.Chip("star", "Item rápido", "chip--honey", detail); Ui.Key("QuickItem", c); }
            else Ui.Btn("star", "Usar como item rápido", () => { inv.Quick = sel.id; Sound.Ui("ui_item"); Refresh(); }, "btn--primary", detail);
        }
    }
}
