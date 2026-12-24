using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // HUD da exploracao (GDD §15.3: silencioso ate ser preciso). Fixos: relogio (GameTime) e item rapido.
    // Dinheiro, caixa e atalhos aparecem quando mudam ou quando a Izzy para um pouco; andando, a tela fica limpa.
    public class Hud : MonoBehaviour
    {
        const float RestSeconds = 3f, NewsSeconds = 5f;

        Izzy izzy; Inventory inv; Interactions act; Whiskbook phone; BagScreen bag;
        VisualElement money, box, hints, doing, quick, quickIcon;
        Label quickName, quickCount, doingText;
        VisualElement mission; Label missionTitle, missionStep; (string, string) shownGoal; float stepUntil;
        float still, newsUntil, quickUntil;
        string shownDoing, shownQuick;
        int shownMoney = -1, shownCount = -1;

        void Start()
        {
            izzy = GetComponent<Izzy>(); inv = GetComponent<Inventory>(); act = GetComponent<Interactions>(); phone = GetComponent<Whiskbook>(); bag = GetComponent<BagScreen>();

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
            if (shownMoney != inv.Money) { if (shownMoney >= 0) newsUntil = Time.time + NewsSeconds; shownMoney = inv.Money; Ui.SetChip(money, $"R$ {inv.Money}"); }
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
            int count = item != null ? inv.Count(item.id) : 0;
            Ui.Fade(quick, count > 0);
            if (count > 0 && (shownQuick != inv.Quick || shownCount != count))
            {
                if (shownQuick != inv.Quick)
                {
                    quickUntil = Time.time + 2.5f;
                    Ui.SetIcon(quickIcon, item.icon);
                    quickName.text = item.name;
                    if (shownQuick != null) { quickIcon.AddToClassList("quick--pop"); quickIcon.schedule.Execute(() => quickIcon.RemoveFromClassList("quick--pop")).StartingIn(30); }
                }
                shownQuick = inv.Quick; shownCount = count;
                quickCount.text = item.kind == ItemKind.Ferramenta ? "" : $"x{count}";
            }
            Ui.Fade(quickName, rest || Time.time < quickUntil || InteractionWheel.Target != null);

            // missao pronta pra levar (abaixo do relogio): le uma vez; depois fica so o titulo, o resto esta no diario
            var goal = phone.Requests.Find(Whiskbook.Active) is { } req ? Whiskbook.Goal(req) : null;
            Ui.Fade(mission, goal != null);
            if (goal is { } g)
            {
                if (g != shownGoal) { shownGoal = g; missionTitle.text = g.title; missionStep.text = g.step; stepUntil = Time.time + 9f; }
                Ui.Show(missionStep, Time.time < stepUntil);
            }

            string what = act.Doing;
            Ui.Fade(doing, what != null);
            if (what != shownDoing) { shownDoing = what; if (what != null) doingText.text = what; }   // o texto fica enquanto some
        }
        int shownUses = -2;
        string insideName;
    }
}
