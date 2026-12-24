using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Ciclo manha/tarde/noite (GDD §6.4, §8.2 regra 1, §14.3 paleta, §15.3 HUD).
    // Periodo corre em tempo real; a noite acaba -> Izzy volta pra casa e dorme sozinha (fail-soft §10.2).
    public class GameTime : MonoBehaviour
    {
        public enum Period { Manha, Tarde, Noite }

        public static GameTime Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Instance = null; PeriodChanged = null; LightsChanged = null; }   // Play rapido: sem restos do Play anterior
        public static event Action<Period> PeriodChanged;

        [Tooltip("Segundos reais por periodo (GDD §12 sistema 4, a balancear).")]
        public float periodSeconds = 120f;
        public Light sun;

        public int Day { get; private set; } = 1;
        public Period Current { get; private set; } = Period.Manha;
        public float Progress => elapsed / periodSeconds;

        // Postes e janelas: acendem no fim da tarde (por do sol) e apagam no comeco da manha.
        public static event Action<bool> LightsChanged;
        public bool LightsOn { get; private set; }
        [Tooltip("Hora do dia (0-3: manha, tarde, noite) em que as luzes da rua acendem.")]
        public float lightsOnAt = 1.82f;
        [Tooltip("Hora do dia em que apagam (ja de manha).")]
        public float lightsOffAt = 0.12f;

        /// <summary>Hora continua do dia: 0 = inicio da manha, 1 = inicio da tarde, 2 = inicio da noite, 3 = fim.</summary>
        public float DayTime => (int)Current + Mathf.Clamp01(Progress);

        /// <summary>Mochila, celular ou conversa aberta: o dia espera (GDD §15.2).</summary>
        [System.NonSerialized] public bool Hold;

        float elapsed;

        // Curva do dia (GDD §14.3): o sol anda e a luz muda o tempo todo, nao so na troca de periodo.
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

        void Awake() { Instance = this; Shader.SetGlobalFloat("_Watercolor", watercolor); }
        void OnValidate() => Shader.SetGlobalFloat("_Watercolor", watercolor);

        void Start()
        {
            Apply();
            UpdateLight();
        }

        void Update()
        {
            UpdateLight();
            if (Menus.Open || Hold) return;
            elapsed += Time.deltaTime;
            if (elapsed < periodSeconds) return;
            Advance();   // shortcut: fim da noite so vira o dia (sem levar a Izzy pra casa); voltar ao fail-soft do GDD §10.2 quando decidir
        }

        public void Advance()
        {
            elapsed = 0f;
            if (Current == Period.Noite) { Current = Period.Manha; Day++; }
            else Current++;
            Apply();
        }

        public void Write(SaveData d) { d.day = Day; d.period = Current; d.progress = Progress; }
        public void Read(SaveData d) { Day = d.day; Current = d.period; elapsed = d.progress * periodSeconds; }

        // Interpola a curva do dia na hora atual; roda todo frame.
        void UpdateLight()
        {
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

            // Quem so existe em certos periodos (gato noturno, dona dormindo).
            foreach (var a in FindObjectsByType<PeriodAvailability>(FindObjectsInactive.Include))
                a.Refresh(Current);

            PeriodChanged?.Invoke(Current);
            Debug.Log($"[GameTime] Dia {Day} - {Current}");
        }

        static readonly int SkyHorizonId = Shader.PropertyToID("_SkyHorizon"), SkyTopId = Shader.PropertyToID("_SkyTop"),
                            SkySunDirId = Shader.PropertyToID("_SkySunDir"), SkySunColorId = Shader.PropertyToID("_SkySunColor");

        static readonly System.Collections.Generic.Dictionary<string, Color> hexCache = new();
        static Color Hex(string h)   // convertida uma vez por cor (era 8 conversoes por quadro)
        {
            if (!hexCache.TryGetValue(h, out var c)) hexCache[h] = c = ColorUtility.TryParseHtmlString(h, out var p) ? p : Color.magenta;
            return c;
        }

        public static string Name(Period p) => p == Period.Manha ? "Manhã" : p == Period.Tarde ? "Tarde" : "Noite";

        // Relogio do HUD (GDD §15.3): sol/por do sol/lua, dia, periodo e o que resta dele.
        VisualElement clockIcon, barFill, bar;
        Label dayLabel, periodLabel;

        static readonly string[] Week = { "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado", "Domingo" };
        /// <summary>Dia 1 do jogo e' uma segunda-feira.</summary>
        public static string WeekDay(int day) => Week[(day - 1) % 7];

        void BuildClock()
        {
            var card = Ui.El("card clock");
            Ui.Corner("hud-tl").Insert(0, card);
            clockIcon = Ui.Icon("light_mode", "", card);
            var col = Ui.El("grow", card);
            var row = Ui.El("row", col);
            dayLabel = Ui.Text("", "title", row);
            periodLabel = Ui.Text("", "subtitle sp", row);
            bar = Ui.Bar("", col, out barFill);
        }

        string shownIcon; int shownDay = -1;
        void LateUpdate()
        {
            if (clockIcon == null) { BuildClock(); shownIcon = null; }
            float t = DayTime;
            string icon = t < 1.6f ? "light_mode" : t < 2.1f ? "wb_twilight" : "dark_mode";
            if (icon != shownIcon || Day != shownDay)   // so mexe no relogio quando muda (sem texto novo por quadro)
            {
                shownIcon = icon; shownDay = Day;
                Ui.SetIcon(clockIcon, icon);
                clockIcon.EnableInClassList("icon--honey", icon == "light_mode");
                clockIcon.EnableInClassList("icon--terracotta", icon == "wb_twilight");
                clockIcon.EnableInClassList("icon--lilac", icon == "dark_mode");
                dayLabel.text = WeekDay(Day);   // o periodo ja aparece no simbolo
                periodLabel.text = $"dia {Day}";
            }
            
            Ui.Fill(barFill, 1f - Progress);
            // Fim do periodo: barra fica terracota e pulsa (GDD §15.3).
            bool ending = Progress > 0.85f;
            bar.EnableInClassList("bar--terracotta", ending);
            Ui.Show(bar, !Prefs.Now.calmClock);
            barFill.style.opacity = ending && !Prefs.Now.reduceMotion ? 0.6f + 0.4f * Mathf.Sin(Time.time * 8f) : 1f;
            // A noite os paineis pegam a luz quente das janelas (classe .night no guia).
            Ui.Root.EnableInClassList("night", LightsOn);
        }
    }
}
