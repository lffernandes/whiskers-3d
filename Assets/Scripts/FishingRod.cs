using UnityEngine;

namespace Whiskers
{
    // Vara esquecida no pier: a boia sobe e desce com a agua e de vez em quando um peixe belisca (toques curtos e um puxao).
    // A ponta da vara cede junto e a linha sai sempre da ponta: frouxa em repouso, esticada no puxao.
    public class FishingRod : MonoBehaviour
    {
        public Transform rod, bob;
        public Vector3 tip;          // ponta, no espaco da vara
        public LineRenderer line;
        public Vector2 every = new(4f, 9f);

        /// <summary>Quanto o peixe puxa agora (m pra baixo).</summary>
        public float Pull => -dip;
        public Vector3 TipNow => rod.TransformPoint(tip);

        Quaternion rest; Vector3 home, axis;
        float dip, speed, target, next, until; int nibbles;

        void Start()
        {
            rest = rod.localRotation; home = bob.position;
            axis = Vector3.Cross(rest * tip, Vector3.down).normalized;   // girar por aqui abaixa a ponta
            next = Time.time + every.x;
        }

        // Fim do quadro: a agua ja andou.
        void LateUpdate()
        {
            float t = Time.time, dt = Mathf.Min(Time.deltaTime, 0.04f);
            if (t > until) target = 0f;
            if (t > next)
            {
                if (nibbles == 0) nibbles = Random.Range(3, 6);
                nibbles--;
                bool tug = nibbles == 0;   // o ultimo toque e o puxao; depois o peixe desiste
                target = tug ? -0.085f : -Random.Range(0.025f, 0.05f);
                until = t + (tug ? 0.55f : 0.12f);
                next = t + (tug ? Random.Range(every.x, every.y) : Random.Range(0.35f, 0.9f));
            }
            // mola amortecida: afunda rapido, volta passando um pouco do ponto e assenta
            speed += ((target - dip) * 160f - speed * 9f) * dt;
            dip += speed * dt;

            var p = home;
            p.x += Mathf.Sin(t * 0.43f) * 0.05f - dip * 0.6f; p.z += Mathf.Sin(t * 0.31f + 1f) * 0.06f;
            p.y = Sea.Height(p) + dip;
            float slope = (Sea.Height(p + Vector3.right * 0.3f) - Sea.Height(p - Vector3.right * 0.3f)) / 0.6f;
            bob.SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(t * 1.1f) * 5f + speed * 14f, 0f, Mathf.Atan(slope) * Mathf.Rad2Deg + Mathf.Sin(t * 0.8f) * 6f));
            rod.localRotation = Quaternion.AngleAxis(Pull * 45f + Mathf.Sin(t * 0.9f) * 0.25f, axis) * rest;

            Vector3 a = TipNow, b = bob.position + bob.up * (0.11f * bob.localScale.y);
            float slack = Mathf.Lerp(0.16f, 0f, Pull / 0.05f);
            int n = line.positionCount;
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); line.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (slack * 4f * u * (1f - u))); }
        }
    }
}
