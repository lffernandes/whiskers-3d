using UnityEngine;

namespace Whiskers
{
    // Um tutor que veio a feira buscar um gato certo. So adota o gato do pedido dele (catId): nunca sorteia, nunca troca.
    // Quem sao essas pessoas e o que dizem vem da historia (a escrever com o autor): aqui so ha o encaixe.
    public class Adopter : Spot
    {
        public string tutorName;
        public bool tutora = true;          // "a tutora" ou "o tutor"
        public string catId;                // StreetCat.id
        public string[] lines = new string[0];

        public enum Match { SemFeira, OutroGato, Longe, Cuidar, Pode }

        /// <summary>Este gato pode ir com este tutor agora?</summary>
        public static Match For(string wanted, bool open, string cat, bool resident, bool gone, bool healthy, bool boxed) =>
            !open ? Match.SemFeira : string.IsNullOrEmpty(wanted) || cat != wanted ? Match.OutroGato : !resident || gone || boxed ? Match.Longe : !healthy ? Match.Cuidar : Match.Pode;

        StreetCat cat;
        StreetCat Wanted { get { if (cat == null) foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) if (c.id == catId) cat = c; return cat; } }
        public Match Now => Wanted == null ? Match.OutroGato : For(catId, Fair.Open, cat.id, cat.resident, cat.Gone, cat.Healthy, cat.CurrentState != StreetCat.State.Sheltered);
        string Role => tutora ? "tutora" : "tutor";

        protected override (string, string)? Offer => !Fair.Open ? null : Now == Match.Pode ? ("home", $"{cat.catName} e {tutorName}") : ("chat_bubble", $"Conversar com {tutorName}");

        public override void Use()
        {
            var why = Now;
            if (why != Match.Pode)
            {
                string say = why == Match.Cuidar ? $"Antes de ir com {tutorName}, {cat.catName} precisa de cuidado: {cat.HealthLabel.Replace(" · ", ", ")}."
                    : why == Match.Longe && cat.Gone ? $"{cat.catName} já tem casa nova."
                    : $"{tutorName} veio por um gato que ainda não está acolhido na praça.";
                Ui.Toast("chat_bubble", say);
                return;
            }
            izzy.Frozen = true;
            Ui.Confirm("home", $"{cat.catName} vai morar com {tutorName}?", $"{(lines.Length > 0 ? lines[0] + "\n\n" : "")}{tutorName} passa a ser {(tutora ? "a" : "o")} {Role} de {cat.catName}, que deixa o abrigo da praça.", "Confirmar adoção", "Ainda não",
                () => { izzy.Frozen = false; if (!izzy.GetComponent<Interactions>().Adopt(this, cat)) Ui.Toast("home", "Agora não dá. Tente de novo."); }, () => izzy.Frozen = false);
        }
    }
}
