using UnityEngine;

namespace Whiskers
{
    // Coisa do horizonte que mexe sozinha: barco que balanca e anda em volta, boia, feixe do farol girando.
    public class Drift : MonoBehaviour
    {
        public float bob = 0f, bobSpeed = 0.8f, roll = 0f;   // sobe/desce (m) e balanco (graus)
        public float circle = 0f, circleSpeed = 0.01f;       // raio (m) e voltas por segundo de um passeio lento
        public float spin = 0f;                               // graus por segundo em torno do y local (feixe do farol)
        public bool afloat;                                  // sobe e desce com a onda do mar embaixo dele
        static readonly int FarolId = Shader.PropertyToID("_Farol"), FarolGiroId = Shader.PropertyToID("_FarolGiro");
        Vector3 home; Quaternion rot; float phase;

        void Start() { home = transform.position; rot = transform.rotation; phase = home.x * 0.37f + home.z * 0.11f; }

        void Update()
        {
            float t = Time.time + phase;
            var p = home + Vector3.up * Mathf.Sin(t * bobSpeed) * bob;
            if (afloat) p.y += Sea.Height(home) - Sea.Level;
            var r = rot;
            if (circle > 0f)
            {
                float a = t * circleSpeed * Mathf.PI * 2f;
                p += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * circle;
                r = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * rot;   // proa acompanha a curva
            }
            if (roll > 0f) r *= Quaternion.Euler(Mathf.Sin(t * bobSpeed * 0.7f) * roll * 0.5f, 0f, Mathf.Sin(t * bobSpeed) * roll);
            if (spin != 0f)
            {
                r = rot * Quaternion.Euler(0f, Time.time * spin, 0f);
                var dir = r * Vector3.forward;   // o mar pinta a faixa do feixe e o reflexo da lanterna
                Shader.SetGlobalVector(FarolId, p);
                Shader.SetGlobalVector(FarolGiroId, new Vector4(dir.x, dir.z, 0f, GameTime.Instance != null && GameTime.Instance.LightsOn ? 1f : 0f));
            }
            transform.SetPositionAndRotation(p, r);
        }
    }
}
