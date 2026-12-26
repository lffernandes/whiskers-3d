using UnityEngine;

namespace Whiskers
{
    // Casinha de abrigo na praca. +z aponta pra porta. Com um gato sem tutor na caixa, E acolhe; com alguem dormindo dentro, E chama.
    // Ocupado se ve de longe: o fio vermelho com o coracao amarrado na porta.
    public class Shelter : Spot
    {
        public string id;
        public Transform bed, door;      // onde ele deita; o chao na frente da porta
        public GameObject tied;          // o fio na porta

        StreetCat owner;
        public StreetCat Owner { get => owner; internal set { owner = value; if (tied != null) tied.SetActive(value != null); } }
        /// <summary>Quem esta la dentro agora.</summary>
        [System.NonSerialized] public HouseCat guest;

        protected override void Start() { base.Start(); if (tied != null) tied.SetActive(owner != null); }

        /// <summary>Por que este gato nao pode ser acolhido (null = pode).</summary>
        public static string Refuse(string name, string tutor) => tutor == null ? null : $"{name} tem família: {tutor} está procurando. Leve para casa.";

        protected override (string, string)? Offer
        {
            get
            {
                var c = StreetCat.Carried();
                if (c != null) return c.resident ? ("home", $"Deixar {c.catName} no abrigo") : c.SoughtBy != null || Owner == null ? ("home", $"Acolher {c.catName}") : ("home", $"Abrigo de {Owner.catName}. Acolher {c.catName} em outro");
                if (guest != null) return ("pets", $"Chamar {guest.name}");
                return Owner != null ? ("home", $"Abrigo de {Owner.catName}") : ("home", "Abrigo livre");
            }
        }

        public override void Use()
        {
            var c = StreetCat.Carried();
            if (c != null)
            {
                if (Refuse(c.catName, c.SoughtBy) is { } why) Ui.Toast("home", why);
                else if (!izzy.GetComponent<Interactions>().TakeIn(c, this)) Ui.Toast("home", "Agora não dá. Tente de novo.");
            }
            else if (guest != null) guest.Wake();
            else if (Owner != null) Ui.Toast("pets", $"{Owner.catName} mora aqui e está passeando pela praça.");
            else Ui.Toast("home", "Um gato sem tutor pode morar aqui até a feira de adoção. Traga ele na caixa de transporte.");
        }
    }
}
