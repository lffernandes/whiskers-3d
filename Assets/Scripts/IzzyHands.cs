using System;
using UnityEngine;

namespace Whiskers
{
    // Maos da Izzy nas interacoes: o tronco se inclina e o braco se resolve ate o alvo que se mexe (cabeca do gato, pote,
    // alca), por cima da animacao; e segura o objeto certo. O olhar usa o IK do Animator.
    [DefaultExecutionOrder(600)]   // depois do Animator e da saia
    public class IzzyHands : MonoBehaviour
    {
        sealed class Side
        {
            public Transform hand, elbow, shoulder;
            public HandPoses fingers;
            public Func<Vector3> target;
            public Vector3 at;
            public float weight, sign;
            public Vector3? palm;           // palma virada pra ca nos gestos (mundo)
            public Func<(Vector3 at, Vector3 normal)> skin; // superficie que a palma toca: o punho dobra pra ela deitar em cima
            public Vector3 normal;
            public Func<Vector3> rod;       // cabo na mao: pra onde a ponta do polegar olha; o punho acompanha
        }

        Animator anim;
        Transform body;   // raiz da Izzy: o modelo dentro dela e importado de costas
        Transform spine, head;
        Side right, left;
        Vector3 gaze;
        Func<Vector3> look;
        IzzyFace face;
        float lookWeight, lean, heldRadius;

        public GameObject Held { get; private set; }
        /// <summary>Pra onde o objeto comprido (varinha) aponta; null = em pe.</summary>
        public Func<Vector3> pointAt;
        /// <summary>Pra onde ela esta mandada olhar (null = solto).</summary>
        public Vector3? Gaze => look != null ? gaze : null;
        /// <summary>Centro da palma direita.</summary>
        public Vector3 Palm => PalmOf(right);
        /// <summary>Onde fica o centro do objeto seguro.</summary>
        public Vector3 GripPoint => right.fingers.Ready ? right.fingers.Socket + right.fingers.PalmOut * (heldRadius - 0.022f) : Palm;
        public float Reach { get; private set; }

        const float PalmLength = 0.075f;   // do punho ao meio da palma
        static Vector3 PalmOf(Side s) => s.hand.position + (s.fingers.Ready ? s.fingers.Fingers : (s.hand.position - s.elbow.position).normalized) * PalmLength;

        void Awake()
        {
            anim = GetComponent<Animator>();
            body = GetComponentInParent<Izzy>().transform;
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            right = new Side { sign = 1f, hand = anim.GetBoneTransform(HumanBodyBones.RightHand), elbow = anim.GetBoneTransform(HumanBodyBones.RightLowerArm), shoulder = anim.GetBoneTransform(HumanBodyBones.RightUpperArm), fingers = new HandPoses(anim, false) };
            left = new Side { sign = -1f, hand = anim.GetBoneTransform(HumanBodyBones.LeftHand), elbow = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), shoulder = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), fingers = new HandPoses(anim, true) };
            Reach = Vector3.Distance(right.shoulder.position, right.elbow.position) + Vector3.Distance(right.elbow.position, right.hand.position);
        }

        void Start() => face = GetComponent<IzzyFace>();

        public void ReachFor(Func<Vector3> where) => Aim(right, where);
        /// <summary>Encosta a palma numa superficie (cabeca do gato), sem entrar nela.</summary>
        public void Touch(Func<(Vector3 at, Vector3 normal)> skin) { Aim(right, () => skin().at); right.skin = skin; right.normal = skin().normal; }
        /// <summary>As duas maos (caixa de transporte): uma de cada lado.</summary>
        public void ReachBoth(Func<Vector3> rightHand, Func<Vector3> leftHand) { Aim(right, rightHand); Aim(left, leftHand); }
        static void Aim(Side s, Func<Vector3> where) { s.palm = null; s.rod = null; if (where != null) s.skin = null; if (s.weight < 0.02f && where != null) s.at = PalmOf(s); s.target = where; }
        public void LookAt(Func<Vector3> where) { if (look == null && where != null) gaze = lookWeight > 0.05f ? gaze : where(); look = where; }

        /// <summary>Forma da mao direita (e da esquerda, se pedida).</summary>
        public void Shape(Grip r, Grip? l = null) { right.fingers.Pose(r); if (l is { } g) left.fingers.Pose(g); }

        /// <summary>radius = do centro do objeto ate a palma.</summary>
        public GameObject Hold(GameObject g, Grip grip = Grip.Agarrar, float radius = 0.02f) { DropHeld(); Held = g; heldRadius = radius; Shape(grip); Place(); return g; }
        /// <summary>Entrega o objeto a quem chamou (soltou no chao, arremessou): os dedos abrem.</summary>
        public GameObject Release(Grip after = Grip.Aberta) { var g = Held; Held = null; pointAt = null; Shape(after); return g; }
        void DropHeld() { if (Held != null) Destroy(Held); Held = null; pointAt = null; }

        // ---- lanterna: a mao esquerda leva o cabo enquanto nenhuma acao precisa dela
        /// <summary>Pra onde ela olha com a lanterna; qualquer olhar mandado passa na frente.</summary>
        public Func<Vector3> glance;
        public Vector3 LeftShoulder => left.shoulder.position;
        /// <summary>Leva o cabo ate "at", virado pra "dir". Falso = a mao esta com outra acao.</summary>
        public bool Carry(Func<Vector3> at, Func<Vector3> dir)
        {
            if (left.target != null && left.target != at) return false;
            if (left.target == null) { Aim(left, at); left.fingers.Pose(Grip.Agarrar); }
            left.rod = dir;
            return true;
        }
        public void Uncarry(Func<Vector3> at) { if (left.target == at) { left.target = null; left.fingers.Pose(Grip.Relaxada); } }
        /// <summary>O cabo como a mao esquerda o segura agora: vem dos ossos, entao nunca escorrega.</summary>
        public Pose LeftGrip(float radius) => new(left.fingers.Socket + left.fingers.PalmOut * (radius - 0.022f), Quaternion.LookRotation(Vector3.Cross(left.fingers.Fingers, left.fingers.PalmOut), -left.fingers.Fingers));

        // ---- gestos soltos: nao prendem a Izzy; qualquer acao que use a mao passa na frente
        /// <summary>Acena pra alguem.</summary>
        public void Wave(Transform who, float delay, float seconds) => Gesture(Grip.Acenar, who.position + Vector3.up * 1.2f, delay, seconds,
            () => body.TransformPoint(0.37f + 0.05f * Mathf.Sin(Time.time * 11f), 1.27f, 0.13f), () => body.forward);
        /// <summary>Aponta um lugar do mundo.</summary>
        public void PointAt(Vector3 at, float seconds) => Gesture(Grip.Apontar, at, 0f, seconds,
            () => { var d = at - right.shoulder.position; d.y = Mathf.Clamp(d.y, -0.45f * d.magnitude, 0.3f * d.magnitude); return right.shoulder.position + d.normalized * (Reach + PalmLength) * 0.9f; }, () => -body.right);

        void Gesture(Grip grip, Vector3 watch, float delay, float seconds, Func<Vector3> where, Func<Vector3> palm) { if (gesture != null) StopCoroutine(gesture); gesture = StartCoroutine(Doing(grip, watch, delay, seconds, where, palm)); }
        Coroutine gesture;
        System.Collections.IEnumerator Doing(Grip grip, Vector3 watch, float delay, float seconds, Func<Vector3> where, Func<Vector3> palm)
        {
            Func<Vector3> eyes = () => watch;
            LookAt(eyes);
            yield return new WaitForSeconds(delay);
            if (right.target == null)
            {
                Aim(right, where);
                Shape(grip);
                for (float t = 0f; t < seconds && right.target == where; t += Time.deltaTime) { right.palm = palm(); yield return null; }
                if (right.target == where) { right.target = null; Shape(Grip.Relaxada); }
            }
            if (look == eyes) look = null;
            gesture = null;
        }

        /// <summary>keepGesture: a acao acabou bem e deixou um gesto no ar (apontar a bolinha).</summary>
        public void Clear(bool keepGesture = false)
        {
            if (keepGesture && gesture != null) { left.target = null; DropHeld(); left.fingers.Pose(Grip.Relaxada); return; }
            if (gesture != null) { StopCoroutine(gesture); gesture = null; }
            right.target = left.target = null; look = null; DropHeld(); Shape(Grip.Relaxada, Grip.Relaxada);
        }

        void OnAnimatorIK(int layer)
        {
            // sem alvo mandado, a cabeca acompanha de leve o que chamou a atencao (gato perto)
            var idle = look != null ? null : glance != null ? glance() : face != null ? face.Interest : null;
            float want = look != null ? 1f : idle != null ? 0.55f : 0f;
            lookWeight = Mathf.MoveTowards(lookWeight, want, Time.deltaTime * 2.5f);
            if (look != null || idle != null)
            {
                var to = look != null ? look() : idle.Value;
                gaze = gaze == default ? to : Vector3.Lerp(gaze, to, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
            anim.SetLookAtWeight(lookWeight, 0.12f, 0.55f, 0f, 0.6f);
            if (lookWeight > 0f) anim.SetLookAtPosition(gaze);
        }

        const float MaxLean = 30f;

        void LateUpdate()
        {
            float dt = Time.deltaTime, need = 0f, most = 0f;
            var axis = body.right;
            foreach (var s in new[] { right, left })
            {
                s.weight = Mathf.MoveTowards(s.weight, s.target != null ? 1f : 0f, dt * 2.6f);
                if (s.rod != null) { if (s.target != null) s.at = s.target(); }   // anda com ela: suavizar no mundo deixaria a mao pra tras
                else if (s.target != null) s.at = Vector3.Lerp(s.at, s.target(), 1f - Mathf.Exp(-14f * dt));
                if (s.target != null && s.skin != null) s.normal = s.skin().normal;
                if (s.weight <= 0f) { s.skin = null; if (s.target == null) s.rod = null; continue; }
                // braco curto: o tronco se inclina so o que falta; a cabeca desfaz boa parte pra nao virar o rosto pro chao
                var arm = s.shoulder.position - spine.position;
                float n = 0f;
                bool Short(Vector3 from) => s.skin != null ? Vector3.Distance(from, Wrist(s, from, out _)) > Reach * 0.97f : Vector3.Distance(from, s.at) > (Reach + PalmLength) * 0.97f;
                while (n < MaxLean && Short(spine.position + Quaternion.AngleAxis(n, axis) * arm)) n += 2f;
                need = Mathf.Max(need, n);
                most = Mathf.Max(most, Ease.InOut(s.weight));
            }
            if (most > 0f)
            {
                lean = Mathf.Lerp(lean, need, 1f - Mathf.Exp(-8f * dt));
                spine.rotation = Quaternion.AngleAxis(lean * most, axis) * spine.rotation;
                head.rotation = Quaternion.AngleAxis(-lean * most * 0.85f, axis) * head.rotation;
                if (right.weight > 0f) Arm(right, Ease.InOut(right.weight));
                if (left.weight > 0f) Arm(left, Ease.InOut(left.weight));
            }
            else lean = 0f;
            right.fingers.Apply(dt);
            left.fingers.Apply(dt);
            if (Held != null) Place();
        }


        const float PalmDepth = 0.028f;    // do osso ate a pele da palma
        // Onde fica o punho pra palma deitar em s.at, com os dedos seguindo a superficie pra longe do ombro.
        static Vector3 Wrist(Side s, Vector3 shoulder, out Vector3 fingers)
        {
            fingers = (Vector3.ProjectOnPlane(s.at - shoulder, s.normal).normalized - s.normal * 0.3f).normalized;   // punho um pouco erguido: a manga passa por cima da orelha
            return s.at + s.normal * PalmDepth - fingers * PalmLength;
        }

        // Dois ossos (lei dos cossenos), cotovelo pra fora e pra tras. s.at = onde a palma encosta.
        void Arm(Side s, float w)
        {
            var a = s.shoulder.position;
            float up = Vector3.Distance(a, s.elbow.position), fore = Vector3.Distance(s.elbow.position, s.hand.position) + (s.skin != null || s.rod != null ? 0f : PalmLength);
            var flat = Vector3.zero;
            var rod = s.rod != null ? s.rod() : Vector3.zero;
            if (s.rod != null) flat = Vector3.ProjectOnPlane(Vector3.down, rod).normalized;   // cabo atravessado na mao, dedos por baixo
            var to = (s.skin != null ? Wrist(s, a, out flat) : s.at - flat * PalmLength) - a;
            float d = Mathf.Clamp(to.magnitude, 0.05f, (up + fore) * 0.995f);
            to.Normalize();
            var pole = Vector3.ProjectOnPlane(body.right * (0.8f * s.sign) - body.forward * 0.4f - Vector3.up * 0.5f, to).normalized;
            float along = (up * up - fore * fore + d * d) / (2f * d);
            var bend = a + to * along + pole * Mathf.Sqrt(Mathf.Max(0f, up * up - along * along));
            s.shoulder.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(s.elbow.position - a, bend - a), w) * s.shoulder.rotation;
            s.elbow.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(s.hand.position - s.elbow.position, a + to * d - s.elbow.position), w) * s.elbow.rotation;
            if (!s.fingers.Ready) return;
            // punho reto na direcao do antebraco e palma pra baixo (ou pro lado, quando as duas seguram a caixa)
            var fwd = s.skin != null || s.rod != null ? flat : (s.hand.position - s.elbow.position).normalized;
            var palm = s.rod != null ? Vector3.Cross(rod, flat) : s.skin != null ? -s.normal : s.palm ?? (left.rod == null && (left.target != null || left.weight > 0.3f) ? -body.right * s.sign : Vector3.down);
            var align = Quaternion.LookRotation(fwd, Vector3.ProjectOnPlane(palm, fwd)) * Quaternion.Inverse(Quaternion.LookRotation(s.fingers.Fingers, s.fingers.PalmOut));
            s.hand.rotation = Quaternion.Slerp(Quaternion.identity, align, w) * s.hand.rotation;
        }

        void Place()
        {
            var at = GripPoint;
            var rot = pointAt != null ? Quaternion.LookRotation(pointAt() - at) : Quaternion.LookRotation(body.forward);
            Held.transform.SetPositionAndRotation(at, rot);
        }
    }
}
