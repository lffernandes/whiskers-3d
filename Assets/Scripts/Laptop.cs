using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Notebook da sala e placa dos lugares de saida: a mesma tela pra escolher pra onde viajar. As regras sao do Worlds.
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
                bool open = w.Open, at = open && w.scene == here, wait = open && !at && Worlds.Blocked(w) != null;   // o motivo ja aparece no cartao
                var b = Ui.Btn(null, null, () => Pick(w), "card shop-row world", screen.body);
                first ??= b;
                Ui.Icon(open ? "location_on" : "close", open ? "icon--terracotta" : "icon--lilac", b);
                var col = Ui.El("grow", b);
                Ui.Text(open ? w.name : "???", "strong", col);
                Ui.Text(wait ? Worlds.Blocked(w) : open ? w.about : "Ainda não descoberto", "caption", col);
                Ui.Chip(at ? "check" : open && !wait ? "flag" : "schedule", at ? "Você está aqui" : wait ? "Agora não" : open ? "Disponível" : "Bloqueado", at ? "chip--leaf" : open && !wait ? "chip--honey" : "chip--lilac", b);
                b.EnableInClassList("slot--selected", at);
            }
            first.schedule.Execute(() => first.Focus());
        }

        void Pick(Worlds.World w)
        {
            string why = Worlds.Blocked(w);
            if (why != null) { note.text = why; return; }
            string home = GameTime.When(GameTime.After(1, GameTime.Instance.Current).period);
            bool away = Worlds.Here is { outing: true };
            var (title, text, yes, no) = !w.outing
                ? ("Encerrar a saída?", $"A Izzy volta para a ilha e chega {home}, mesmo que tenha acabado de sair. O que ela fez aqui fica guardado.", "Voltar para a ilha", "Continuar aqui")
                : away ? ($"Ir para a {w.name}?", "É a mesma saída: o período não muda.", "Ir", "Agora não")
                : ($"Sair para a {w.name}?", $"O tempo não passa durante a saída. Só voltar para a ilha encerra: a Izzy chega {home}.", "Sair", "Agora não");
            Ui.Confirm(w.outing ? "location_on" : "home", title, text, yes, no, () => { if (Worlds.Travel(w)) screen.Show(false); });
        }
    }
}
