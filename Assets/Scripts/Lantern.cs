using UnityEngine;
using UnityEngine.UIElements;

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
            if (p == GameTime.Period.Manha && GameTime.Instance != null && GameTime.Instance.Progress == 0f) Battery = 100f;   // progresso > 0: save carregado no meio da manha
        }

        public void Write(SaveData d) => d.battery = Battery;
        public void Read(SaveData d) => Battery = d.battery;

        void Update()
        {
            if (Controls.Lantern.WasPressedThisFrame() && (izzy == null || !izzy.Frozen)) Set(!On);

            if (On)
            {
                Battery = Mathf.Max(0f, Battery - 100f / batterySeconds * Time.deltaTime);
                if (Battery <= 0f) { Set(false); Say("A bateria da lanterna acabou. Recarrega quando a Izzy dormir."); }
            }

            if (lightSource != null)
            {
                lightSource.enabled = On;
                // Pisca fraco quando a bateria esta no fim (aviso diegetico, sem popup).
                float flicker = On && Battery < lowBattery && !Prefs.Now.reduceMotion && Mathf.PerlinNoise(Time.time * 6f, 0f) < 0.35f ? 0.35f : 1f;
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
            if (phone != null) phone.Notify(text, "flashlight_off");
        }

        // Indicador abaixo do dinheiro: so aparece a noite, com a lanterna ligada ou bateria incompleta.
        VisualElement chip, icon, fill, bar;

        void LateUpdate()
        {
            if (chip == null)
            {
                chip = Ui.El("chip lamp", Ui.Corner("hud-tr"));
                icon = Ui.Icon("flashlight", "", chip);
                bar = Ui.Bar("", chip, out fill);
            }
            bool night = GameTime.Instance != null && GameTime.Instance.LightsOn;
            Ui.Show(chip, On || night && Battery < 100f);
            Ui.SetIcon(icon, Battery > 0f ? "flashlight" : "flashlight_off");
            chip.EnableInClassList("chip--honey", On);
            bar.EnableInClassList("bar--terracotta", Battery < lowBattery);
            Ui.Fill(fill, Battery / 100f);
        }
    }
}
