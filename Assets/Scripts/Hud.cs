using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // HUD da exploracao (GDD §15.3: silencioso ate ser preciso). Fixos: relogio (GameTime) e item rapido.
    // Dinheiro, caixa e atalhos aparecem quando mudam ou quando a Izzy para um pouco; andando, a tela fica limpa.
    public class Hud : MonoBehaviour
    {
        const float RestSeconds = 3f, NewsSeconds = 5f, CountSeconds = 0.6f;

        Tracker tracker; Izzy izzy; Inventory inv; Interactions act; Whiskbook phone; BagScreen bag;
        VisualElement money, box, hints, doing, quick, quickIcon;
        Label quickName, quickCount, doingText;
        VisualElement mission; Label missionTitle, missionStep; (string, string) shownGoal; float stepUntil;
        float still, newsUntil, quickUntil;
        string shownDoing, shownQuick;
        int shownMoney = -1, shownCount = -1, drawnMoney = -1, countFrom;
        float countAt;

        void Start()
        {
            izzy = GetComponent<Izzy>(); inv = GetComponent<Inventory>(); act = GetComponent<Interactions>(); phone = GetComponent<Whiskbook>(); bag = GetComponent<BagScreen>(); tracker = GetComponent<Tracker>();

            quick = Ui.El("quick", Ui.Corner("hud-bl"));
            var slot = Ui.El("quick__slot", quick);
            quickIcon = Ui.Icon("rice_bowl", "", slot);
            quickCount = Ui.Text("", "quick__count", slot);
            Ui.Key("QuickItem", slot).AddToClassList("quick__key");
            quickName = Ui.Text("", "chip quick__name", quick);

            mission = Ui.El("card mission away", Ui.Corner("hud-tl"));
            Ui.Icon("flag", "", mission);
            var col = Ui.El("grow", mission);
            missionTitle = Ui.Text("", "strong", col);
            missionStep = Ui.Text("", "caption", col);

            money = Ui.Chip("payments", "", "chip--honey");
            box = Ui.Chip("inventory_2", "");
            var tr = Ui.Corner("hud-tr");
            tr.Insert(0, money); tr.Insert(1, box);

            hints = Ui.Corner("hud-br");
            Ui.Hint("Inventory", "Mochila", hints, "backpack");
            Ui.Hint("Phone", "Celular", hints, "smartphone");
            Ui.Hint("Map", "Mapa", hints, "location_on");
            Ui.Hint("Journal", "Diário", hints, "book");
            Ui.Hint("Photo", "Câmera", hints, "photo_camera");
            Ui.Hint("Pause", "Pausa", hints, "pause");

            doing = Ui.El("doing away", Ui.Layer("hud"));
            doing.pickingMode = PickingMode.Ignore;
            var c = Ui.Chip("pets", "", "", doing);
            doingText = c.Q<Label>();
            Ui.Hint("Cancel", "Parar", doing);
        }

        void LateUpdate()
        {
            if (!Menus.Playing) { newsUntil = Time.time + 1f; return; }

            still = izzy.RawMove > 0.1f || izzy.Frozen ? 0f : still + Time.deltaTime;
            bool rest = still > RestSeconds || Prefs.Now.hintsAlways;

            // textos so mudam quando o valor muda (sem texto nem layout novo por quadro)
            if (shownMoney != inv.Money && !Interactions.Scene)   // na entrega, so depois do abraco
            {
                if (shownMoney >= 0) newsUntil = Time.time + NewsSeconds;
                countFrom = shownMoney < 0 || Prefs.Now.reduceMotion ? inv.Money : shownMoney; countAt = Time.time; shownMoney = inv.Money;
            }
            int count = Mathf.RoundToInt(Mathf.Lerp(countFrom, shownMoney, Ease.Out((Time.time - countAt) / CountSeconds)));
            if (count != drawnMoney && shownMoney >= 0) { drawnMoney = count; Ui.SetChip(money, $"R$ {count}"); }
            var inside = CatPartner.InCarrier;
            int uses = inv.Count("caixa") > 0 ? inv.UsesLeft("caixa") : -1;
            string b = inside != null ? inside.Name : null;
            if (shownUses != uses || insideName != b)
            {
                if (shownUses != -2) newsUntil = Time.time + NewsSeconds;
                shownUses = uses; insideName = b;
                Ui.SetChip(box, uses < 0 ? "Sem caixa" : b != null ? $"{b} na caixa" : $"Caixa: {uses} {(uses == 1 ? "uso" : "usos")}");
                box.EnableInClassList("chip--terracotta", uses <= 1);
            }
            bool news = Time.time < newsUntil;
            Ui.Fade(money, rest || news);
            Ui.Fade(box, rest || news || inside != null);   // gato nas costas: sempre a vista
            Ui.Fade(hints, rest);

            var item = Items.Get(inv.Quick);
            int left = item != null ? inv.Count(item.id) : 0;
            Ui.Fade(quick, left > 0);
            if (left > 0 && (shownQuick != inv.Quick || shownCount != left))
            {
                if (shownQuick != inv.Quick)
                {
                    quickUntil = Time.time + 2.5f;
                    Ui.SetIcon(quickIcon, item.icon);
                    quickName.text = item.name;
                    if (shownQuick != null) { quickIcon.AddToClassList("quick--pop"); quickIcon.schedule.Execute(() => quickIcon.RemoveFromClassList("quick--pop")).StartingIn(30); }
                }
                shownQuick = inv.Quick; shownCount = left;
                quickCount.text = item.kind == ItemKind.Ferramenta ? "" : $"x{left}";
            }
            Ui.Fade(quickName, rest || Time.time < quickUntil || InteractionWheel.Target != null);

            // missao acompanhada (abaixo do relogio): le o passo quando muda; andando fica so o titulo, parada volta o passo
            var goal = tracker.Step;
            Ui.Fade(mission, goal != null);
            if (goal != null)
            {
                var g = (goal.title, goal.blocked ?? goal.objective);
                if (g != shownGoal) { shownGoal = g; (missionTitle.text, missionStep.text) = g; stepUntil = Time.time + 9f; }
                Ui.Show(missionStep, Time.time < stepUntil || rest);
            }
            else shownGoal = default;

            string what = act.Doing;
            Ui.Fade(doing, what != null);
            if (what != shownDoing) { shownDoing = what; if (what != null) doingText.text = what; }   // o texto fica enquanto some
        }
        int shownUses = -2;
        string insideName;
    }
}
