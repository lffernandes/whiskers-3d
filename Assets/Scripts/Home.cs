using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Cama da Izzy: dormir leva sempre pra manha do dia seguinte, perguntando antes.
    // A coreografia (sentar, escurecer, acordar ao lado da cama) e do Interactions; aqui ficam a pergunta e a cortina escura.
    // Este ponto fica no chao ao lado da cama, com o +z virado pra fora dela.
    public class Home : Spot
    {
        /// <summary>Dormindo: o relogio espera.</summary>
        public static bool Asleep;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Asleep = false;

        public Collider bed;

        VisualElement dark;
        Label when;

        protected override (string, string)? Offer => ("bedtime", "Dormir");

        public override void Use()
        {
            var now = GameTime.Instance;
            izzy.Frozen = true;
            int day = now.Day + 1;
            Ui.Confirm("bedtime", $"Dormir até amanhã?", $"Agora é {GameTime.Name(now.Current).ToLower()}. A Izzy acorda de manhã, no dia seguinte ({GameTime.WeekDay(day)}, dia {day}).", "Dormir", "Agora não",
                       () => { izzy.Frozen = false; Sleep(); }, () => izzy.Frozen = false);
        }

        /// <summary>Dorme sem perguntar (a pergunta ja foi respondida; teste automatico).</summary>
        public bool Sleep() => izzy.GetComponent<Interactions>().Sleep(this);

        /// <summary>Cortina: 0 aberta, 1 escuro total.</summary>
        internal void Dark(float k)
        {
            if (dark == null)
            {
                dark = Ui.El("layer", Ui.Overlay(new GameObject("Cortina do sono")));
                dark.pickingMode = PickingMode.Ignore;
                dark.style.backgroundColor = new Color(0.07f, 0.06f, 0.13f);
                dark.style.alignItems = Align.Center; dark.style.justifyContent = Justify.Center;
                Ui.Icon("bedtime", "icon--xl icon--honey", dark);
                when = Ui.Text("", "title", dark);
                when.style.color = new Color(0.98f, 0.95f, 0.9f);
            }
            dark.style.opacity = k;
            Ui.Show(dark, k > 0.001f);
        }

        internal void NextMorning()
        {
            var t = GameTime.Instance;
            t.NextMorning();   // grava o jogo (PeriodChanged)
            Dark(1f);
            when.text = $"{GameTime.WeekDay(t.Day)}, {GameTime.Name(t.Current).ToLower()}";
        }

        void OnDestroy() => Asleep = false;
    }
}
