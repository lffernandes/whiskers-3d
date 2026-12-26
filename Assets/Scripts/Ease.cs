using UnityEngine;

namespace Whiskers
{
    // As curvas da direcao num lugar so (docs/direcao). t vai de 0 a 1.
    public static class Ease
    {
        /// <summary>Lento nas duas pontas.</summary>
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>Sai rapido e chega macio.</summary>
        public static float Out(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        /// <summary>Passa um pouco do ponto e assenta. over: quanto passa (0,03 = 3%). Com animacoes reduzidas, so chega.</summary>
        public static float Settle(float t, float over = 0.03f)
        {
            t = Mathf.Clamp01(t);
            return Out(t) + (Prefs.Now.reduceMotion ? 0f : over * Mathf.Sin(t * Mathf.PI) * t * 2f);
        }
    }
}
