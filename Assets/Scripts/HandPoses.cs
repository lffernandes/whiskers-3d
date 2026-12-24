using UnityEngine;

namespace Whiskers
{
    public enum Grip { Relaxada, Aberta, Apontar, Agarrar, Pinca, Brinquedo, Lancar, Acenar, Tocar, Digitar, Mouse }

    // Dedos da Izzy: poses reutilizaveis por cima de qualquer animacao. Cada dedo dobra no proprio osso, a partir da
    // pose de descanso do esqueleto, entao a mao fecha igual em qualquer postura do braco.
    public sealed class HandPoses
    {
        // dobra (graus) da 1a junta e das outras duas, por dedo: indicador, medio, anelar, minimo; depois polegar: opor, dobrar; abertura entre os dedos
        static float[] Table(Grip g) => g switch
        {
            Grip.Aberta => new[] { 2f, 4f, 0f, 3f, 2f, 4f, 5f, 6f, 8f, 4f, 6f },
            Grip.Apontar => new[] { 0f, 3f, 72f, 82f, 76f, 84f, 78f, 84f, 46f, 38f, 0f },
            Grip.Agarrar => new[] { 58f, 62f, 62f, 64f, 64f, 64f, 66f, 62f, 58f, 30f, 0f },     // alca, cabo da varinha
            Grip.Pinca => new[] { 50f, 42f, 46f, 44f, 34f, 34f, 26f, 30f, 62f, 24f, 1f },         // curativo, petisco
            Grip.Brinquedo => new[] { 34f, 38f, 36f, 40f, 38f, 40f, 42f, 40f, 60f, 16f, 4f },     // bolinha na palma
            Grip.Lancar => new[] { 6f, 10f, 4f, 8f, 6f, 10f, 10f, 12f, 14f, 6f, 5f },
            Grip.Acenar => new[] { 0f, 2f, -2f, 2f, 0f, 3f, 3f, 5f, 4f, 0f, 9f },
            Grip.Tocar => new[] { 1f, 12f, -2f, 11f, -2f, 10f, 0f, 8f, -12f, 0f, 3f },        // mao em concha rasa no pelo, polegar solto do lado
            Grip.Digitar => new[] { 26f, 34f, 24f, 36f, 26f, 35f, 32f, 32f, 14f, 10f, 5f },       // dedos em arco sobre as teclas
            Grip.Mouse => new[] { 12f, 22f, 12f, 24f, 24f, 34f, 30f, 38f, 10f, 14f, 3f },         // palma pousada, indicador e medio nos botoes
            _ => new[] { 16f, 20f, 20f, 24f, 24f, 27f, 28f, 30f, 24f, 14f, 1f },
        };

        static readonly HumanBodyBones[] Left = {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal };

        readonly Transform[] bones = new Transform[15];
        readonly Quaternion[] rest = new Quaternion[15];
        readonly Vector3[] curl = new Vector3[15], fan = new Vector3[15], roll = new Vector3[15];
        readonly float[] now = Table(Grip.Relaxada);
        float[] goal = Table(Grip.Relaxada);

        public Transform Hand { get; }
        /// <summary>Centro da pega (osso Encaixe_Mao) e a direcao pra fora da palma.</summary>
        public Vector3 Socket => socket.position;
        public Vector3 PalmOut => Hand.TransformDirection(outward);
        public Vector3 Fingers => Hand.TransformDirection(along);
        public bool Ready { get; }
        readonly Transform socket;
        readonly Vector3 outward, along;

        public HandPoses(Animator anim, bool left)
        {
            Hand = anim.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (Hand == null) return;
            socket = Hand.Find(left ? "Encaixe_Mao.L" : "Encaixe_Mao.R");
            var skeleton = anim.avatar.humanDescription.skeleton;
            for (int i = 0; i < 15; i++)
            {
                var b = bones[i] = anim.GetBoneTransform(left ? Left[i] : Left[i] + (HumanBodyBones.RightThumbProximal - HumanBodyBones.LeftThumbProximal));
                if (b == null || socket == null) return;   // modelo antigo, sem dedos: fica como a animacao mandar
                rest[i] = System.Array.Find(skeleton, s => s.name == b.name).rotation;
            }
            Vector3 index = bones[0].localPosition, pinky = bones[9].localPosition, middle = bones[3].localPosition;
            var across = (index - pinky).normalized;                          // do minimo pro indicador
            along = Vector3.ProjectOnPlane(middle, across).normalized;        // pra ponta dos dedos
            outward = Vector3.Cross(across, along).normalized;
            if (Vector3.Dot(socket.localPosition - middle * (Vector3.Dot(socket.localPosition, middle) / middle.sqrMagnitude), outward) < 0f) outward = -outward;
            var bend = Vector3.Cross(along, outward);                         // girar em volta daqui leva a ponta pra palma
            for (int i = 0; i < 15; i++)
            {
                var chain = Quaternion.identity;                              // da mao ate este osso, em descanso
                for (int k = i - i % 3; k <= i; k++) chain *= rest[k];
                var back = Quaternion.Inverse(chain);
                curl[i] = back * bend; fan[i] = back * outward; roll[i] = back * along;
                if (i < 12) continue;
                // polegar: primeiro gira por baixo da palma (opor), depois dobra na direcao dos outros dedos
                var dir = chain * (i < 14 ? bones[i + 1].localPosition.normalized : bones[14].localPosition.normalized);
                roll[i] = back * Vector3.Cross(dir, outward).normalized;
                curl[i] = back * Vector3.Cross(dir, along - outward * 0.2f - across * 0.9f).normalized;
            }
            Ready = true;
        }

        /// <summary>Quanto cada dedo aperta alem da pose (graus): indicador, medio, anelar, minimo.</summary>
        public readonly float[] press = new float[4];
        /// <summary>Ponta do dedo (0 indicador .. 3 minimo).</summary>
        public Vector3 Tip(int finger) => bones[finger * 3 + 2].position + (bones[finger * 3 + 2].position - bones[finger * 3 + 1].position) * 0.9f;
        public void Pose(Grip g) => goal = Table(g);

        public void Apply(float dt)
        {
            if (!Ready) return;
            float k = 1f - Mathf.Exp(-13f * dt);
            for (int i = 0; i < now.Length; i++) now[i] = Mathf.Lerp(now[i], goal[i], k);
            for (int i = 0; i < 12; i++)
            {
                int f = i / 3;
                var q = Quaternion.AngleAxis(now[f * 2 + (i % 3 == 0 ? 0 : 1)] * (i % 3 == 2 ? 0.75f : 1f) + (i % 3 == 0 ? press[f] : press[f] * 0.35f), curl[i]);
                if (i % 3 == 0) q = Quaternion.AngleAxis(now[10] * (1.2f - f) * Side, fan[i]) * q;
                bones[i].localRotation = rest[i] * q;
            }
            bones[12].localRotation = rest[12] * Quaternion.AngleAxis(now[8], roll[12]) * Quaternion.AngleAxis(now[9] * 0.5f, curl[12]);
            bones[13].localRotation = rest[13] * Quaternion.AngleAxis(now[9], curl[13]);
            bones[14].localRotation = rest[14] * Quaternion.AngleAxis(now[9] * 0.8f, curl[14]);
        }

        // indicador e minimo abrem pra lados opostos; o sinal vem de qual lado da mao esta o indicador
        float Side => Vector3.Dot(Vector3.Cross(outward, along), bones[0].localPosition - bones[9].localPosition) > 0f ? 1f : -1f;
    }
}
