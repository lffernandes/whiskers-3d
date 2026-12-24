using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Muda a cara do lugar: o notebook da sala cuida da casa inteira, a bancada da praca cuida da praca.
    // A tela fica de lado pra ver a mudanca acontecer. Com mais de um lugar, cada um tem o seu titulo.
    public class DecorStation : Spot
    {
        public string area = "terreo,quarto", title = "Melhorias da casa", verb = "Melhorias da casa";
        Ui.Screen screen;
        Label note;

        protected override (string, string)? Offer => ("auto_awesome", verb);

        public override void Use()
        {
            if (Decor.Instance == null) return;
            if (screen == null)
            {
                screen = Ui.NewScreen("auto_awesome", title, Close);
                screen.scrim.AddToClassList("scrim--side"); screen.card.AddToClassList("screen--side");
                note = Ui.Text("", "caption");
                screen.card.Insert(screen.card.IndexOf(screen.foot), note);
            }
            izzy.Frozen = true;
            note.text = "Novas cores e texturas chegam com cada gato devolvido.";
            Refresh(null);
            screen.Show(true);
        }

        void Close() { screen.Show(false); izzy.Frozen = false; }

        void Refresh(string focus)
        {
            screen.body.Clear();
            Button target = null;
            var areas = area.Split(',');
            foreach (var part in areas)
            foreach (var s in Decor.Instance.In(part))
            {
                Ui.Text(areas.Length > 1 ? $"{(part == "quarto" ? "Quarto" : "Térreo")} · {s.label}" : s.label, "section", screen.body);
                var grid = Ui.El("grid", screen.body);
                for (int i = 0; i < s.options.Length; i++)
                {
                    int k = i; var o = s.options[i]; var id = s.id;
                    bool open = Decor.Unlocked(o);
                    var b = Ui.Btn(null, null, () => Pick(id, k, o), "card slot swatch", grid);
                    var chip = Ui.El("swatch__color", b);
                    chip.pickingMode = PickingMode.Ignore;
                    chip.style.backgroundColor = o.color;
                    if (o.detail != null) { chip.style.backgroundImage = o.detail; chip.style.unityBackgroundImageTintColor = new Color(o.color.r, o.color.g, o.color.b, 0.55f); }
                    Ui.Text(o.name, "slot__name", b);
                    if (!open) { b.AddToClassList("swatch--locked"); int n = Decor.Missing(o); Ui.Text(n == 1 ? "+1 gato" : $"+{n} gatos", "slot__count swatch__lock", b); }
                    if (s.current == i) { Ui.Icon("check", "slot__star", b); b.AddToClassList("slot--selected"); }
                    if (target == null || focus == id + k) target = b;
                }
            }
            target?.schedule.Execute(() => target.Focus());
        }

        void Pick(string id, int k, Decor.Option o)
        {
            if (!Decor.Instance.Pick(id, k))
            {
                int n = Decor.Missing(o);
                note.text = $"{o.name}: devolva mais {n} {(n == 1 ? "gato" : "gatos")} {(n == 1 ? "ao tutor" : "aos tutores")} para liberar.";
                return;
            }
            note.text = $"{o.name}: pronto!";
            Interactions.Sound("pano", 0.25f);
            FindAnyObjectByType<SaveGame>()?.Save();
            Refresh(id + k);
        }
    }
}
