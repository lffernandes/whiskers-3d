using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Inventario e dinheiro da Izzy (GDD §15.1 Tab = inventario, R = item rapido; §9.3 dinheiro do dono).
    // Item rapido: ração/sache/varinha usados perto de um gato aumentam a confianca dele.
    // shortcut: nada salva entre sessoes (nao ha save ainda); estado vive so no Play.
    public class Inventory : MonoBehaviour
    {
        public int Money { get; set; } = 60; // cobre banho (15) + consulta (30) da Mel e sobra pra comida
        public bool IsOpen { get; private set; }
        public string Quick { get; private set; } = "racao";
        public float useRadius = 2.2f;
        public float toyCooldown = 12f;

        readonly Dictionary<string, int> counts = new() { ["racao"] = 2, ["curativo"] = 1, ["lanterna"] = 1, ["caixa"] = 1 };
        // Vida util restante dos itens que gastam (Item.uses). A caixa do comeco vem pela metade.
        readonly Dictionary<string, int> wear = new() { ["caixa"] = 3 };
        public GameObject carrierModel; // caixa nas maos da Izzy, visivel com gato dentro
        readonly Dictionary<StreetCat, float> lastToy = new();
        Izzy izzy;
        string selected = "racao";

        void Awake() => izzy = GetComponent<Izzy>();

        public int Count(string id) => counts.TryGetValue(id, out var n) ? n : 0;

        public void Add(string id, int n = 1) => counts[id] = Count(id) + n;

        public bool Take(string id, int n = 1)
        {
            if (Count(id) < n) return false;
            counts[id] -= n;
            if (counts[id] == 0) counts.Remove(id);
            return true;
        }

        public bool Buy(Item item)
        {
            if (item.price <= 0 || Money < item.price) return false;
            if (item.kind == ItemKind.Ferramenta && Count(item.id) > 0) return false; // ferramenta: uma por vez
            Money -= item.price;
            Add(item.id);
            if (item.uses > 0) wear[item.id] = item.uses;
            return true;
        }

        public int UsesLeft(string id) => wear.TryGetValue(id, out var n) ? n : 0;

        // ---------- caixa de transporte (pedido do autor 17/12: desgasta por uso, Izzy precisa comprar) ----------
        int Max => Items.Get("caixa").uses;
        public string BoxLabel => Count("caixa") == 0 ? "Sem caixa" : UsesLeft("caixa") == 0 ? "Caixa ocupada" : $"Pôr na caixa · {UsesLeft("caixa")}/{Max}";
        bool taught;

        // Gato entra na caixa: gasta 1 uso. Falso = nao tem caixa (ou ja tem gato dentro).
        public bool BoxIn(StreetCat cat)
        {
            if (Count("caixa") == 0) { Notify("Sem caixa de transporte, a Izzy não leva gato. Compre uma no pet shop.", "inventory_2"); return false; }
            if (StreetCat.Carried() != null) { Notify("A caixa já tem um gato dentro.", "inventory_2"); return false; }
            int left = --wear["caixa"];
            if (left == 0) Notify($"Último uso da caixa! Ela quebra quando a {cat.catName} sair. Compre outra no pet shop (R$ {Items.Get("caixa").price}).", "inventory_2");
            else if (!taught) Notify($"A {cat.catName} foi pra caixa: {left}/{Max} usos. Pra fotografar, solte pela mochila [Tab]; pôr de volta gasta outro uso.", "inventory_2");
            taught = true;
            return true;
        }

        // Gato saiu (entrega ou soltar): caixa sem uso restante quebra.
        public void BoxOut(StreetCat cat)
        {
            if (Count("caixa") == 0 || UsesLeft("caixa") > 0) return;
            Take("caixa");
            wear.Remove("caixa");
            Notify("A caixa de transporte quebrou. Compre outra no pet shop antes de pegar o próximo gato.", "inventory_2");
        }

        // Itens que funcionam como item rapido, na ordem da tabela, que a Izzy tem.
        IEnumerable<Item> QuickItems => Items.All.Where(i => i.trust > 0f && Count(i.id) > 0);

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var care = GetComponent<CareMenu>();
            var phone = GetComponent<Whiskbook>();
            var photo = GetComponent<PhotoMode>();
            bool busy = (care != null && care.IsOpen) || (phone != null && phone.Open) || (photo != null && photo.Active) || Shop.AnyOpen;

            bool toggle = (kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            if (toggle && (IsOpen || !busy)) SetOpen(!IsOpen);
            if (IsOpen && kb != null && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            if (IsOpen || busy) return;

            if (Count(Quick) == 0) Quick = QuickItems.FirstOrDefault()?.id ?? Quick;
            if (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))
                Cycle(pad.rightShoulder.wasPressedThisFrame ? 1 : -1);
            if ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
                UseQuick();
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            izzy.Frozen = open;
            if (open) { selected = Count(Quick) > 0 ? Quick : counts.Keys.FirstOrDefault() ?? "racao"; Refresh(); }
            screen.Show(open);
        }

        void Cycle(int dir)
        {
            var list = QuickItems.Select(i => i.id).ToList();
            if (list.Count == 0) return;
            int i = list.IndexOf(Quick);
            Quick = list[((i < 0 ? 0 : i + dir) % list.Count + list.Count) % list.Count];
        }

        public void UseQuick()
        {
            var item = Items.Get(Quick);
            if (item == null || Count(item.id) == 0) { Notify("Sem item rápido. Abra a mochila [Tab]."); return; }
            var cat = NearestCat();
            if (cat == null) { Notify($"Nenhum gato perto pra usar {item.name}."); return; }
            if (item.kind == ItemKind.Ferramenta)
            {
                if (lastToy.TryGetValue(cat, out var t) && Time.time - t < toyCooldown) { cat.Offer(0f, "*cansou de brincar*"); return; }
                lastToy[cat] = Time.time;
            }
            else Take(item.id);
            cat.Offer(item.trust, item.kind == ItemKind.Ferramenta ? "*brinca com a pena!*" : $"*come o {item.name.ToLower()}*");
            izzy.Play("Interact");
        }

        StreetCat NearestCat()
        {
            StreetCat best = null;
            float bestD = useRadius;
            foreach (var c in FindObjectsByType<StreetCat>())
            {
                if (c.CurrentState == StreetCat.State.Delivered) continue;
                float d = Vector3.Distance(c.transform.position, transform.position);
                if (d <= bestD) { best = c; bestD = d; }
            }
            return best;
        }

        void Notify(string text, string icon = "backpack")
        {
            var phone = GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(text, icon);
        }

        // ---------- interface ----------
        // shortcut: dicas mostram so teclas do teclado; trocar pelo botao do controle quando houver troca de esquema.
        Ui.Screen screen;
        VisualElement grid, detail, quickCard, quickIcon, money, box;
        Label quickName, quickCount;
        string shownQuick;
        int shownCount = -1, shownMoney = -1;

        void Start()
        {
            // Item rapido (canto de baixo, esquerda)
            quickCard = Ui.El("card quick", Ui.Corner("hud-bl"));
            var slot = Ui.El("quick__slot", quickCard);
            quickIcon = Ui.Icon("rice_bowl", "", slot);
            var col = Ui.El("col", quickCard);
            var top = Ui.El("row", col);
            quickName = Ui.Text("", "title", top);
            quickCount = Ui.Text("", "subtitle sp", top);
            var keys = Ui.El("quick__keys", col);
            Ui.Key("R", keys);
            Ui.Text("usar perto de um gato", "caption", keys);

            // Dinheiro e caixa (canto de cima, direita, primeiros da coluna)
            money = Ui.Chip("payments", "", "chip--honey");
            Ui.Corner("hud-tr").Insert(0, money);
            box = Ui.Chip("inventory_2", "");
            Ui.Corner("hud-tr").Insert(1, box);
            // Primeira licao: a caixa ja vem gasta (GDD: ensinar jogando, sem tela de tutorial).
            box.schedule.Execute(() => Notify($"Sua caixa de transporte está pela metade: {UsesLeft("caixa")}/{Max} usos. Cada gato que entra nela gasta 1.", "inventory_2")).StartingIn(2500);

            // Atalhos (canto de baixo, direita)
            var br = Ui.Corner("hud-br");
            foreach (var (k, icon, label) in new[] { ("Tab", "backpack", "Mochila"), ("Q", "smartphone", "Celular"), ("F", "photo_camera", "Câmera"), ("L", "flashlight", "Lanterna") })
            {
                var h = Ui.El("chip hint", br);
                Ui.Key(k, h);
                Ui.Icon(icon, "", h);
                Ui.Text(label, "", h);
            }

            // Tela da mochila: grade a esquerda, detalhe do item a direita
            screen = Ui.NewScreen("backpack", "Mochila da Izzy");
            screen.head.Add(Ui.Chip("payments", "", "chip--honey"));
            var body = Ui.El("row", screen.body);
            body.style.alignItems = Align.FlexStart;
            grid = Ui.El("grid", body);
            detail = Ui.El("card card--dim detail", body);
            Ui.Key("Tab", screen.foot);
            Ui.Text("fechar", "caption grow", screen.foot);
            Ui.Btn("close", "Fechar", () => SetOpen(false), "", screen.foot);
        }

        void LateUpdate()
        {
            var item = Items.Get(Quick);
            bool show = !IsOpen && item != null && Count(item.id) > 0;
            Ui.Show(quickCard, show);
            if (show && (shownQuick != Quick || shownCount != Count(Quick)))
            {
                shownQuick = Quick;
                shownCount = Count(Quick);
                Ui.SetIcon(quickIcon, item.icon);
                quickName.text = item.name;
                quickCount.text = item.kind == ItemKind.Ferramenta ? "" : $"x{shownCount}";
            }
            if (carrierModel != null) carrierModel.SetActive(StreetCat.Carried() != null);
            int uses = Count("caixa") > 0 ? UsesLeft("caixa") : -1;
            Ui.SetChip(box, uses < 0 ? "Sem caixa" : $"Caixa {uses}/{Max}");
            box.EnableInClassList("chip--terracotta", uses <= 1);
            if (shownMoney != Money)
            {
                shownMoney = Money;
                Ui.SetChip(money, $"R$ {Money}");
                Ui.SetChip(screen.head.Q(className: "chip"), $"R$ {Money}");
            }
        }

        void Refresh()
        {
            grid.Clear();
            Button focus = null;
            foreach (var item in Items.All)
            {
                int n = Count(item.id);
                if (n == 0) continue;
                var it = item;
                var b = Ui.Btn(item.icon, null, () => { selected = it.id; Refresh(); }, "card slot" + (it.id == selected ? " slot--selected" : ""), grid);
                Ui.Text(item.name, "slot__name", b);
                if (item.kind == ItemKind.Consumivel) Ui.Text($"x{n}", "slot__count", b);
                else if (item.uses > 0) Ui.Text($"{UsesLeft(item.id)}/{item.uses}", "slot__count", b);
                if (item.id == Quick) Ui.Icon("star", "slot__star", b);
                // Controle/teclado: andar pela grade ja mostra o item focado.
                b.RegisterCallback<FocusInEvent>(_ => { if (selected != it.id) { selected = it.id; ShowDetail(); MarkSelected(); } });
                if (item.id == selected) focus = b;
            }
            if (grid.childCount == 0) Ui.Text("Mochila vazia.", "body", grid);
            ShowDetail();
            focus?.schedule.Execute(() => focus.Focus());
        }

        void MarkSelected()
        {
            int i = 0;
            foreach (var item in Items.All)
            {
                if (Count(item.id) == 0) continue;
                grid[i++].EnableInClassList("slot--selected", item.id == selected);
            }
        }

        void ShowDetail()
        {
            detail.Clear();
            var sel = Items.Get(selected);
            Ui.Show(detail, sel != null && Count(sel.id) > 0);
            if (sel == null || Count(sel.id) == 0) return;
            Ui.Icon(sel.icon, "", detail);
            Ui.Text(sel.name, "title", detail);
            var tags = Ui.El("row", detail);
            Ui.Chip(null, sel.KindLabel, sel.kind == ItemKind.Consumivel ? "chip--leaf" : sel.kind == ItemKind.Ferramenta ? "chip--sky" : "chip--lilac", tags);
            if (sel.trust > 0f) Ui.Chip("favorite", $"+{sel.trust:0} confiança", "chip--rose sp", tags);
            Ui.Text(sel.description, "body", detail);
            if (sel.uses > 0)
            {
                // Vida util: barra + numero, terracota no fim.
                var life = Ui.El("row", detail);
                life.style.alignSelf = Align.Stretch;
                var bar = Ui.Bar(UsesLeft(sel.id) <= 1 ? "bar--terracotta grow" : "bar--leaf grow", life, out var fill);
                Ui.Fill(fill, UsesLeft(sel.id) / (float)sel.uses);
                Ui.Text($"{UsesLeft(sel.id)}/{sel.uses} usos", "caption sp", life);
                var inside = StreetCat.Carried();
                if (sel.id == "caixa" && inside != null)
                    Ui.Btn("pets", $"Soltar a {inside.catName}", () => { inside.Release(); SetOpen(false); }, "btn--primary", detail);
            }
            if (sel.trust <= 0f) return;
            if (sel.id == Quick) Ui.Chip("star", "Item rápido [R]", "chip--honey", detail);
            else Ui.Btn("star", "Usar como item rápido", () => { Quick = sel.id; Refresh(); }, "btn--primary", detail);
        }
    }
}
