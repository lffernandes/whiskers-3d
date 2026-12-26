using UnityEngine;

namespace Whiskers
{
    // Fogueira da praia: apagada de dia, pega fogo devagar quando as luzes da rua acendem. Luz, chama, fagulha e estalo saem da mesma forca.
    public class Campfire : MonoBehaviour
    {
        public Renderer flames;
        public Light glow;
        public ParticleSystem sparks;
        [Tooltip("Segundos ate a chama ficar cheia.")] public float catching = 2.5f;

        static readonly int FireId = Shader.PropertyToID("_Fire");
        MaterialPropertyBlock block;
        AudioSource crackle;
        float power, full;
        Vector3 rest;

        void Awake() { block = new MaterialPropertyBlock(); full = glow.intensity; rest = glow.transform.localPosition; Show(); }
        void OnDisable() => Sound.Loop(ref crackle, "amb_fogo", 0f, 0.01f);

        void Update()
        {
            bool lit = GameTime.Instance != null && GameTime.Instance.LightsOn;
            if (!lit && power <= 0f) return;
            power = lit ? Mathf.MoveTowards(power, 1f, Time.deltaTime / catching) : 0f;
            Show();
            Sound.Loop(ref crackle, "amb_fogo", 0.55f * power, 0.8f, this);
        }

        void Show()
        {
            flames.enabled = glow.enabled = power > 0f;
            if (power <= 0f) { sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return; }
            if (!sparks.isPlaying) sparks.Play();
            bool calm = Prefs.Now.reduceMotion;
            float t = Time.time, dance = calm ? 0f : Mathf.PerlinNoise(t * 3.1f, 0.3f) - 0.5f, side = calm ? 0f : Mathf.PerlinNoise(0.7f, t * 2.3f) - 0.5f;
            glow.intensity = full * power * (1f + dance * 0.35f);
            glow.transform.localPosition = rest + new Vector3(side, dance * 0.5f, dance) * 0.12f;
            block.SetVector(FireId, new Vector4(power * (1f + dance * 0.12f), calm ? 0.35f : 1f, 0f, 0f));
            flames.SetPropertyBlock(block);
        }
    }
}
