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
            public Vector3 from; public float fromYaw, step = 1f, lift;   // soltando: 0 = ainda no lugar velho, 1 = na pose
        }

        const float StepTime = 0.15f, MaxDrift = 0.09f, MaxTwist = 28f;

        Animator anim; Izzy izzy; Transform hips, spine;
        readonly Foot[] feet = { new Foot(), new Foot() };
        float toeRest, dip, twist;
        Vector3 before, root;

        void Start()
        {
            anim = GetComponent<Animator>(); izzy = GetComponentInParent<Izzy>();
            hips = anim.GetBoneTransform(HumanBodyBones.Hips); spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i];
                f.up = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg + i); f.knee = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg + i);
                f.ankle = anim.GetBoneTransform(HumanBodyBones.LeftFoot + i); f.toe = anim.GetBoneTransform(HumanBodyBones.LeftToes + i);
                if (f.toe == null) { enabled = false; return; }
            }
            toeRest = 0.013f * anim.humanScale / 0.62f;   // altura do osso da ponta com o pe no chao
            root = izzy.transform.position;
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
            if (Mathf.Abs(twist) > 0.2f) spine.rotation = Quaternion.AngleAxis(twist, Vector3.up) * spine.rotation;

            float ground = izzy.transform.position.y + toeRest;
            for (int i = 0; i < 2; i++) Step(feet[i], feet[1 - i], pose[i].toe, pose[i].heel, pose[i].rot, ground, dt, jumped);
        }

        void Step(Foot f, Foot other, Vector3 toe, Vector3 heel, Quaternion rot, float ground, float dt, bool jumped)
        {
            float yaw = Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(-heel, Vector3.up), Vector3.up);
            bool low = toe.y < ground + 0.022f;
            if (jumped) { f.planted = false; f.step = 1f; }
            if (f.planted)
            {
                var off = toe - f.at; off.y = 0f;
                float drift = off.magnitude + Mathf.Abs(Mathf.DeltaAngle(f.yaw, yaw)) * 0.0025f;
                bool far = drift > MaxDrift && (other.step >= 1f || drift > MaxDrift * 3f);   // um pe de cada vez
                if (!low || far) { f.planted = false; f.from = f.at; f.fromYaw = f.yaw; f.step = 0f; f.lift = low ? Mathf.Min(0.05f, drift * 0.35f) : 0f; }
            }
            float turned = 0f;
            var want = toe;
            if (f.planted) { want = new Vector3(f.at.x, toe.y, f.at.z); turned = Mathf.DeltaAngle(yaw, f.yaw); }
            else if (f.step < 1f)
            {
                f.step = Mathf.Min(1f, f.step + dt / StepTime);
                float s = f.step * f.step * (3f - 2f * f.step);
                want = Vector3.Lerp(new Vector3(f.from.x, toe.y, f.from.z), toe, s) + Vector3.up * (f.lift * Mathf.Sin(f.step * Mathf.PI));
                turned = Mathf.DeltaAngle(yaw, f.fromYaw) * (1f - s);
            }
            if (!f.planted && f.step >= 1f && low) { f.planted = true; f.at = toe; f.yaw = yaw; }
            if (want.y < ground) want.y = ground;   // o clipe da biblioteca as vezes afunda a ponta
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
