using UnityEngine;

namespace Whiskers
{
    // Canto dos gatos da casa: banho e curativo de nivel 1, com o gato que veio na caixa. Mais grave que isso e no pet shop ou no veterinario.
    // A coreografia e do Interactions (HomeCare): o gato pula da caixa, e cuidado e volta sem gastar uso da caixa.
    public class CatCorner : Spot
    {
        public const string Cure = "curativo";
        public Transform tub, floor;   // onde o gato fica no banho e no curativo
        public Transform[] foam = new Transform[0];

        public enum Care { Nada, Banho, Curativo }

        /// <summary>O que da pra fazer aqui por este gato, e o que dizer quando nao da (ou do que sobra pra outro lugar).</summary>
        public static (Care care, string why) For(Dirt dirt, Injury injury, bool sick, bool hasCure)
        {
            if (dirt == Dirt.Leve) return (Care.Banho, null);
            if (injury == Injury.Leve) return hasCure ? (Care.Curativo, null) : (Care.Nada, "Falta uma cura leve. O pet shop vende.");
            if (dirt == Dirt.Pesada) return (Care.Nada, "Sujeira pesada não sai na bacia: precisa do banho do pet shop.");
            if (injury > Injury.Leve) return (Care.Nada, "Este ferimento é grave demais para tratar em casa. Leve ao veterinário, na cidade.");
            if (sick) return (Care.Nada, "Está doente: só o veterinário da cidade resolve.");
            return (Care.Nada, "Está limpa e saudável!");
        }

        (Care, string) Now(StreetCat c) => For(c.dirt, c.injury, c.sick, izzy.GetComponent<Inventory>().Count(Cure) > 0);

        protected override (string, string)? Offer
        {
            get
            {
                var c = StreetCat.Carried();
                if (c == null) return ("pets", "Canto dos gatos");
                return Now(c).Item1 switch { Care.Banho => ("water_drop", $"Dar banho em {c.catName}"), Care.Curativo => ("healing", $"Tratar {c.catName}"), _ => ("pets", $"Ver {c.catName}") };
            }
        }

        public override void Use()
        {
            var c = StreetCat.Carried();
            if (c == null) { Ui.Toast("pets", "Aqui a Izzy dá banho e faz curativo leve. Traga um gato na caixa de transporte."); return; }
            var (care, why) = Now(c);
            if (care == Care.Nada) Ui.Toast("pets", $"{c.catName}: {char.ToLower(why[0])}{why[1..]}");
            else if (!izzy.GetComponent<Interactions>().HomeCare(this, care)) Ui.Toast("pets", "Agora não dá. Tente de novo.");
        }
    }
}
