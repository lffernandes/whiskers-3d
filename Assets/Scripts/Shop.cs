using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Balcao de loja (pet shop, veterinario, mercado): [E] perto do balcao abre a lista de compra.
    public class Shop : MonoBehaviour
    {
        public string shopName = "Pet Shop";
        public string[] stock = { "racao" };
        public float radius = 1.8f;
        // Balcao que atende gato (banho no pet shop, consulta no veterinario).
        public bool offersCare;
        public CareMenu.Place careAt = CareMenu.Place.PetShop;

        public static bool AnyOpen => open != null;
        static Shop open;

        Izzy izzy;
        Inventory inv;
        string message;

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>();
            inv = izzy != null ? izzy.GetComponent<Inventory>() : null;
            Build();
            prompt = new Ui.Prompt();
        }

        bool Near => izzy != null && Vector3.Distance(Flat(izzy.transform.position), Flat(transform.position)) <= radius;

        void Update()
        {
            if (inv == null) return;
            if (open == null && Near && !izzy.Busy && izzy.UseInteract())
            {
                var cat = CatHere();
                if (cat != null) izzy.GetComponent<CareMenu>().Open(cat, careAt);
                else Open();
            }
        }

        public void Open()
        {
            open = this;
            message = null;
            focusRow = 0;
            izzy.Frozen = true;
            screen.Show(true);
            Sound.Ui("ui_loja");
            Refresh();
        }

        public void Close()
        {
            if (open == this) open = null;
            izzy.Frozen = false;
            screen.Show(false);
        }

        // Compra direta (botao da tela; tambem serve pra teste automatico).
        public bool Buy(string id)
        {
            var item = Items.Get(id);
            bool ok = item != null && inv.Buy(item);
            Sound.Ui(ok ? "ui_moedas" : "ui_nao");
            message = ok ? $"Comprou {item.name}!" : $"Falta dinheiro para {item?.name}.";
            return ok;
        }

        void OnDisable() { if (open == this) open = null; }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // Gato no colo que este balcao consegue tratar: o E atende o gato antes de abrir a loja.
        StreetCat CatHere()
        {
            if (!offersCare) return null;
            var c = StreetCat.Carried();
            return c != null && CareMenu.CanTreat(careAt, c) ? c : null;
        }

        // ---------- interface ----------
        Ui.Screen screen;
        Ui.Prompt prompt;
        Label note;
        int focusRow;

        void LateUpdate()
        {
            if (prompt == null) return;
            var cat = open == null && Near && !izzy.Frozen ? CatHere() : null;
            if (cat != null) prompt.Set(transform.position + Vector3.up * 2.1f, careAt == CareMenu.Place.PetShop ? "water_drop" : "medical_services",
                                        careAt == CareMenu.Place.PetShop ? $"Banho da {cat.catName}" : $"Consulta da {cat.catName}");
            else if (open == null && Near && !izzy.Frozen) prompt.Set(transform.position + Vector3.up * 1.4f, "storefront", "Comprar");
            else prompt.Hide();
        }

        void Build()
        {
            screen = Ui.NewScreen("storefront", shopName, Close);
            screen.head.Add(Ui.Chip("payments", "", "chip--honey"));
            note = Ui.Text("", "caption");
            screen.foot.Insert(0, note);
        }

        // GDD §15.2: confirmar so compra cara. O resto compra direto.
        const int Expensive = 20;
        void Ask(Item item, int row)
        {
            void Do() { focusRow = row; Buy(item.id); Refresh(); }
            if (item.price < Expensive) { Do(); return; }
            Ui.Confirm(item.icon, $"Comprar {item.name}?", $"Custa R$ {item.price}. Você tem R$ {inv.Money} e vai ficar com R$ {inv.Money - item.price}.", "Comprar", "Agora não", Do);
        }

        void Refresh()
        {
            Ui.SetChip(screen.head.Q(className: "chip"), $"R$ {inv.Money}");
            note.text = message ?? "Escolha o que levar.";
            screen.body.Clear();
            Button target = null;
            int at = 0;
            Items.Category? section = null;
            for (int i = 0; i < stock.Length; i++)
            {
                var id = stock[i];
                int row_ = i;
                var item = Items.Get(id);
                bool owned = item.kind == ItemKind.Ferramenta && inv.Has(id);
                if (section != Items.CategoryOf(item)) Ui.Text(Items.NameOf((section = Items.CategoryOf(item)).Value), "section", screen.body);
                var row = Ui.El("card card--dim shop-row", screen.body);
                Ui.Icon(item.icon, "", row);
                var col = Ui.El("grow", row);
                Ui.Text(item.name, "strong", col);
                Ui.Text(Controls.Fill(item.description), "caption", col);
                int missing = item.price - inv.Money;
                Ui.Chip(owned ? "check" : "backpack", owned ? "já tem" : $"tem {inv.Owned(id)}", owned ? "chip--leaf" : "", row);
                if (!owned && missing > 0) Ui.Chip("payments", $"faltam R$ {missing}", "chip--rose", row);
                var b = Ui.Btn("sell", $"R$ {item.price}", () => Ask(item, row_), "btn--primary", row);
                b.SetEnabled(inv.Money >= item.price && !owned);
                if (!b.enabledSelf) continue;
                if (target == null || Mathf.Abs(i - focusRow) < Mathf.Abs(at - focusRow)) { target = b; at = i; }
            }
            // Depois de comprar, o foco fica na mesma linha ou na vizinha (controle nao "pula" pro topo).
            target?.schedule.Execute(() => target.Focus());
        }
    }
}
