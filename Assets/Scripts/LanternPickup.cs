using UnityEngine;

namespace Whiskers
{
    // Lanterna esperando em cima da mesa da sala. O que decide se ela aparece e so a mochila: quem ja tem uma (save antigo
    // incluso) nunca ve a segunda, e nao ha outro registro pra ficar em desacordo.
    public class LanternPickup : Spot
    {
        const string Id = "lanterna";
        Inventory inv; GameObject model;

        protected override void Start()
        {
            base.Start();
            inv = izzy != null ? izzy.GetComponent<Inventory>() : null;
            model = transform.childCount > 0 ? transform.GetChild(0).gameObject : null;
        }

        protected override (string icon, string label)? Offer => inv == null || inv.Has(Id) ? null : ("flashlight", "Pegar a lanterna");
        public override void Use() => izzy.GetComponent<Interactions>().Take(this);

        /// <summary>Passa pra mochila. Falso = ela ja tinha.</summary>
        public bool Give(Inventory bag)
        {
            if (bag.Has(Id)) return false;
            bag.Add(Id);
            return true;
        }

        protected override void Update()
        {
            if (model != null && inv != null && model.activeSelf == inv.Has(Id)) model.SetActive(!inv.Has(Id));
            base.Update();
        }
    }
}
