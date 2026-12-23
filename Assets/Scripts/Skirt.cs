using UnityEngine;

namespace Whiskers
{
    // Saia do casaco: gomos Skirt_N (Art/izzy_v3_build.py) presos no quadril. A cada quadro cada gomo abre so o
    // bastante pra perna caber dentro (coxa, joelho, canela) e pra barra nao entrar no chao; depois cai de volta.
    [DefaultExecutionOrder(500)]   // depois do Animator
    public class Skirt : MonoBehaviour
    {
        [Tooltip("Folga entre perna e tecido, em fracao do comprimento da saia.")]
        public float margin = 0.09f;
        [Tooltip("Velocidade com que o tecido cai de volta (1/s).")]
        public float fall = 9f;
        [Tooltip("Quanto um gomo aberto puxa os vizinhos.")]
        [Range(0f, 1f)] public float pull = 0.6f;

        // Raios e forma em fracao do comprimento da saia (0,30 m no Blender).
        const float Thigh = 0.24f, Knee = 0.27f, Boot = 0.27f, WaistRatio = 0.6f, MaxAngle = 110f, MaxHang = 55f;

        struct Panel { public Transform bone; public Quaternion rest; public Vector3 outward, side; public float reach, length; }

        Panel[] panels;
        float[] angle, need;
        Transform hips;
        Transform[,] legs;
        Vector3 pivot, down;
        Quaternion hang = Quaternion.identity;   // quadril inclinado: o tecido continua caindo na vertical
        float size;

        void Start() => Setup();

        void Setup()
        {
            var anim = GetComponent<Animator>();
            hips = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
            int count = 0;
            if (hips != null) while (hips.Find($"Skirt_{count}") != null) count++;
            if (count == 0) { enabled = false; return; }   // modelo sem saia
            legs = new[,]
            {
                { anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), anim.GetBoneTransform(HumanBodyBones.LeftFoot) },
                { anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), anim.GetBoneTransform(HumanBodyBones.RightLowerLeg), anim.GetBoneTransform(HumanBodyBones.RightFoot) },
            };
            panels = new Panel[count];
            angle = new float[count];
            need = new float[count];
            var tips = new Vector3[count];
            var center = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var b = hips.Find($"Skirt_{i}");
                pivot = b.localPosition;
                tips[i] = b.localRotation * Vector3.Scale(b.localScale, b.GetChild(0).localPosition);   // ponta em repouso, no espaco do quadril
                center += tips[i] / count;
                panels[i] = new Panel { bone = b, rest = b.localRotation };
            }
            down = center.normalized;
            size = center.magnitude;
            for (int i = 0; i < count; i++)
            {
                var o = Vector3.ProjectOnPlane(tips[i], down);
                panels[i].reach = o.magnitude;
                panels[i].length = Vector3.Dot(tips[i], down);
                panels[i].outward = o.normalized;
                panels[i].side = Vector3.Cross(down, o).normalized;
            }
        }

        [Tooltip("Balanco do tecido: graus por m/s de arranque ou freada, graus por grau/s de giro, teto e quanto demora pra assentar (1/s).")]
        public float sway = 5f, flare = 0.02f, maxSway = 14f, calm = 7f;
        Vector3 lastPos, carried;   // velocidade que o tecido ja alcancou
        float lastYaw, spin;
        Vector3 drag;               // pra onde a barra fica pra tras (mundo, graus)

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var body = transform.parent != null ? transform.parent : transform;
            var v = (body.position - lastPos) / dt; v.y = 0f; lastPos = body.position;
            float yaw = body.eulerAngles.y, turn = Mathf.DeltaAngle(lastYaw, yaw) / dt; lastYaw = yaw;
            if (v.magnitude > 15f) { carried = v = Vector3.zero; turn = 0f; }   // teleporte
            float k = 1f - Mathf.Exp(-calm * dt);
            carried = Vector3.Lerp(carried, v, k);
            spin = Mathf.Lerp(spin, Mathf.Abs(turn), 1f - Mathf.Exp(-12f * dt));
            drag = (carried - v) * sway;
            Solve(dt);
        }

        public void Solve(float dt)
        {
            if (panels == null) Setup();
            if (panels == null) return;
            System.Array.Clear(need, 0, need.Length);
            hang = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(down, hips.InverseTransformDirection(Vector3.down)), MaxHang);
            for (int l = 0; l < 2; l++)
            {
                Vector3 a = Local(legs[l, 0]), b = Local(legs[l, 1]), c = Local(legs[l, 2]);
                for (int k = 2; k <= 6; k++) Push(Vector3.Lerp(a, b, k / 6f), Mathf.Lerp(Thigh, Knee, k / 6f) * size);
                for (int k = 1; k <= 5; k++) Push(Vector3.Lerp(b, c, k / 5f), (k < 2 ? Knee : Boot) * size);
            }
            float floor = transform.position.y + 0.02f;
            for (int i = 0; i < panels.Length; i++)
                while (need[i] < MaxAngle && hips.TransformPoint(pivot + hang * Tip(i, need[i])).y < floor) need[i] += 4f;
            // arranque, freada e giro: a barra atrasa pro lado contrario e abre um pouco; nunca fecha contra a perna
            for (int i = 0; i < panels.Length; i++)
                need[i] += Mathf.Min(maxSway, Mathf.Max(0f, Vector3.Dot(drag, hips.TransformDirection(panels[i].outward))) + spin * flare);
            // tecido: gomo aberto leva os vizinhos junto (duas voltas alcancam a metade da frente)
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < need.Length; i++)
                {
                    int n = (i + 1) % need.Length;
                    need[n] = Mathf.Max(need[n], need[i] * pull);
                    int j = need.Length - 1 - i, p = (j + need.Length - 1) % need.Length;
                    need[p] = Mathf.Max(need[p], need[j] * pull);
                }
            float k2 = 1f - Mathf.Exp(-fall * dt);
            for (int i = 0; i < panels.Length; i++)
            {
                angle[i] = Mathf.Max(need[i], Mathf.Lerp(angle[i], need[i], k2));   // abre na hora, fecha macio
                panels[i].bone.localRotation = hang * Quaternion.AngleAxis(angle[i], panels[i].side) * panels[i].rest;
            }
        }

        Vector3 Local(Transform t) => Quaternion.Inverse(hang) * (hips.InverseTransformPoint(t.position) - pivot);
        Vector3 Tip(int i, float degrees) => Quaternion.AngleAxis(degrees, panels[i].side) * (down * panels[i].length + panels[i].outward * panels[i].reach);

        // Bola da perna em q: cada gomo que passa por ela gira ate a bola ficar do lado de dentro.
        void Push(Vector3 q, float radius)
        {
            for (int i = 0; i < panels.Length; i++)
            {
                ref var p = ref panels[i];
                float wide = radius + size * 0.18f;                         // meia largura do gomo
                float w = Vector3.Dot(q, p.side) / wide;
                if (Mathf.Abs(w) >= 1f) continue;
                float u = Vector3.Dot(q, p.outward), v = Vector3.Dot(q, down), r = Mathf.Sqrt(u * u + v * v);
                float ball = radius * Mathf.Sqrt(1f - w * w) + margin * size;
                float hem = Mathf.Sqrt(p.reach * p.reach + p.length * p.length);
                if (u + ball <= 0f || r - ball > hem) continue;   // do outro lado, ou abaixo da barra
                // Tecido = reta da cintura ate a barra, a 'near' do quadril. Girar em volta do quadril so muda o angulo
                // dela: acha o giro em que a distancia da bola ate a reta fica igual ao raio.
                float taper = Mathf.Atan2(p.reach * (1f - WaistRatio), p.length);
                float near = p.reach * WaistRatio * Mathf.Cos(taper) - ball;
                if (near >= r) continue;   // cabe sem mexer
                float open = Mathf.Atan2(u, v) + Mathf.Acos(Mathf.Max(-1f, near / r)) - Mathf.PI / 2f - taper;
                need[i] = Mathf.Max(need[i], Mathf.Min(MaxAngle, open * Mathf.Rad2Deg));
            }
        }
    }
}
