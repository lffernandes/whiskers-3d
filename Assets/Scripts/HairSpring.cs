using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Cabelo com balanco (docs/cabelo-izzy-estrutura-movimento.md): atrasa, segue, assenta; nunca gelatina.
    // Molas verlet nos ossos Hair_* (e Tail_* dos gatos). Passo fixo de 60 Hz: mesmo balanco a 30, 60 ou 144 fps
    // (auditoria item 2). Raiz mais rigida que a ponta, mecha perto do rosto mais rigida que a de tras, limite de
    // angulo por osso, colisao com cabeca/ombros/costas/mochila e vento na mesma onda das arvores (WhiskersToon _Wind).
    [DefaultExecutionOrder(1000)]
    public class HairSpring : MonoBehaviour
    {
        [Tooltip("Prefixo dos ossos de cabelo (cada cadeia: Hair_X_1 -> Hair_X_2 ...).")]
        public string bonePrefix = "Hair";
        [Tooltip("Rigidez por passo de 60 Hz na raiz da cadeia; a ponta fica com tipStiffness desse valor.")]
        [Range(0f, 1f)] public float stiffness = 0.16f;
        [Range(0f, 1f)] public float tipStiffness = 0.55f;
        [Range(0f, 1f)] public float damping = 0.2f;
        public float gravity = 2.5f;
        [Tooltip("Quanto a mecha pode sair da pose (graus) na raiz e na ponta: impede dobra quebrada em virada brusca.")]
        public float maxAngleRoot = 35f, maxAngleTip = 60f;
        [Tooltip("Velocidade maxima da ponta (m/s): virada brusca nao vira chicote.")]
        public float maxSpeed = 4f;
        [Tooltip("Raio da cabeca pra mecha nao atravessar o rosto (0 = sem colisao de corpo).")]
        public float headRadius = 0.2f;
        public Transform head;
        [Tooltip("Ossos tambem animados pelo Animator (rabo do gato): a pose animada vira o repouso a cada frame.")]
        public bool followAnimation;
        [Tooltip("Brisa na mesma onda das arvores; so as pontas sentem (0 = sem vento).")]
        public float wind = 1.2f;

        [Tooltip("Raio da mecha contra o chao: o rabo deita nele em vez de entrar (0 = sem chao).")]
        public float floorRadius;

        const float Step = 1f / 60f;

        class Node
        {
            public Transform bone;
            public Quaternion restLocal;
            public Vector3 localTipRest;
            public float length, stiff, maxAngle, windK;
            public Vector3 tip, prevTip;
            public float[] minDist;   // distancia de repouso a cada colisor: colisor nunca empurra a pose de repouso
        }

        struct Collider { public Transform bone; public float radius; }

        readonly List<Node> nodes = new();
        readonly List<Collider> colliders = new();
        float acc;
        Vector3 lastRoot;
        CatBody body;

        void Start()
        {
            var anim = GetComponent<Animator>();
            body = GetComponentInParent<CatBody>();
            if (headRadius > 0f && anim != null && anim.isHuman)
            {
                if (head == null) head = anim.GetBoneTransform(HumanBodyBones.Head);
                void Add(HumanBodyBones b, float r) { var t = anim.GetBoneTransform(b); if (t != null) colliders.Add(new Collider { bone = t, radius = r }); }
                Add(HumanBodyBones.Head, headRadius);
                Add(HumanBodyBones.UpperChest, 0.17f);
                Add(HumanBodyBones.Chest, 0.17f);
                Add(HumanBodyBones.Spine, 0.16f);
                Add(HumanBodyBones.LeftUpperArm, 0.07f);
                Add(HumanBodyBones.RightUpperArm, 0.07f);
            }
            else if (head != null && headRadius > 0f) colliders.Add(new Collider { bone = head, radius = headRadius });

            var fwd = (transform.parent != null ? transform.parent : transform).forward;   // arte pode estar girada 180 (AttachAnimator)
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (!t.name.StartsWith(bonePrefix)) continue;
                // ponta da cadeia nao tem osso filho no FBX: a ponta segue a direcao do osso de cima (senao metade da mecha ficava dura)
                Vector3 tipLocal;
                if (t.childCount > 0) tipLocal = t.GetChild(0).localPosition;
                else if (t.parent != null && t.parent.name.StartsWith(bonePrefix)) tipLocal = t.InverseTransformPoint(t.position + (t.position - t.parent.position) * 0.8f);
                else continue;
                int depth = int.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1), out var d) ? d - 1 : 0;
                float k = Mathf.Clamp01(depth / 1.5f);   // 0 raiz, ~1 ponta (cabelo: 2 ossos, rabo: 4)
                float front = head != null ? Mathf.Clamp01(Vector3.Dot(t.position - head.position, fwd) / 0.15f) : 0f;   // mecha do rosto
                var n = new Node
                {
                    bone = t, restLocal = t.localRotation, localTipRest = tipLocal, length = tipLocal.magnitude,
                    stiff = Mathf.Lerp(stiffness, stiffness * tipStiffness, k) * (1f + front),
                    maxAngle = Mathf.Lerp(maxAngleRoot, maxAngleTip, k) * (1f - 0.4f * front),
                    windK = 0.3f + 0.7f * k,
                };
                var tipWorld = t.TransformPoint(tipLocal);
                n.tip = n.prevTip = tipWorld;
                n.minDist = new float[colliders.Count];
                for (int c = 0; c < colliders.Count; c++)
                    n.minDist[c] = Mathf.Min(colliders[c].radius, Vector3.Distance(tipWorld, colliders[c].bone.position) * 0.97f);
                nodes.Add(n);
            }
            lastRoot = transform.position;
        }

        // Teleporte, troca de cena, dormir: volta pra pose sem chicote no primeiro frame.
        public void ResetPose()
        {
            foreach (var n in nodes)
            {
                if (!followAnimation) n.bone.localRotation = n.restLocal;
                n.tip = n.prevTip = n.bone.TransformPoint(n.localTipRest);
            }
            acc = 0f;
        }

        void OnEnable() { if (nodes.Count > 0) ResetPose(); }

        void LateUpdate()
        {
            if ((transform.position - lastRoot).sqrMagnitude > 1f) ResetPose();   // andou 1 m num frame = teleporte
            lastRoot = transform.position;

            acc = Mathf.Min(acc + Time.deltaTime, Step * 4);   // frame lento: no maximo 4 passos, sem explosao
            int steps = 0;
            while (acc >= Step) { acc -= Step; steps++; }

            float t = Time.timeSinceLevelLoad;   // mesmo relogio do _Time.y do shader das arvores
            foreach (var n in nodes)
            {
                if (n.length < 1e-4f) continue;
                if (!followAnimation) n.bone.localRotation = n.restLocal;
                var root = n.bone.position;
                var restTip = n.bone.TransformPoint(n.localTipRest);
                var restDir = (restTip - root) / n.length;

                for (int s = 0; s < steps; s++)
                {
                    var vel = Vector3.ClampMagnitude((n.tip - n.prevTip) * (1f - damping), maxSpeed * Step);
                    n.prevTip = n.tip;
                    // onda das arvores (WhiskersToon.shader, _Wind) com fase pela posicao no mundo
                    float ts = t - (steps - 1 - s) * Step;
                    float ph = root.x * 0.13f + root.z * 0.19f;
                    var w = new Vector3(Mathf.Sin(ts * 0.9f + ph) + 0.4f * Mathf.Sin(ts * 2.1f + ph * 1.7f), 0f, 0.6f * Mathf.Cos(ts * 0.7f + ph * 1.3f));
                    n.tip += vel + (Vector3.down * gravity + w * (wind * n.windK)) * (Step * Step);
                    n.tip = Vector3.Lerp(n.tip, restTip, Mathf.Clamp01(n.stiff));
                }

                for (int c = 0; c < colliders.Count; c++)
                {
                    var cp = colliders[c].bone.position;
                    var away = n.tip - cp;
                    if (away.magnitude < n.minDist[c]) n.tip = cp + away.normalized * n.minDist[c];
                }
                var dir = (n.tip - root).normalized;
                float ang = Vector3.Angle(restDir, dir);
                if (ang > n.maxAngle) dir = Vector3.Slerp(restDir, dir, n.maxAngle / ang);
                n.tip = root + dir * n.length;   // mecha nao estica
                float floor = body != null && floorRadius > 0f ? body.transform.position.y + floorRadius : float.MinValue;
                if (n.tip.y < floor)
                {
                    // encosta no chao e estica o resto na horizontal
                    float dy = Mathf.Clamp((floor - root.y) / n.length, -1f, 1f);
                    var flat = new Vector3(dir.x, 0f, dir.z);
                    if (flat.sqrMagnitude < 1e-6f) flat = -body.transform.forward;
                    dir = flat.normalized * Mathf.Sqrt(1f - dy * dy) + Vector3.up * dy;
                    n.tip = root + dir * n.length;
                }

                n.bone.rotation = Quaternion.FromToRotation(restDir, dir) * n.bone.rotation;
            }
        }
    }
}
