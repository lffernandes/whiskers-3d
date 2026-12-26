using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Comedouro da praca: a Izzy poe uma comida da mochila, os gatos vem e comem uma porcao cada um. Vazio nao faz mal a ninguem.
    public class FoodBowl : Spot
    {
        public string id;
        public Transform cat;            // onde o gato fica pra comer, virado pro pote
        [Min(1), Tooltip("Quantos gatos comem com um item.")] public int servings = 2;
        [Tooltip("Tamanho da comida neste pote (a porcao de mao e menor).")] public float foodScale = 1.6f;

        public Item Food { get; private set; }
        public int Left { get; private set; }
        public bool Empty => Left <= 0;
        GameObject shown; string shownId;

        public void Set(Item food, int left)
        {
            Food = left > 0 ? food : null; Left = Food == null ? 0 : left;
            Show();
        }

        /// <summary>Poe um item inteiro. Falso = ainda tem comida.</summary>
        public bool Fill(Item food) { if (!Empty || food is not { food: true }) return false; Set(food, servings); return true; }

        /// <summary>Um gato comeu a sua porcao. Uma vez por refeicao.</summary>
        public bool Eat() { if (Empty) return false; Set(Food, Left - 1); return true; }

        void Show()
        {
            if (!Application.isPlaying) return;
            if (shownId != Food?.id) { if (shown != null) Destroy(shown); shown = Food == null ? null : Props.Spawn(Food.prop, transform); shownId = Food?.id; }
            if (shown == null) return;
            float k = Left / (float)servings;
            shown.transform.localPosition = Vector3.up * 0.012f; shown.transform.localRotation = Quaternion.identity;
            shown.transform.localScale = new Vector3(foodScale * Mathf.Lerp(0.72f, 1f, k), foodScale * 0.85f * Mathf.Lerp(0.6f, 1f, k), foodScale * Mathf.Lerp(0.72f, 1f, k));
        }

        protected override (string, string)? Offer => Empty ? ("rice_bowl", "Pôr comida") : ("check", $"{Food.name} no pote: {(Left == 1 ? "1 porção" : $"{Left} porções")}");

        Ui.Screen screen;
        public override void Use()
        {
            if (!Empty) { Ui.Toast("rice_bowl", "Já tem comida. Os gatos comem quando quiserem."); return; }
            var inv = izzy.GetComponent<Inventory>();
            void Close() { screen.Show(false); screen.scrim.RemoveFromHierarchy(); izzy.Frozen = false; }
            screen = Ui.NewScreen("rice_bowl", "Pôr comida no pote", Close);
            Button first = null;
            foreach (var it in Items.All)
            {
                if (!it.food || inv.Count(it.id) == 0) continue;
                var food = it;
                var row = Ui.El("card card--dim shop-row", screen.body);
                Ui.Icon(food.icon, "", row);
                var col = Ui.El("grow", row);
                Ui.Text(food.name, "strong", col);
                Ui.Text($"Dá para {servings} gatos.", "caption", col);
                Ui.Chip("backpack", $"x{inv.Count(food.id)}", "chip--leaf", row);
                var b = Ui.Btn("rice_bowl", "Pôr", () => { Close(); if (!izzy.GetComponent<Interactions>().FillBowl(this, food)) Ui.Toast("rice_bowl", "Agora não dá. Tente de novo."); }, "btn--primary", row);
                first ??= b;
            }
            screen.foot.Insert(0, Ui.Text(first != null ? "Uma comida por vez em cada pote." : "Você não tem comida na mochila. O mercado e o pet shop vendem.", "caption"));
            izzy.Frozen = true;
            screen.Show(true);
            first?.schedule.Execute(() => first.Focus());
        }
    }
}
