using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Cama da Izzy: dormir passa um periodo (manha, tarde, noite; da noite pra manha vira o dia), sempre perguntando antes.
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

        static string Next(GameTime.Period p) => p switch { GameTime.Period.Manha => "à tarde", GameTime.Period.Tarde => "à noite", _ => "de manhã" };

        public override void Use()
        {
            var now = GameTime.Instance;
            izzy.Frozen = true;
            string wake = Next(now.Current), day = now.Current == GameTime.Period.Noite ? $"{GameTime.WeekDay(now.Day + 1)}, dia {now.Day + 1}" : $"{GameTime.WeekDay(now.Day)}, dia {now.Day}";
            Ui.Confirm("bedtime", $"Dormir e acordar {wake}?", $"Agora é {GameTime.Name(now.Current).ToLower()}. A Izzy acorda no começo do próximo período ({day}).", "Dormir", "Agora não",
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

        /// <summary>Um periodo so, mesmo que o relogio tenha virado sozinho enquanto ela se deitava.</summary>
        internal void Advance(GameTime.Period from)
        {
            var t = GameTime.Instance;
            if (t.Current == from) t.Advance();   // grava o jogo (PeriodChanged)
            Dark(1f);
            when.text = $"{GameTime.WeekDay(t.Day)}, {GameTime.Name(t.Current).ToLower()}";
        }

        void OnDestroy() => Asleep = false;
    }
}
