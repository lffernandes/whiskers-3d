using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Notebook da sala: escolher pra onde viajar. As regras sao do Worlds.
    public class Laptop : Spot
    {
        Ui.Screen screen;
        Label note;

        protected override (string, string)? Offer => ("location_on", "Viajar");

        public override void Use()
        {
            if (screen == null)
            {
                screen = Ui.NewScreen("location_on", "Para onde vamos?", Close);
                note = Ui.Text("", "caption");
                screen.foot.Insert(0, note);
            }
            izzy.Frozen = true;
            Refresh();
            screen.Show(true);
        }

        void Close() { screen.Show(false); izzy.Frozen = false; }

        void Refresh()
        {
            string here = SceneManager.GetActiveScene().name;
            note.text = "Escolha um destino.";
            screen.body.Clear();
            Button first = null;
            foreach (var w in Worlds.All)
            {
                bool open = w.Open, at = open && w.scene == here;
                var b = Ui.Btn(null, null, () => Pick(w), "card shop-row world", screen.body);
                first ??= b;
                Ui.Icon(open ? "location_on" : "close", open ? "icon--terracotta" : "icon--lilac", b);
                var col = Ui.El("grow", b);
                Ui.Text(open ? w.name : "???", "strong", col);
                Ui.Text(open ? w.about : "Ainda não descoberto", "caption", col);
                Ui.Chip(at ? "check" : open ? "flag" : "schedule", at ? "Você está aqui" : open ? "Disponível" : "Bloqueado", at ? "chip--leaf" : open ? "chip--honey" : "chip--lilac", b);
                b.EnableInClassList("slot--selected", at);
            }
            first.schedule.Execute(() => first.Focus());
        }

        void Pick(Worlds.World w)
        {
            string why = Worlds.Blocked(w, SceneManager.GetActiveScene().name, Loading.Busy);
            if (why != null) { note.text = why; return; }
            Ui.Confirm("location_on", $"Viajar para {w.name}?", "O jogo é salvo antes de sair.", "Viajar", "Agora não", () => { if (Worlds.Travel(w)) screen.Show(false); });
        }
    }
}
