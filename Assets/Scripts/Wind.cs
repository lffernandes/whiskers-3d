using UnityEngine;

namespace Whiskers
{
    // Um vento so: grama, copas, cabelo, bandeiras e o som leem daqui. Brisa constante e, de tempos em tempos, uma rajada.
    // Os shaders recebem _Vento: x relogio do vento, y forca na grama e no cabelo, z forca nas copas (um pouco depois), w ligado.
    [DefaultExecutionOrder(-100)]
    public class Wind : MonoBehaviour
    {
        public const float Rise = 1.2f, Hold = 0.8f, Settle = 2.5f, Lag = 0.3f;   // s
        const float MinGap = 8f, MaxGap = 14f;
        const float Calm = 0.45f;   // com "Reduzir animacoes": so a brisa, mais fraca

        /// <summary>Relogio do vento (s): anda um pouco mais rapido na rajada.</summary>
        public static float Clock { get; private set; }
        /// <summary>Rajada de agora, 0 a 1.</summary>
        public static float Gust { get; private set; }
        /// <summary>Forca na altura da grama e do cabelo (1 = brisa).</summary>
        public static float Low { get; private set; } = 1f;

        static readonly int VentoId = Shader.PropertyToID("_Vento");
        float since = -4f, gap = 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Clock = 0f; Low = 1f; Gust = 0f;
            var go = new GameObject("Vento");
            DontDestroyOnLoad(go);
            go.AddComponent<Wind>();
        }

        /// <summary>Forma da rajada: sobe, segura, assenta. t em segundos desde o comeco dela.</summary>
        public static float Envelope(float t) => t <= 0f ? 0f : t < Rise ? Ease.InOut(t / Rise) : t < Rise + Hold ? 1f : 1f - Ease.InOut((t - Rise - Hold) / Settle);

        void Update()
        {
            since += Time.deltaTime;
            if (since > gap) { since = 0f; gap = Random.Range(MinGap, MaxGap); }
            bool calm = Prefs.Now.reduceMotion;
            Gust = calm ? 0f : Envelope(since);
            float high = calm ? 0f : Envelope(since - Lag);
            Clock += Time.deltaTime * (1f + 0.35f * Gust);
            Low = calm ? Calm : 1f + 0.9f * Gust;
            Shader.SetGlobalVector(VentoId, new Vector4(Clock, Low, calm ? Calm : 1f + 1.1f * high, 1f));
        }
    }
}
