using UnityEngine;

namespace Whiskers
{
    // Embarcacao navegando numa rota fechada: proa no rumo, sobe e desce na onda de verdade (popa e proa medem a agua),
    // joga de lado e, a vela, aderna e enche o pano. A posicao sai do relogio: nada pra salvar.
    public class Vessel : MonoBehaviour
    {
        public Vector3[] route;          // pontos no mundo, em volta
        public float speed = 1.6f;       // m/s
        public float start;              // onde comeca na rota (0 a 1)
        public float length = 7f, beam = 2f;
        public float heel;               // graus que aderna com o vento (vela)
        public float roll = 2f;
        public Wake wake;
        public float draft;              // quanto o casco afunda (m)
        public Transform sail;           // gira no mastro conforme o vento
        public static readonly Vector3 Wind = new Vector3(0.45f, 0f, 0.9f).normalized;   // pra onde ele sopra

        float[] along;
        float yaw, boom;

        void Start()
        {
            if (wake != null) wake.force = Mathf.Clamp(speed / 2.6f, 0.6f, 1f);
            along = new float[route.Length + 1];
            for (int i = 0; i < route.Length; i++) along[i + 1] = along[i] + Vector3.Distance(route[i], route[(i + 1) % route.Length]);
            var (_, dir) = At(start * along[^1] + Time.time * speed);
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        (Vector3 at, Vector3 dir) At(float s)
        {
            int n = route.Length;
            s = Mathf.Repeat(s, along[^1]);
            int i = 0;
            while (i < n - 1 && s > along[i + 1]) i++;
            float u = Mathf.InverseLerp(along[i], along[i + 1], s);
            Vector3 a = route[(i + n - 1) % n], b = route[i], c = route[(i + 1) % n], d = route[(i + 2) % n];   // Catmull-Rom
            var at = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
            var dir = 0.5f * (c - a + 2f * (2f * a - 5f * b + 4f * c - d) * u + 3f * (3f * b - a - 3f * c + d) * u * u);
            return (at, dir.normalized);
        }

        void Update()
        {
            var (at, dir) = At(start * along[^1] + Time.time * speed);
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = turn * Vector3.forward, r = turn * Vector3.right;
            float bow = Sea.Height(at + f * length * 0.4f), stern = Sea.Height(at - f * length * 0.4f);
            float port = Sea.Height(at - r * beam * 0.5f), star = Sea.Height(at + r * beam * 0.5f);
            at.y = (bow + stern) / 2f - draft;
            float side = Vector3.Dot(r, Wind);   // vento de um lado, casco pende pro outro
            float t = Time.time * 0.8f + start * 20f;
            transform.SetPositionAndRotation(at, turn * Quaternion.Euler(
                Mathf.Atan2(stern - bow, length * 0.8f) * Mathf.Rad2Deg * 1.4f, 0f,
                Mathf.Atan2(star - port, beam) * Mathf.Rad2Deg * 0.6f + Mathf.Sin(t) * roll - side * heel));
            if (sail == null) return;
            // pano sempre do lado de onde o vento sai, mais aberto quando ele vem de tras
            float open = Mathf.Lerp(16f, 68f, Mathf.InverseLerp(-0.6f, 1f, Vector3.Dot(f, Wind))) * (side >= 0f ? -1f : 1f);
            boom = Mathf.Lerp(boom, open, 1f - Mathf.Exp(-0.8f * Time.deltaTime));
            sail.localRotation = Quaternion.Euler(0f, boom + Mathf.Sin(t * 1.7f) * 1.5f, 0f);
            var s = sail.localScale; s.x = Mathf.Abs(s.x) * (boom < 0f ? 1f : -1f); sail.localScale = s;   // a barriga do pano troca de lado
        }
    }
}
