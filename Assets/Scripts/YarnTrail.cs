using UnityEngine;

namespace Whiskers
{
    // O fio vermelho que marca a casa do tutor: sai do novelo na porta e corre pelo chao ate a rua. Desenrola quando a entrega abre e se recolhe depois.
    // Fica no pe do tutor, com o +z pra rua.
    public class YarnTrail : MonoBehaviour
    {
        public float length = 6.5f, sway = 0.28f, unroll = 1.4f;   // m, m, s
        public Transform ball;
        const int Points = 40;

        LineRenderer line;
        readonly Vector3[] path = new Vector3[Points], shown = new Vector3[Points];
        float k, drawn = -1f;
        Vector3 ballScale; float ballY;
        public bool On { get; set; }

        void Awake()
        {
            ballScale = ball.localScale; ballY = ball.localPosition.y;
            line = new GameObject("Fio").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // fita deitada no chao
            line.alignment = LineAlignment.TransformZ;
            Aim.Style(line, 0.055f, new Color(0.76f, 0.2f, 0.18f));
            line.enabled = false;
        }

        void Start()
        {
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f);
                var p = transform.TransformPoint(Mathf.Sin(u * 9f) * sway * Mathf.Min(1f, u * 4f), 0f, 0.1f + u * length);
                p.y = Interactions.GroundAt(p, transform.position.y) + 0.025f;
                path[i] = p;
            }
        }

        void Update()
        {
            k = Prefs.Now.reduceMotion ? On ? 1f : 0f : Mathf.MoveTowards(k, On ? 1f : 0f, Time.deltaTime / unroll);
            if (k == drawn) return;
            drawn = k;
            float e = Ease.InOut(k) * (Points - 1);
            line.enabled = k > 0f;
            line.positionCount = Points;
            for (int i = 0; i < Points; i++) shown[i] = i <= e ? path[i] : Vector3.Lerp(path[(int)e], path[Mathf.Min((int)e + 1, Points - 1)], e % 1f);
            line.SetPositions(shown);
            ball.gameObject.SetActive(k > 0f);
            float s = Mathf.Min(1f, k * 5f) * Mathf.Lerp(1.15f, 0.9f, k);   // solta fio, emagrece
            ball.localScale = ballScale * s;
            ball.localPosition = new Vector3(ball.localPosition.x, ballY * s, ball.localPosition.z);
            ball.localRotation = Quaternion.Euler(k * 540f, 0f, 0f);
        }
    }
}
