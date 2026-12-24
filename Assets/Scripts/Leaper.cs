using UnityEngine;

namespace Whiskers
{
    // Peixe ou golfinho que salta: fica escondido debaixo d'agua, sobe em arco com o corpo seguindo a curva, bate o rabo
    // e entra de cabeca. Espirra na saida e na entrada (particula do Splash, uma so pra todos).
    public class Leaper : MonoBehaviour
    {
        public Vector3 center; public Vector2 area = new(20f, 12f);   // metade da largura e da profundidade
        public Vector3 across = Vector3.right;                        // pra onde os saltos correm
        public float height = 1.2f, reach = 3f, seconds = 1.1f;
        public Vector2 every = new(6f, 16f);
        public int jumps = 1;                // golfinho: serie de saltos no mesmo rumo
        public float follow;                 // atraso em relacao ao grupo (golfinho 2 vem atras)
        public float size = 1f;              // tamanho do espirro
        public Transform tail, model;
        public ParticleSystem splash;
        float next, t = -1f; int left; Vector3 from, dir; System.Random rnd; bool wet;

        void Start() { rnd = new System.Random((int)(center.x * 13f + center.z * 7f)); next = Time.time + follow + every.x * 0.4f; model.gameObject.SetActive(false); }
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        void Update()
        {
            if (t < 0f)
            {
                if (Time.time < next) return;
                if (left == 0)
                {
                    left = jumps;
                    var side = Vector3.Cross(Vector3.up, across);
                    dir = (Quaternion.Euler(0f, R(-22f, 22f), 0f) * across * (rnd.NextDouble() < 0.5 ? -1f : 1f)).normalized;
                    from = center + across * R(-area.x, area.x) + side * R(-area.y, area.y);
                }
                t = 0f; wet = true;
                model.gameObject.SetActive(true);
            }
            t += Time.deltaTime / seconds;
            float u = Mathf.Clamp01(t), water = Sea.Height(from);
            var at = from + dir * reach * u;
            const float under = 0.22f;   // comeca e termina submerso
            at.y = water + (4f * u * (1f - u) * (1f + under) - under) * height;
            float climb = 4f * (1f - 2f * u) * (1f + under) * height / reach;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(dir.x, climb, dir.z)));
            if (tail != null) tail.localRotation = Quaternion.Euler(Mathf.Sin(t * seconds * 16f) * 22f, 0f, 0f);
            bool under0 = at.y < water;
            if (under0 != wet) { wet = under0; Splash(at, water); }
            if (t < 1f) return;
            t = -1f; left--;
            model.gameObject.SetActive(false);
            from += dir * reach * 1.7f;
            next = Time.time + (left > 0 ? seconds * 0.7f : R(every.x, every.y));
        }

        void Splash(Vector3 at, float water)
        {
            if (splash == null) return;
            at.y = water;
            var e = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            e.startSize = 0.045f * size;
            splash.Emit(e, Mathf.RoundToInt(16 * Mathf.Sqrt(size)));
        }
    }
}
