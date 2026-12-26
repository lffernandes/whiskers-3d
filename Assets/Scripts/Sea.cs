using UnityEngine;

namespace Whiskers
{
    // O mar em volta da ilha: relogio das ondas e a altura da agua em qualquer ponto. Mesma conta do Shaders/Mar.hlsl.
    [DefaultExecutionOrder(-100)]
    public class Sea : MonoBehaviour
    {
        public const float Level = -0.2f;
        static readonly (Vector2 dir, float freq, float speed, float height, float phase)[] Waves =
        {
            (new(0.92f, 0.39f), 0.21f, 0.90f, 0.24f, 0f), (new(-0.34f, 0.94f), 0.33f, 1.15f, 0.15f, 1.3f), (new(0.71f, -0.70f), 0.62f, 1.70f, 0.08f, 4.1f), (new(0.42f, 0.91f), 0.95f, 2.20f, 0.04f, 2.6f),
        };
        const float Crest = 0.22f;   // crista fina, vale largo
        static readonly int TimeId = Shader.PropertyToID("_MarTempo"), IslandId = Shader.PropertyToID("_MarIlha");
        public static Vector3 Center;
        public static Vector2 Radius = Vector2.one;
        public Vector3 center;
        public ParticleSystem ring;   // anel que abre na agua
        static Sea now;
        public Vector2 radius = new(28f, 46f);

        void Awake() { now = this; Center = center; Radius = radius; Shader.SetGlobalVector(IslandId, new Vector4(center.x, center.z, radius.x, radius.y)); Update(); }
        void Update() => Shader.SetGlobalFloat(TimeId, Time.time);

        /// <summary>Metros ate a praia (ilha arredondada; a ondulacao da beira nao muda nada aqui).</summary>
        public static float Shore(Vector3 p)
        {
            var d = new Vector2(p.x - Center.x, p.z - Center.z);
            float r = d.magnitude;
            return r < 0.01f ? 0f : r - r / new Vector2(d.x / Radius.x, d.y / Radius.y).magnitude;
        }

        /// <summary>Altura da agua (y do mundo) neste ponto, agora.</summary>
        public static float Height(Vector3 p) => Level + Swell(p, Shore(p), Time.time) + Ripple(p, Shore(p), Time.timeSinceLevelLoad);

        // marola curta (MarMarola): 3 cm, chega ate perto da praia. O relogio dela e o _Time do shader.
        static float Ripple(Vector3 p, float shore, float t) => Mathf.Sin(p.x * 0.4f + t) * Mathf.Cos(p.z * 0.35f + t * 0.8f) * 0.03f * Mathf.Clamp01(shore / 15.3f * 4f);

        public static float Swell(Vector3 p, float shore, float time)
        {
            float h = 0f;
            foreach (var w in Waves) { float a = (p.x * w.dir.x + p.z * w.dir.y) * w.freq + time * w.speed + w.phase; h += w.height * (Mathf.Sin(a) - Crest * Mathf.Cos(2f * a)); }
            float series = 0.78f + 0.22f * Mathf.Sin(p.x * 0.021f + p.z * 0.034f - time * 0.19f);
            return h * series * Step(4f, 34f, shore) * (1f - Step(110f, 190f, shore));
        }
        /// <summary>Anel que abre na agua: focinho, bico, casco que encosta.</summary>
        public static void Ring(Vector3 p, float size)
        {
            if (now == null || now.ring == null) return;
            p.y = Height(p) + 0.03f; float day = GameTime.Daylight;
            now.ring.Emit(new ParticleSystem.EmitParams { position = p, startSize = size, rotation = Random.Range(0f, 360f), startColor = new Color(day, day, day, 0.75f) }, 1);
        }

        /// <summary>Gotas que saltam da agua (respingo), na claridade do periodo.</summary>
        public static void Drops(ParticleSystem p, Vector3 at, int n, float size)
        {
            float day = GameTime.Daylight; at.y = Height(at);
            if (p != null && n > 0) p.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true, startSize = size, startColor = new Color(0.95f * day, 0.98f * day, 0.97f * day, 1f) }, n);
        }

        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return Ease.InOut(x); }
    }
}
