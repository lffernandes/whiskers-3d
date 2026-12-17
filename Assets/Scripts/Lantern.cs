using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Lanterna da Izzy (GDD §9.2 Trilha 2, equipamento inicial): L / direcional pra cima liga e desliga.
    // Bateria 0-100 gasta ligada, pisca abaixo de 20%, apaga em 0 e recarrega ao amanhecer (dormiu).
    public class Lantern : MonoBehaviour
    {
        public Light lightSource;
        [Tooltip("Segundos de uso com a bateria cheia.")]
        public float batterySeconds = 90f;
        public float lowBattery = 20f;

        public float Battery { get; private set; } = 100f;
        public bool On { get; private set; }

        Izzy izzy;
        float baseIntensity;

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            if (lightSource != null) { baseIntensity = lightSource.intensity; lightSource.enabled = false; }
        }

        void OnEnable() => GameTime.PeriodChanged += OnPeriod;
        void OnDisable() => GameTime.PeriodChanged -= OnPeriod;

        // Amanhecer = Izzy dormiu (na porta ou cansada): bateria carregada de novo.
        void OnPeriod(GameTime.Period p)
        {
            if (p == GameTime.Period.Manha && GameTime.Instance != null && GameTime.Instance.Day > 1) Battery = 100f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool toggle = (kb != null && kb.lKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            if (toggle && (izzy == null || !izzy.Frozen)) Set(!On);

            if (On)
            {
                Battery = Mathf.Max(0f, Battery - 100f / batterySeconds * Time.deltaTime);
                if (Battery <= 0f) { Set(false); Say("A bateria da lanterna acabou. Recarrega quando a Izzy dormir."); }
            }

            if (lightSource != null)
            {
                lightSource.enabled = On;
                // Pisca fraco quando a bateria esta no fim (aviso diegetico, sem popup).
                float flicker = On && Battery < lowBattery && Mathf.PerlinNoise(Time.time * 6f, 0f) < 0.35f ? 0.35f : 1f;
                lightSource.intensity = baseIntensity * flicker;
            }
        }

        public void Set(bool on)
        {
            if (on && Battery <= 0f) { Say("Sem bateria."); return; }
            On = on;
        }

        void Say(string text)
        {
            var phone = GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(text);
        }

        // Indicador ao lado do relogio: so aparece a noite, com a lanterna ligada ou bateria incompleta.
        void OnGUI()
        {
            bool night = GameTime.Instance != null && GameTime.Instance.LightsOn;
            if (!night && !On && Battery >= 100f) return;

            var box = new Rect(244f, 16f, 170f, 48f);
            GUI.color = new Color(0.24f, 0.21f, 0.25f, 0.85f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string hint = On ? "ligada" : Battery > 0f ? "[L] ligar" : "sem bateria";
            GUI.Label(new Rect(box.x + 10f, box.y + 4f, 150f, 22f), $"<b>Lanterna</b>  {hint}", new GUIStyle(GUI.skin.label) { richText = true });

            var bar = new Rect(box.x + 10f, box.y + 30f, 150f, 6f);
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Battery < lowBattery ? new Color(0.9f, 0.35f, 0.25f) : new Color(0.95f, 0.82f, 0.45f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Battery / 100f, bar.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
