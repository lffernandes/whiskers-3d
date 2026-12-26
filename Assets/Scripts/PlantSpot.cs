using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Vaga do canteiro dos gatos: E planta (escolhendo a especie), rega o canteiro ou colhe, conforme o que falta.
    // A regra e do Plot; a coreografia, do Interactions; aqui ficam a dica, a escolha da semente e o que se ve.
    public class PlantSpot : Spot
    {
        public GardenBed owner;
        public Renderer soil;
        public Material dry, wet;

        public readonly Plot Plot = new();
        public Crop Crop => CropBook.Get(Plot.crop);
        public Transform Bed => owner.transform;
        public bool Ripe => Plot.Ripe(Crop);
        public bool Spent => Plot.Spent(Crop);
        public bool Thirsty => !Plot.Empty && !Plot.watered && !Plot.Grown(Crop);

        /// <summary>Quem esta mexendo nela agora, gato comendo ou a Izzy colhendo: um de cada vez.</summary>
        [System.NonSerialized] public Object User;
        [Tooltip("Do meio do canteiro ate o gato que come (m).")] public float graze = 0.86f;
        /// <summary>Uma mordida do gato: some uma porcao, e a planta baixa.</summary>
        public bool Bite() { if (!Plot.Bite(Crop)) return false; Show(false); return true; }

        protected override bool BeforeCats => true;

        static string Days(int n) => n == 1 ? "falta 1 dia" : $"faltam {n} dias";

        protected override (string, string)? Offer
        {
            get
            {
                if (Plot.Empty) return ("broto", "Plantar");
                var c = Crop;
                if (Spent) return ("broto", "Plantar de novo. Os gatos comeram tudo");
                if (User is HouseCat eater) return ("pets", $"{eater.name} está comendo");
                if (Ripe) { var p = Items.Get(c.product); return (p.icon, $"Colher {p.name.ToLower()} (+{c.yield})"); }
                if (Plot.watered) return ("check", $"{c.name}: regado hoje, {Days(Plot.Left(c))}");
                return ("water_drop", Plot.thirsty ? $"Regar. {c.name} ficou sem água e esperou, {Days(Plot.Left(c))}" : $"Regar. {c.name}, {Days(Plot.Left(c))}");
            }
        }

        public override void Use()
        {
            var act = izzy.GetComponent<Interactions>();
            if (Plot.Empty || Spent) { Choose(); return; }
            if (User is HouseCat eater) { Ui.Toast("pets", $"{eater.name} está comendo. Espere um pouquinho."); return; }
            if (Ripe) { if (!act.Harvest(this)) Later(); return; }
            if (Plot.watered) { Ui.Toast("water_drop", $"{Crop.name} já tem água por hoje. Cresce quando a Izzy dormir."); return; }
            if (!act.Water(owner)) Later();
        }
        static void Later() => Ui.Toast("broto", "Agora não dá. Tente de novo.");

        /// <summary>Colhe pra mochila: o item entra e a vaga esvazia juntos, uma vez so.</summary>
        public bool Harvest(Inventory inv)
        {
            var c = Crop;
            if (!Plot.Ripe(c)) return false;
            Plot.Clear();
            inv.Add(c.product, c.yield);
            Show(false);
            return true;
        }

        // ---------- o que se ve ----------
        GameObject plant, model;
        MaterialPropertyBlock tint;
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        protected override void Start() { base.Start(); Show(false); }

        /// <summary>Planta e terra conforme o Plot. grow: a troca de etapa aparece crescendo.</summary>
        public void Show(bool grow)
        {
            var c = Crop;
            int stage = Plot.Empty || c == null ? -1 : Plot.Stage(c);
            var want = stage < 0 || stage >= c.stages.Length ? null : c.stages[stage];
            if (want != model)
            {
                if (plant != null) { if (Application.isPlaying) Destroy(plant); else DestroyImmediate(plant); }
                plant = want != null ? Instantiate(want, transform) : null;
                model = want;
                rise = plant != null && grow ? 0f : 1f;
                if (plant != null) { plant.transform.localPosition = Vector3.zero; plant.transform.localRotation = Quaternion.Euler(0f, 70f * transform.GetSiblingIndex(), 0f); plant.transform.localScale = Vector3.one * Mathf.Max(0.01f, rise); }
            }
            if (plant != null && rise >= 1f) plant.transform.localScale = Full;
            if (soil == null) return;
            soil.SetPropertyBlock(null);
            soil.sharedMaterial = Plot.watered ? wet : dry;
        }
        float rise = 1f;
        // cada porcao comida baixa a planta; no fim sobra o toco
        Vector3 Full { get { float k = Plot.eaten == 0 || Crop == null ? 1f : Mathf.Lerp(1f, 0.22f, Plot.eaten / (float)Crop.bites); return new Vector3(Mathf.Lerp(0.85f, 1f, k), k, Mathf.Lerp(0.85f, 1f, k)); } }

        /// <summary>A terra escurecendo enquanto a agua cai (0 seca, 1 molhada).</summary>
        public void Wet(float k)
        {
            if (soil == null) return;
            tint ??= new MaterialPropertyBlock();
            tint.SetColor(Base, Color.Lerp(dry.GetColor(Base), wet.GetColor(Base), k));
            soil.SetPropertyBlock(tint);
        }

        protected override void Update()
        {
            base.Update();
            if (rise >= 1f || plant == null) return;
            rise = Mathf.Min(1f, rise + Time.deltaTime * 2.5f);
            plant.transform.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, rise);
        }

        // ---------- escolha da semente ----------
        Ui.Screen screen;
        void Choose()
        {
            var inv = izzy.GetComponent<Inventory>();
            void Close() { screen.Show(false); screen.scrim.RemoveFromHierarchy(); izzy.Frozen = false; }
            screen = Ui.NewScreen("broto", "Plantar no canteiro", Close);
            bool any = false; Button first = null;
            foreach (var c in CropBook.Now.crops)
            {
                var crop = c; var seed = Items.Get(c.seed); var product = Items.Get(c.product); int n = inv.Count(c.seed);
                var row = Ui.El("card card--dim shop-row", screen.body);
                Ui.Icon(seed.icon, "", row);
                var col = Ui.El("grow", row);
                Ui.Text(c.name, "strong", col);
                Ui.Text($"{c.nights} dias com água. Rende {c.yield} {product.name.ToLower()}.", "caption", col);
                Ui.Chip("backpack", n == 0 ? "sem semente" : n == 1 ? "1 semente" : $"{n} sementes", n == 0 ? "chip--rose" : "chip--leaf", row);
                var b = Ui.Btn("broto", "Plantar", () => { Close(); if (!izzy.GetComponent<Interactions>().Plant(this, crop)) Later(); }, "btn--primary", row);
                b.SetEnabled(n > 0);
                if (n > 0) { any = true; first ??= b; }
            }
            screen.foot.Insert(0, Ui.Text(any ? "Cada vaga leva uma semente." : "O pet shop da ilha vende sementes.", "caption"));
            izzy.Frozen = true;
            screen.Show(true);
            first?.schedule.Execute(() => first.Focus());
        }
    }
}
