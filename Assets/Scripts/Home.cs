using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Cama da Izzy: dormir passa um periodo (manha, tarde, noite, manha do dia seguinte), perguntando antes.
    // A coreografia (sentar, escurecer, acordar ao lado da cama) e do Interactions; aqui ficam a pergunta e a cortina escura.
    // Este ponto fica no chao ao lado da cama, com o +z virado pra fora dela.
    public class Home : Spot
    {
        /// <summary>Dormindo: o relogio espera.</summary>
        public static bool Asleep;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Asleep = false;

        public Collider bed;
        public Vector3 pillow, feet;   // onde ela deita (mundo)

        VisualElement dark;
        Label when, yesterday;
        Light[] lamps; float[] power;

        /// <summary>De manha ela so descansa ate a tarde; depois disso, dorme.</summary>
        public static string Verb(GameTime.Period p) => p == GameTime.Period.Manha ? "Descansar" : "Dormir";
        protected override (string, string)? Offer => ("bedtime", Verb(GameTime.Instance != null ? GameTime.Instance.Current : GameTime.Period.Noite));

        public override void Use()
        {
            var now = GameTime.Instance;
            izzy.Frozen = true;
            var (day, next) = GameTime.After(now.Day, now.Current);
            string title = next == GameTime.Period.Tarde ? "Descansar até a tarde?" : next == GameTime.Period.Noite ? "Dormir até a noite?" : "Dormir até amanhã?";
            string wake = day == now.Day ? next == GameTime.Period.Tarde ? "A Izzy se levanta à tarde, no mesmo dia." : "A Izzy acorda à noite, no mesmo dia." : $"A Izzy acorda de manhã, no dia seguinte ({GameTime.WeekDay(day)}, dia {day}).";
            string fair = Fair.Open ? "\n\nA feira de adoção é agora. Dormindo, a próxima é no sábado que vem. Os gatos continuam bem na praça." : "";
            Ui.Confirm("bedtime", title, $"Agora é {GameTime.Name(now.Current).ToLower()}. {wake}{fair}", Verb(now.Current), "Agora não",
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
                yesterday = Ui.Text("", "body", dark);
                yesterday.style.color = new Color(0.86f, 0.82f, 0.9f); yesterday.style.marginTop = 8;
            }
            if (k <= 0.001f) when.text = yesterday.text = "";
            dark.style.opacity = k;
            Ui.Show(dark, k > 0.001f);
        }

        /// <summary>O que se le na cortina escura.</summary>
        internal void Caption(string text) { Dark(0.002f); when.text = text; }

        /// <summary>Abajur da cabeceira: 1 aceso como estava, 0 apagado.</summary>
        internal void Lamp(float k)
        {
            if (lamps == null)
            {
                lamps = System.Array.FindAll(FindObjectsByType<Light>(), l => l.type == LightType.Point && Vector3.Distance(l.transform.position, pillow) < 1.8f);
                power = System.Array.ConvertAll(lamps, l => l.intensity);
            }
            for (int i = 0; i < lamps.Length; i++) lamps[i].intensity = power[i] * k;
        }

        /// <summary>O dia que acabou, numa linha.</summary>
        public static string Recap(int photos, string home) =>
            home != null ? $"Ontem {home} voltou para casa."
            : photos > 0 ? $"Ontem a Izzy tirou {photos} {(photos == 1 ? "foto" : "fotos")}."
            : "Ontem foi um dia tranquilo.";

        internal void WakeUp()
        {
            var t = GameTime.Instance;
            var recap = Recap(PhotoMode.Taken - t.DawnPhotos, izzy.GetComponent<Whiskbook>().HomeSince(t.DawnHome));
            bool turned = t.Sleep();   // grava o jogo (PeriodChanged)
            Dark(1f);
            when.text = $"{GameTime.WeekDay(t.Day)}, {GameTime.Name(t.Current).ToLower()}";
            if (!turned) { yesterday.text = ""; return; }   // cochilo: ainda e o mesmo dia
            var garden = Garden.Instance != null ? Garden.Instance.Morning : null;
            yesterday.text = garden != null ? $"{recap}\n{garden}" : recap;
        }

        void OnDestroy() => Asleep = false;
    }
}
