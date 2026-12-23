using UnityEngine;

namespace Whiskers
{
    // Peso da Izzy: pe que encostou fica pregado no mundo ate a passada levantar ele. Parando ou virando, o pe que ficou
    // longe da pose da um passinho em vez de escorregar. Freada dobra o joelho; na virada os ombros vao antes do quadril.
    // shortcut: o chao e o da raiz (rua plana, degrau baixo); se entrar ladeira, medir o chao embaixo de cada pe.
    [DefaultExecutionOrder(480)]   // depois do Animator, antes da saia (500) e das maos (600)
    public class IzzyBody : MonoBehaviour
    {
        sealed class Foot
        {
            public Transform up, knee, ankle, toe;
            public Vector3 at; public float yaw;        // onde a ponta esta pregada
            public bool planted;
            public Vector3 from; public float fromYaw, step = 1f;   // soltando: 0 = ainda no lugar velho, 1 = na pose
            public Vector3 side, pose; public float clear;    // ponta na animacao no quadro passado; folga do pe que passa rente ao chao
        }

        const float StepTime = 0.15f, MaxDrift = 0.09f, MaxTwist = 28f, MaxPivot = 40f, ElbowBack = 0.09f;

        Animator anim; Izzy izzy; Transform hips, spine, chest, neck;
        readonly Foot[] feet = { new Foot(), new Foot() };
        readonly Transform[] arm = new Transform[2], elbow = new Transform[2];
        Carrier box;
        float toeRest, dip, twist;
        Vector3 before, root;

        void Start()
        {
            anim = GetComponent<Animator>(); izzy = GetComponentInParent<Izzy>();
            hips = anim.GetBoneTransform(HumanBodyBones.Hips); spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            chest = anim.GetBoneTransform(HumanBodyBones.Chest); neck = anim.GetBoneTransform(HumanBodyBones.Neck);
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i];
                f.up = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg + i); f.knee = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg + i);
                f.ankle = anim.GetBoneTransform(HumanBodyBones.LeftFoot + i); f.toe = anim.GetBoneTransform(HumanBodyBones.LeftToes + i);
                if (f.toe == null) { enabled = false; return; }
            }
            toeRest = 0.013f * anim.humanScale / 0.62f;   // altura do osso da ponta com o pe no chao
            root = izzy.transform.position;
            for (int i = 0; i < 2; i++) { arm[i] = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm + i); elbow[i] = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm + i); }
            var bag = izzy.GetComponent<Inventory>();
            if (bag != null && bag.carrierModel != null) box = bag.carrierModel.GetComponent<Carrier>();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var acc = (izzy.Velocity - before) / dt; before = izzy.Velocity;
            bool jumped = (izzy.transform.position - root).sqrMagnitude > 0.25f; root = izzy.transform.position;   // teleporte: nada pregado

            float brake = Mathf.Clamp01(-Vector3.Dot(acc, izzy.Velocity.normalized) / izzy.decel);
            dip = Mathf.Lerp(dip, brake * 0.045f, 1f - Mathf.Exp(-(brake > 0f ? 14f : 6f) * dt));

            // ombros na frente: quanto falta virar
            float turn = izzy.Heading is { } h ? Vector3.SignedAngle(izzy.transform.forward, h, Vector3.up) : 0f;
            twist = Mathf.Lerp(twist, Mathf.Clamp(turn * 0.45f, -MaxTwist, MaxTwist), 1f - Mathf.Exp(-14f * dt));

            var pose = new (Vector3 toe, Vector3 heel, Quaternion rot)[2];
            for (int i = 0; i < 2; i++) pose[i] = (feet[i].toe.position, feet[i].ankle.position - feet[i].toe.position, feet[i].ankle.rotation);
            if (dip > 0.0005f) hips.position += Vector3.down * dip;
            // a cabeca vai na frente, depois os ombros, depois a cintura; o quadril vem com a raiz
            if (Mathf.Abs(twist) > 0.2f)
                foreach (var (b, k) in new[] { (spine, 0.4f), (chest, 0.35f), (neck, 0.5f) })
                    if (b != null) b.rotation = Quaternion.AngleAxis(twist * k, Vector3.up) * b.rotation;

            // com a caixa nas costas o cotovelo nao vai tao pra tras: bateria nela
            if (box != null && box.isActiveAndEnabled && box.OnBack)
                for (int i = 0; i < 2; i++)
                {
                    float past = -ElbowBack - Vector3.Dot(elbow[i].position - izzy.transform.position, izzy.transform.forward);
                    if (past > 0f) arm[i].rotation = Quaternion.AngleAxis(-past / Vector3.Distance(arm[i].position, elbow[i].position) * Mathf.Rad2Deg, izzy.transform.right) * arm[i].rotation;
                }

            float ground = izzy.transform.position.y + toeRest;
            for (int i = 0; i < 2; i++) Step(feet[i], feet[1 - i], pose[i].toe, pose[i].heel, pose[i].rot, ground, dt, jumped);
        }

        void Step(Foot f, Foot other, Vector3 toe, Vector3 heel, Quaternion rot, float ground, float dt, bool jumped)
        {
            // direcao pelo eixo lateral do pe: continua certa com o calcanhar levantado
            if (f.side == default) f.side = Quaternion.Inverse(rot) * Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(-heel, Vector3.up)).normalized;
            float yaw = Vector3.SignedAngle(Vector3.right, Vector3.ProjectOnPlane(rot * f.side, Vector3.up), Vector3.up);
            var slide = (toe - f.pose) / dt; slide.y = 0f; f.pose = toe;
            bool low = toe.y < ground + 0.022f;
            bool rests = low && slide.magnitude < Mathf.Max(0.5f, izzy.Velocity.magnitude * 0.5f);   // rente ao chao mas indo pra frente e passada, nao apoio
            if (jumped) { f.planted = false; f.step = 1f; }
            if (f.planted)
            {
                var off = toe - f.at; off.y = 0f;
                float twisted = Mathf.DeltaAngle(yaw, f.yaw), drift = off.magnitude / MaxDrift + Mathf.Max(0f, Mathf.Abs(twisted) - MaxPivot * 0.5f) / MaxPivot;
                if (Mathf.Abs(twisted) > MaxPivot) f.yaw = yaw + Mathf.Clamp(twisted, -MaxPivot, MaxPivot);   // gira na ponta do pe em vez de torcer o tornozelo
                if (!low || drift > 1f && (other.step >= 1f || drift > 3f)) { f.planted = false; f.from = f.at; f.fromYaw = f.yaw; f.step = 0f; }   // um pe de cada vez
            }
            float turned = 0f;
            var want = toe;
            if (f.planted) { want = new Vector3(f.at.x, toe.y, f.at.z); turned = Mathf.DeltaAngle(yaw, f.yaw); }
            else if (f.step < 1f)
            {
                f.step = Mathf.Min(1f, f.step + dt / StepTime);
                float s = f.step * f.step * (3f - 2f * f.step);
                var way = toe - f.from; way.y = 0f;
                want = Vector3.Lerp(new Vector3(f.from.x, toe.y, f.from.z), toe, s);
                want.y = Mathf.Max(want.y, ground + Mathf.Clamp(0.015f + way.magnitude * 0.3f, 0f, 0.07f) * Mathf.Sin(f.step * Mathf.PI));   // sai do chao pra trocar de lugar
                turned = Mathf.DeltaAngle(yaw, f.fromYaw) * (1f - s);
            }
            if (!f.planted && f.step >= 1f && rests) { f.planted = true; f.at = toe; f.yaw = yaw; }
            f.clear = Mathf.MoveTowards(f.clear, !f.planted && f.step >= 1f && low ? 0.016f : 0f, dt * 0.8f);
            if (want.y < ground + f.clear) want.y = ground + f.clear;   // o clipe da biblioteca as vezes afunda a ponta
            var spin = Quaternion.AngleAxis(turned, Vector3.up);
            Leg(f, want + spin * heel, spin * rot);
        }

        static void Leg(Foot f, Vector3 ankle, Quaternion rot)
        {
            Vector3 a = f.up.position, k = f.knee.position, e = f.ankle.position;
            if ((e - ankle).sqrMagnitude > 1e-7f)
            {
                float l1 = Vector3.Distance(a, k), l2 = Vector3.Distance(k, e), d = Mathf.Min(Vector3.Distance(a, ankle), (l1 + l2) * 0.995f);
                var dir = (ankle - a).normalized;
                var pole = Vector3.ProjectOnPlane(k - (a + e) / 2f, dir).normalized;
                float along = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
                var bend = a + dir * along + pole * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
                f.up.rotation = Quaternion.FromToRotation(k - a, bend - a) * f.up.rotation;
                f.knee.rotation = Quaternion.FromToRotation(f.ankle.position - f.knee.position, a + dir * d - f.knee.position) * f.knee.rotation;
            }
            f.ankle.rotation = rot;
        }
    }
}
