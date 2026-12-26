using UnityEngine;

namespace Whiskers
{
    // Ar vivo (fumaca de chamine, polen, bruma): a mesma particula muda de forca com o periodo e escurece com a noite.
    [RequireComponent(typeof(ParticleSystem))]
    public class Air : MonoBehaviour
    {
        public Color color = Color.white;
        [Tooltip("Opacidade em cada periodo; 0 = nao aparece.")]
        [Range(0f, 1f)] public float morning = 0.3f, afternoon = 0.3f, night = 0.3f;

        ParticleSystem ps;
        (GameTime.Period, float) shown = (GameTime.Period.Manha, -1f);

        void Awake() => ps = GetComponent<ParticleSystem>();

        void Update()
        {
            var time = GameTime.Instance;
            if (time == null) return;
            var now = (time.Current, Look.Instance != null ? Look.Instance.air : 1f);
            if (now == shown) return;
            shown = now;
            float a = time.Current switch { GameTime.Period.Manha => morning, GameTime.Period.Tarde => afternoon, _ => night } * now.Item2, day = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(0.3f, 1f, GameTime.Daylight));
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (a <= 0f) return;
            var main = ps.main; main.startColor = new Color(color.r * day, color.g * day, color.b * day, a);
            ps.Play();   // prewarm: ja aparece formado
        }
    }
}
