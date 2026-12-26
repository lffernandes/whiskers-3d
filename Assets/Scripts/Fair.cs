using UnityEngine;

namespace Whiskers
{
    // Feira de adocao: todo sabado a noite, na Praca dos Gatos. O calendario e regra pura; a cena so mostra a mesa e as luzes enquanto ela esta aberta.
    // Quem adota quem e do Adopter. Perder a feira nao muda nada: os gatos seguem acolhidos ate o sabado seguinte.
    public class Fair : MonoBehaviour
    {
        public const string Host = "Praça dos Gatos";
        /// <summary>Dia 1 e segunda-feira.</summary>
        public static bool On(int day) => (day - 1) % 7 == 5;
        /// <summary>Dias ate a proxima (0 = hoje).</summary>
        public static int DaysTo(int day) => (5 - (day - 1) % 7 + 7) % 7;
        public static bool OpenAt(int day, GameTime.Period p) => On(day) && p == GameTime.Period.Noite;
        /// <summary>E hoje, mas ainda nao anoiteceu.</summary>
        public static bool AheadAt(int day, GameTime.Period p) => On(day) && p != GameTime.Period.Noite;

        public static bool Open => GameTime.Instance is { } g && OpenAt(g.Day, g.Current);
        public static bool Ahead => GameTime.Instance is { } g && AheadAt(g.Day, g.Current);

        /// <summary>"hoje à noite", "agora", "amanhã à noite", "sábado à noite, em 4 dias".</summary>
        public static string When(int day, GameTime.Period p)
        {
            if (OpenAt(day, p)) return "agora";
            int n = DaysTo(day);
            return n == 0 ? "hoje à noite" : n == 1 ? "amanhã à noite" : $"sábado à noite, em {n} dias";
        }

        public GameObject stage;   // mesa, faixa e luzinhas
        int told;                  // sabado que o celular ja avisou

        public static Fair Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake() => Instance = this;
        void OnEnable() => GameTime.PeriodChanged += Refresh;
        void OnDisable() => GameTime.PeriodChanged -= Refresh;
        void Start() => stage.SetActive(Open);

        void Refresh(GameTime.Period p)
        {
            int day = GameTime.Instance.Day;
            stage.SetActive(Open);
            if (!AheadAt(day, p) || told == day || Plaza.Waiting().Count == 0) return;
            told = day;
            FindAnyObjectByType<Whiskbook>()?.AddPost(Host, "Hoje à noite tem feira de adoção aqui na praça.");
        }

        public void Write(SaveData d) => d.fairTold = told;
        public void Read(SaveData d) => told = d.fairTold;
    }
}
