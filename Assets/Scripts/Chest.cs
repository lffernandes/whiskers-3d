using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Bau da casa: guardar e retirar itens da mochila. Quem conta e grava e o Inventory; aqui e a tela e a tampa.
    public class Chest : Spot
    {
        public Transform lid;

        Inventory inv;
        Ui.Screen screen;
        VisualElement bag, chest;
        Button amount;
        Label note;
        bool all;
        float open;

        protected override (string, string)? Offer => ("inventory_2", "Abrir baú");
        protected override void Start() { base.Start(); inv = izzy != null ? izzy.GetComponent<Inventory>() : null; }

        protected override void Update()
        {
            base.Update();
            float goal = screen != null && screen.Visible ? 1f : 0f;
            if (lid == null || open == goal) return;
            open = Mathf.MoveTowards(open, goal, Time.unscaledDeltaTime * 3f);
            lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, 78f, open), 0f, 0f);
        }

        public override void Use()
        {
            if (screen == null) Build();
            izzy.Frozen = true;
            note.text = "Escolha um item para mudar de lugar.";
            Sound.Ui("ui_mochila");
            Refresh(null, false);
            screen.Show(true);
        }

        void Close() { screen.Show(false); izzy.Frozen = false; Sound.Ui("ui_fecha"); }

        void Build()
        {
            screen = Ui.NewScreen("inventory_2", "Baú", Close);
            screen.card.AddToClassList("screen--tall"); screen.card.AddToClassList("screen--bag");
            amount = Ui.Btn(null, "", () => { all = !all; Label(); }, "", screen.head);
            Label();
            var row = Ui.El("row bag");
            screen.card.Insert(screen.card.IndexOf(screen.body), row);
            screen.body.RemoveFromHierarchy();
            bag = Ui.Scroll(row, "chest__side"); chest = Ui.Scroll(row, "chest__side card card--dim");
            note = Ui.Text("", "caption");
            screen.foot.Insert(0, note);
            // o botao do titulo fica fora do caminho do direcional quando o lado do bau esta vazio
            row.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Up) return;
                var from = row.focusController.focusedElement;
                row.schedule.Execute(() => { if (row.focusController.focusedElement == from) amount.Focus(); });
            });
            amount.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Down) return;
                row.schedule.Execute(() => { if (row.focusController.focusedElement == amount) Ui.FocusFirst(row); });
            });
        }

        void Label() => amount.text = all ? "Mover: tudo" : "Mover: 1 por vez";

        void Refresh(string focus, bool focusChest)
        {
            Button target = null;
            void Side(VisualElement host, string title, bool inChest)
            {
                host.Clear();
                Ui.Text(title, "section", host);
                VisualElement grid = null;
                foreach (var it in Items.All)
                {
                    int n = inChest ? inv.Stored(it.id) : inv.Owned(it.id);
                    if (n == 0) continue;
                    grid ??= Ui.El("grid", host);
                    var item = it;
                    var b = Ui.Btn(it.icon, null, () => Move(item, inChest), "card slot", grid);
                    Ui.Text(it.name, "slot__name", b);
                    if (it.kind == ItemKind.Consumivel) Ui.Text($"x{n}", "slot__count", b);
                    else if (it.uses > 0) Ui.Text($"{inv.UsesLeft(it.id)}/{it.uses}", "slot__count", b);
                    if (target == null || (it.id == focus && inChest == focusChest)) target = b;
                }
                if (grid == null) Ui.Text(inChest ? "Baú vazio." : "Mochila vazia.", "body", host);
            }
            Side(bag, "Mochila", false);
            Side(chest, "Baú", true);
            target?.schedule.Execute(() => target.Focus());
        }

        void Move(Item it, bool fromChest)
        {
            int n = all ? fromChest ? inv.Stored(it.id) : inv.Count(it.id) : 1;
            string why = fromChest ? inv.Retrieve(it.id, n) : inv.Store(it.id, n);
            note.text = why ?? $"{it.name}{(n > 1 ? $" x{n}" : "")} {(fromChest ? "na mochila" : "no baú")}.";
            Sound.Ui(why == null ? "ui_item" : "ui_nao");
            bool left = (fromChest ? inv.Stored(it.id) : inv.Owned(it.id)) > 0;   // acabou: o foco acompanha o item
            Refresh(it.id, left ? fromChest : !fromChest);
        }
    }
}
