using UnityEngine;

namespace Whiskers
{
    // Quadro de avisos da praca: quantos abrigos, quem espera tutor e quando e a feira.
    public class PlazaBoard : Spot
    {
        protected override (string, string)? Offer => ("pets", "Ver o quadro da praça");

        Ui.Screen screen;
        public override void Use()
        {
            var p = Plaza.Instance; var t = GameTime.Instance;
            void Close() { screen.Show(false); screen.scrim.RemoveFromHierarchy(); izzy.Frozen = false; }
            screen = Ui.NewScreen("pets", "Praça dos Gatos", Close);
            var top = Ui.El("row wrap", screen.body);
            Ui.Chip("home", $"Abrigos: {p.Housed} de {p.shelters.Length} ocupados", p.Housed < p.shelters.Length ? "chip--leaf" : "chip--honey", top);
            Ui.Chip("favorite", $"Feira de adoção: {Fair.When(t.Day, t.Current)}", "chip--lilac", top);
            Ui.Text("Esperando tutor", "section", screen.body);
            var waiting = Plaza.Waiting();
            foreach (var c in waiting)
            {
                var card = Ui.El("card card--dim", screen.body);
                Ui.Text(c.catName, "strong", card);
                Ui.Text(Tell(c, p), "caption", card);
            }
            if (waiting.Count == 0) Ui.Text("Ninguém agora. Gato sem tutor pode ficar aqui: traga ele na caixa de transporte até um abrigo.", "body", screen.body);
            izzy.Frozen = true;
            screen.Show(true);
        }

        static string Tell(StreetCat c, Plaza p)
        {
            string where = c.CurrentState == StreetCat.State.Captured ? "Na caixa com a Izzy" : p.Of(c) != null ? "Tem abrigo na praça" : "Dorme nas camas da praça";
            return c.Healthy ? $"{where}. Pronto para conhecer um tutor." : $"{where}. Antes da adoção precisa de cuidado: {c.HealthLabel.Replace(" · ", ", ")}.";
        }
    }
}
