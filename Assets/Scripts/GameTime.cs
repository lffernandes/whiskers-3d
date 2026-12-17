using System;
using UnityEngine;

namespace Whiskers
{
    // Ciclo manha/tarde/noite (GDD §6.4, §8.2 regra 1, §14.3 paleta, §15.3 HUD).
    // Periodo corre em tempo real; a noite acaba -> Izzy volta pra casa e dorme sozinha (fail-soft §10.2).
    public class GameTime : MonoBehaviour
    {
        public enum Period { Manha, Tarde, Noite }

        public static GameTime Instance { get; private set; }
        public static event Action<Period> PeriodChanged;

        [Tooltip("Segundos reais por periodo (GDD §12 sistema 4, a balancear).")]
        public float periodSeconds = 120f;
        public Light sun;
        public Home home;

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

        float elapsed;

        // Curva do dia (GDD §14.3): o sol anda e a luz muda o tempo todo, nao so na troca de periodo.
        // (hora, cor do sol, intensidade, altura do sol, direcao do sol, forca da sombra, ambiente, fundo)
        // Sombra: forte ao meio-dia, suave de manha/tarde, quase some no crepusculo; a lua faz sombra fraca.
        static readonly (float t, string sun, float intensity, float pitch, float yaw, float shadow, string ambient, string sky)[] Curve =
        {
            (0.00f, "#FFC9A0", 0.60f, 12f, -70f, 0.45f, "#8C7F9A", "#E9C6B8"),  // amanhecer
            (0.40f, "#FFE7B8", 1.20f, 40f, -40f, 0.70f, "#A99FB0", "#CDE8EC"),  // manha dourada
            (1.00f, "#FFEBCB", 1.10f, 65f,   0f, 0.85f, "#A39BAA", "#C4E4EE"),  // meio-dia (sem estourar o chao claro)
            (1.55f, "#FFC27A", 1.05f, 32f,  45f, 0.70f, "#A88E86", "#F2C9A0"),  // tarde ambar
            (1.85f, "#FF9A5C", 0.60f, 12f,  65f, 0.35f, "#7A6276", "#D98C78"),  // por do sol (luzes acendem)
            (2.10f, "#9A8FD0", 0.25f,  6f,  75f, 0.10f, "#3A3852", "#3A3456"),  // crepusculo
            (2.40f, "#7F95D0", 0.12f, 50f, -35f, 0.20f, "#1D2236", "#10131F"),  // noite (lua)
            (3.00f, "#8A9CD4", 0.15f, 40f, -55f, 0.20f, "#252A40", "#1A1E30"),  // madrugada
        };

        void Awake() => Instance = this;

        void Start()
        {
            Apply();
            UpdateLight();
        }

        void Update()
        {
            UpdateLight();
            elapsed += Time.deltaTime;
            if (elapsed < periodSeconds) return;
            if (Current == Period.Noite)
            {
                if (home != null) home.Sleep(true);
                else Advance();
            }
            else Advance();
        }

        public void Advance()
        {
            elapsed = 0f;
            if (Current == Period.Noite) { Current = Period.Manha; Day++; }
            else Current++;
            Apply();
        }

        public void SkipToMorning()
        {
            elapsed = 0f;
            Current = Period.Manha;
            Day++;
            Apply();
        }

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
                sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(a.pitch, a.yaw, 0f), Quaternion.Euler(b.pitch, b.yaw, 0f), k);
                sun.shadowStrength = Mathf.Lerp(a.shadow, b.shadow, k);
            }
            RenderSettings.ambientLight = Color.Lerp(Hex(a.ambient), Hex(b.ambient), k);
            if (Camera.main != null) Camera.main.backgroundColor = Color.Lerp(Hex(a.sky), Hex(b.sky), k);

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

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

        public static string Name(Period p) => p == Period.Manha ? "Manha" : p == Period.Tarde ? "Tarde" : "Noite";

        // HUD do tempo, canto superior esquerdo: icone (sol/lua desenhado), dia, periodo e barra.
        void OnGUI()
        {
            var box = new Rect(16f, 16f, 220f, 48f);
            GUI.color = new Color(0.24f, 0.21f, 0.25f, 0.85f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);

            // Disco vai do amarelo (dia) ao laranja (por do sol) ao branco-azulado (lua).
            GUI.color = DayTime < 1.6f ? new Color(1f, 0.8f, 0.3f) : DayTime < 2.1f ? new Color(1f, 0.55f, 0.3f) : new Color(0.85f, 0.88f, 1f);
            GUI.DrawTexture(new Rect(box.x + 10f, box.y + 10f, 28f, 28f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, 0f, 14f);

            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 48f, box.y + 4f, 160f, 22f), $"<b>Dia {Day}  {Name(Current)}</b>", new GUIStyle(GUI.skin.label) { richText = true });

            // Barra do periodo; pulsa amarelo nos ultimos 15% (GDD §15.3).
            var bar = new Rect(box.x + 48f, box.y + 30f, 160f, 6f);
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            bool ending = Progress > 0.85f;
            float pulse = ending ? 0.6f + 0.4f * Mathf.Sin(Time.time * 8f) : 1f;
            GUI.color = ending ? new Color(1f, 0.85f, 0.2f, pulse) : new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * (1f - Progress), bar.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
