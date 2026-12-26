using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Ciclo manha/tarde/noite (GDD §6.4, §8.2 regra 1, §14.3 paleta, §15.3 HUD).
    // O tempo nunca corre sozinho: so encerrar uma saida (SaveGame) e dormir (Home) trocam o periodo. Cada periodo tem a sua hora fixa de luz.
    public class GameTime : MonoBehaviour
    {
        public enum Period { Manha, Tarde, Noite }

        public static GameTime Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Instance = null; PeriodChanged = null; LightsChanged = null; }   // Play rapido: sem restos do Play anterior
        public static event Action<Period> PeriodChanged;

        public Light sun;
        /// <summary>Claridade do periodo (0,3 de noite a 1 de dia), pra particula sem luz propria nao brilhar no escuro.</summary>
        public static float Daylight => Instance == null || Instance.sun == null ? 1f : Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.15f, 0.9f, Instance.sun.intensity));

        public int Day { get; private set; } = 1;
        public Period Current { get; private set; } = Period.Manha;
        /// <summary>Ela dormiu a noite e o dia acabou de virar (falso quando so abriu o jogo salvo).</summary>
        public bool Turned { get; private set; }

        // Postes e janelas: acendem no fim da tarde (por do sol) e apagam no comeco da manha.
        public static event Action<bool> LightsChanged;
        public bool LightsOn { get; private set; }
        [Tooltip("Hora do dia (0-3: manha, tarde, noite) em que as luzes da rua acendem.")]
        public float lightsOnAt = 1.82f;
        [Tooltip("Hora do dia em que apagam (ja de manha).")]
        public float lightsOffAt = 0.12f;

        /// <summary>Hora da luz na escala da Curve (0 = amanhecer, 1 = meio-dia, 2 = anoitecer).</summary>
        public float DayTime => Current switch { Period.Manha => 0.55f, Period.Tarde => 1.5f, _ => 2.4f };

        // Curva do dia (GDD §14.3).
        // (hora, cor do sol, intensidade, altura do sol, direcao do sol, forca da sombra, ambiente, fundo)
        // Sombra: forte ao meio-dia, suave de manha/tarde, quase some no crepusculo; a lua faz sombra fraca.
        static readonly (float t, string sun, float intensity, float pitch, float yaw, float shadow, string ambient, string sky)[] Curve =
        {
            (0.00f, "#FFC38A", 0.60f, 12f, -70f, 0.45f, "#8C7F9A", "#E9C6B8"),  // amanhecer
            (0.40f, "#FFDCA4", 1.20f, 40f, -40f, 0.70f, "#B0A2A8", "#CDE8EC"),  // manha dourada
            (1.00f, "#FFF0D8", 1.10f, 65f,   0f, 0.85f, "#A99FA8", "#C4E4EE"),  // meio-dia (sem estourar o chao claro)
            (1.55f, "#FFB868", 1.05f, 32f,  45f, 0.70f, "#A88E86", "#F2C9A0"),  // tarde ambar
            (1.85f, "#FF9A5C", 0.60f, 12f,  65f, 0.35f, "#7A6276", "#D98C78"),  // por do sol (luzes acendem)
            (2.10f, "#9A8FD0", 0.25f,  6f,  75f, 0.10f, "#3A3852", "#3A3456"),  // crepusculo
            (2.40f, "#7F95D0", 0.12f, 50f, -35f, 0.20f, "#1D2236", "#10131F"),  // noite (lua)
            (3.00f, "#8A9CD4", 0.15f, 40f, -55f, 0.20f, "#252A40", "#1A1E30"),  // madrugada
        };

        static readonly Color Paper = new(0.965f, 0.906f, 0.808f);   // #F6E7CE, creme do papel de aquarela
        [Tooltip("Acabamento aquarela no cenario (0 desliga). Personagens tem _WcAmount 0 e ficam nitidos.")]
        [Range(0f, 1f)] public float watercolor = 0.6f;

        [Tooltip("Sombra lilas no cenario com sol quente (0 desliga: a sombra pega o laranja do sol e vira marrom).")]
        [Range(0f, 1f)] public float lilacShadow = 0.75f;

        void Awake() { Instance = this; Finish(); }
        void OnValidate() => Finish();
        void Finish() { Shader.SetGlobalFloat("_Watercolor", watercolor); Shader.SetGlobalFloat("_SombraLilas", lilacShadow); }

        void Start()
        {
            Apply();
            UpdateLight();
        }

        void Update() => UpdateLight();

        /// <summary>O periodo seguinte, ao encerrar uma saida ou dormir. So a noite vira o dia.</summary>
        public static (int day, Period period) After(int day, Period p) => p == Period.Noite ? (day + 1, Period.Manha) : (day, p + 1);

        /// <summary>Dormir: passa um periodo. Verdadeiro = era noite e o dia virou.</summary>
        public bool Sleep()
        {
            bool turned = Current == Period.Noite;
            (Day, Current) = After(Day, Current);
            if (turned)
            {
                Dawn(PhotoMode.Taken, FindAnyObjectByType<Whiskbook>()?.HomeCount ?? 0);
                if (Garden.Instance != null) Garden.Instance.Night(Day);   // antes do Apply: o save desta manha ja leva as plantas crescidas
            }
            Turned = turned;
            Apply();
            Turned = false;
            return turned;
        }

        /// <summary>Espera ate a noite do mesmo dia (feira, no banco da praca). Falso = ja e noite.</summary>
        public bool Evening()
        {
            if (Current == Period.Noite) return false;
            Current = Period.Noite;
            Apply();
            UpdateLight();
            return true;
        }

        /// <summary>Contas do comeco do dia, pro resumo ao acordar (Home).</summary>
        public int DawnPhotos { get; private set; }
        public int DawnHome { get; private set; }
        void Dawn(int photos, int home) { DawnPhotos = photos; DawnHome = home; }

        public void Write(SaveData d) { d.day = Day; d.period = Current; d.dawnDay = Day; d.dawnPhotos = DawnPhotos; d.dawnHome = DawnHome; }
        public void Read(SaveData d)
        {
            Day = d.day; Current = d.period;
            if (d.dawnDay == d.day) Dawn(d.dawnPhotos, d.dawnHome);
            else Dawn(d.photosTaken, d.requests.FindAll(r => r.state == Whiskbook.RequestState.Delivered).Count);   // o dia virou na viagem (ou save antigo): conta daqui
        }

        // Interpola a curva do dia na hora atual; roda todo frame.
        void UpdateLight()
        {
            // personagens legiveis fora do poste: piso de luz fria so neles (WhiskersToon)
            Shader.SetGlobalColor(LuzGenteId, Current == Period.Noite ? NightPeople : Color.black);
            float t = DayTime;
            int i = 0;
            while (i < Curve.Length - 2 && t > Curve[i + 1].t) i++;
            var a = Curve[i];
            var b = Curve[i + 1];
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.t, b.t, t));

            if (sun != null)
            {
                sun.color = Color.Lerp(Hex(a.sun), Hex(b.sun), k);
                sun.intensity = Mathf.Lerp(a.intensity, b.intensity, k);
                // girar a cada quadro desliza a grade do mapa de sombras e toda borda treme: so mexe quando juntou 0,25 grau
                var turn = Quaternion.Slerp(Quaternion.Euler(a.pitch, a.yaw, 0f), Quaternion.Euler(b.pitch, b.yaw, 0f), k);
                if (Quaternion.Angle(sun.transform.rotation, turn) > 0.25f) sun.transform.rotation = turn;
                sun.shadowStrength = Mathf.Lerp(a.shadow, b.shadow, k);
            }
            RenderSettings.ambientLight = Color.Lerp(Hex(a.ambient), Hex(b.ambient), k);
            if (Camera.main != null) Camera.main.backgroundColor = Color.Lerp(Hex(a.sky), Hex(b.sky), k);
            // neblina um pouco mais clara que o ceu: o mar some num horizonte visivel, em qualquer periodo
            // a noite o clareado quase some: neblina branca deixava mar, morros e ceu cinza-claros
            float nightK = sun != null ? 1f - Mathf.InverseLerp(0.15f, 0.6f, sun.intensity) : 0f;
            // de dia puxa pro creme do papel (luz quente), nao pro branco; a noite quase nao clareia
            if (Camera.main != null) RenderSettings.fogColor = Color.Lerp(Camera.main.backgroundColor, Color.Lerp(Paper, Color.white, nightK), Mathf.Lerp(0.26f, 0.05f, nightK));
            if (Look.Instance != null) RenderSettings.fogColor = Look.Instance.Hazed(RenderSettings.fogColor);
            // ceu (Whiskers/Sky): horizonte = neblina, alto = cor do periodo mais funda
            var skyCol = Color.Lerp(Hex(a.sky), Hex(b.sky), k);
            Shader.SetGlobalColor(SkyHorizonId, RenderSettings.fogColor.linear);   // SetGlobalColor nao converte: sem .linear o ceu saia claro (cinza de noite)
            Color.RGBToHSV(skyCol, out float hh, out float ss, out float vv);
            var top = Color.HSVToRGB(hh, Mathf.Min(1f, ss * 1.5f + 0.08f), vv * 0.82f);
            if (sun != null) top = Color.Lerp(top, Hex("#58AEE0"), Mathf.InverseLerp(0.3f, 0.75f, -sun.transform.forward.y) * (1f - nightK));   // sol alto: azul limpo, nao cinza
            Shader.SetGlobalColor(SkyTopId, top.linear);
            if (sun != null)
            {
                float night = 1f - Mathf.InverseLerp(0.15f, 0.6f, sun.intensity);
                var dir = -sun.transform.forward;
                Shader.SetGlobalVector(SkySunDirId, new Vector4(dir.x, dir.y, dir.z, night));
                Shader.SetGlobalColor(SkySunColorId, sun.color.linear);
            }

            bool on = t >= lightsOnAt || t < lightsOffAt;
            if (on != LightsOn)
            {
                LightsOn = on;
                LightsChanged?.Invoke(on);
            }
        }

        void Apply()
        {
            // Luzes da rua reavaliadas na hora (ex.: dormiu de noite -> manha apaga na hora certa).
            LightsChanged?.Invoke(LightsOn = DayTime >= lightsOnAt || DayTime < lightsOffAt);

            // Quem so existe em certos periodos (gato noturno, tutora dormindo).
            foreach (var a in FindObjectsByType<PeriodAvailability>(FindObjectsInactive.Include))
                a.Refresh(Current);

            PeriodChanged?.Invoke(Current);
            Debug.Log($"[GameTime] Dia {Day} - {Current}");
        }

        static readonly Color NightPeople = new(0.30f, 0.32f, 0.42f);   // linear
        static readonly int LuzGenteId = Shader.PropertyToID("_LuzGente");
        static readonly int SkyHorizonId = Shader.PropertyToID("_SkyHorizon"), SkyTopId = Shader.PropertyToID("_SkyTop"),
                            SkySunDirId = Shader.PropertyToID("_SkySunDir"), SkySunColorId = Shader.PropertyToID("_SkySunColor");

        static readonly System.Collections.Generic.Dictionary<string, Color> hexCache = new();
        static Color Hex(string h)   // convertida uma vez por cor (era 8 conversoes por quadro)
        {
            if (!hexCache.TryGetValue(h, out var c)) hexCache[h] = c = ColorUtility.TryParseHtmlString(h, out var p) ? p : Color.magenta;
            return c;
        }

        public static string Name(Period p) => p == Period.Manha ? "Manhã" : p == Period.Tarde ? "Tarde" : "Noite";
        /// <summary>"de manhã", "à tarde", "à noite".</summary>
        public static string When(Period p) => p == Period.Manha ? "de manhã" : p == Period.Tarde ? "à tarde" : "à noite";

        // Relogio do HUD (GDD §15.3): sol/por do sol/lua, dia e periodo.
        VisualElement clockIcon;
        Label dayLabel, placeLabel;

        static readonly string[] Week = { "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado", "Domingo" };
        /// <summary>Dia 1 do jogo e' uma segunda-feira.</summary>
        public static string WeekDay(int day) => Week[(day - 1) % 7];

        void BuildClock()
        {
            var card = Ui.El("card clock");
            Ui.Corner("hud-tl").Insert(0, card);
            clockIcon = Ui.Icon("light_mode", "", card);
            var col = Ui.El("grow", card);
            dayLabel = Ui.Text("", "title", col);
            placeLabel = Ui.Text("", "caption", col);
        }

        string shownIcon; int shownDay = -1;
        void LateUpdate()
        {
            if (clockIcon == null) { BuildClock(); shownIcon = null; }
            float t = DayTime;
            string icon = t < 1f ? "light_mode" : t < 2.1f ? "wb_twilight" : "dark_mode";
            if (icon != shownIcon || Day != shownDay)   // so mexe no relogio quando muda (sem texto novo por quadro)
            {
                shownIcon = icon; shownDay = Day;
                Ui.SetIcon(clockIcon, icon);
                clockIcon.EnableInClassList("icon--honey", icon == "light_mode");
                clockIcon.EnableInClassList("icon--terracotta", icon == "wb_twilight");
                clockIcon.EnableInClassList("icon--lilac", icon == "dark_mode");
                dayLabel.text = $"Dia {Day}, {Name(Current).ToLower()}";
                var here = Worlds.Here;
                placeLabel.text = $"{WeekDay(Day)}, {(here != null && here.outing ? $"em saída: {here.name}" : Fair.Open ? "na ilha. Feira de adoção na praça!" : Current == Period.Noite ? "na ilha. Saídas e entregas voltam de manhã." : Fair.Ahead ? "na ilha. Feira de adoção hoje à noite." : "na ilha")}";
            }
            // A noite os paineis pegam a luz quente das janelas (classe .night no guia).
            Ui.Root.EnableInClassList("night", LightsOn);
        }
    }
}
