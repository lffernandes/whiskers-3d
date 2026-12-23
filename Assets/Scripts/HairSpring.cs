using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Cabelo com balanco (docs/cabelo-izzy-estrutura-movimento.md): atrasa, segue, assenta; nunca gelatina.
    // Molas verlet nos ossos Hair_* (e Tail_* dos gatos). Passo fixo de 60 Hz: mesmo balanco a 30, 60 ou 144 fps
    // (auditoria item 2). Raiz mais rigida que a ponta, mecha perto do rosto mais rigida que a de tras, limite de
    // angulo por osso, colisao com cabeca/ombros/costas/mochila/caixa e vento na mesma onda das arvores (WhiskersToon _Wind).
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

        [Tooltip("Quanto o ar segura a mecha com ela andando em velocidade constante: 1 = solta no mundo, 0 = so arranque, freada e giro mexem.")]
        [Range(0f, 1f)] public float air = 1f;
        [Tooltip("Mecha mais curta que isso (m) sente menos o tranco: franja nao vira chicote (0 = todas iguais).")]
        public float fullLength;
        [Tooltip("Meia espessura da mecha contra a caixa de transporte.")]
        public float thickness = 0.055f;

        const float Step = 1f / 60f;

        class Node
        {
            public Transform bone;
            public Quaternion restLocal;
            public Vector3 localTipRest;
            public float length, stiff, maxAngle, windK;
            public Vector3 rel, relPrev;                       // ponta em relacao a raiz da mecha (eixos do mundo), nos dois ultimos passos
            public Vector3 root, rest, tickRoot, tickMove;     // raiz e repouso no quadro passado; raiz e deslocamento no ultimo passo
            public float inertia;
            public float[] minDist;   // distancia de repouso a cada colisor: colisor nunca empurra a pose de repouso
        }

        struct Collider { public Transform bone; public float radius; }

        readonly List<Node> nodes = new();
        readonly List<Collider> colliders = new();
        float acc;
        Vector3 lastRoot;
        CatBody body;
        Carrier box;

        void Start()
        {
            var anim = GetComponent<Animator>();
            body = GetComponentInParent<CatBody>();
            var bag = GetComponentInParent<Inventory>();
            if (bag != null && bag.carrierModel != null) box = bag.carrierModel.GetComponent<Carrier>();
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
                    windK = 0.3f + 0.7f * k, inertia = fullLength > 0f ? Mathf.Clamp01(tipLocal.magnitude / fullLength) : 1f,
                };
                var tipWorld = t.TransformPoint(tipLocal);
                Settle(n);
                n.minDist = new float[colliders.Count];
                for (int c = 0; c < colliders.Count; c++)
                    n.minDist[c] = Mathf.Min(colliders[c].radius, Vector3.Distance(tipWorld, colliders[c].bone.position) * 0.97f);
                nodes.Add(n);
            }
            lastRoot = transform.position;
        }

        // Mecha parada na pose, sem velocidade.
        static void Settle(Node n)
        {
            n.root = n.tickRoot = n.bone.position;
            n.rest = n.rel = n.relPrev = n.bone.TransformPoint(n.localTipRest) - n.root;
            n.tickMove = Vector3.zero;
        }

        // Teleporte, troca de cena, dormir: volta pra pose sem chicote no primeiro frame.
        public void ResetPose()
        {
            foreach (var n in nodes)
            {
                if (!followAnimation) n.bone.localRotation = n.restLocal;
                Settle(n);
            }
            acc = 0f;
        }

        void OnEnable() { if (nodes.Count > 0) ResetPose(); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if ((transform.position - lastRoot).sqrMagnitude > 1f || dt > 0.25f) ResetPose();   // andou 1 m num frame = teleporte; travada longa: recomeca da pose
            lastRoot = transform.position;

            float before = acc;
            acc = Mathf.Min(acc + dt, Step * 4.999f);   // frame lento: no maximo 4 passos, sem explosao
            int steps = 0;
            while (acc >= Step) { acc -= Step; steps++; }

            float t = Time.timeSinceLevelLoad;   // mesmo relogio do _Time.y do shader das arvores
            bool boxed = box != null && box.isActiveAndEnabled && box.OnBack;
            foreach (var n in nodes)
            {
                if (n.length < 1e-4f) continue;
                if (!followAnimation) n.bone.localRotation = n.restLocal;
                var root = n.bone.position;
                var rest = n.bone.TransformPoint(n.localTipRest) - root;
                var restDir = rest / n.length;

                for (int s = 0; s < steps; s++)
                {
                    // onde a raiz e o repouso estavam na hora deste passo: sem isso a ponta treme fora de 60 fps
                    float u = dt > 0f ? Mathf.Clamp01(((s + 1) * Step - before) / dt) : 1f;
                    var at = Vector3.Lerp(n.root, root, u);
                    var move = at - n.tickRoot;
                    n.tickRoot = at;
                    // a mecha viaja com a cabeca; o que sobra e o tranco (mudanca de velocidade) e o ar
                    var push = (n.tickMove * (1f - damping * air) - move) * n.inertia;
                    n.tickMove = move;
                    var vel = Vector3.ClampMagnitude((n.rel - n.relPrev) * (1f - damping) + push, maxSpeed * Step);
                    // onda das arvores (WhiskersToon.shader, _Wind) com fase pela posicao no mundo
                    float ts = t - (steps - 1 - s) * Step;
                    float ph = root.x * 0.13f + root.z * 0.19f;
                    var w = new Vector3(Mathf.Sin(ts * 0.9f + ph) + 0.4f * Mathf.Sin(ts * 2.1f + ph * 1.7f), 0f, 0.6f * Mathf.Cos(ts * 0.7f + ph * 1.3f));
                    n.relPrev = n.rel;
                    n.rel += vel + (Vector3.down * gravity + w * (wind * n.windK)) * (Step * Step);
                    n.rel = Vector3.Lerp(n.rel, Vector3.Slerp(n.rest, rest, u), Mathf.Clamp01(n.stiff));
                }
                n.root = root; n.rest = rest;

                var shown = Vector3.LerpUnclamped(n.relPrev, n.rel, acc / Step);   // entre os dois ultimos passos
                var dir = shown.normalized;
                float ang = Vector3.Angle(restDir, dir);
                if (ang > n.maxAngle) dir = Vector3.Slerp(restDir, dir, n.maxAngle / ang);
                var tip = root + dir * n.length;   // mecha nao estica
                var wall = Vector3.zero;           // pra onde os corpos empurraram
                for (int pass = 0; pass < 2; pass++)
                {
                    var from = tip;
                    for (int c = 0; c < colliders.Count; c++)
                    {
                        var cp = colliders[c].bone.position;
                        var away = tip - cp;
                        if (away.magnitude < n.minDist[c]) tip = cp + away.normalized * n.minDist[c];
                    }
                    if (boxed) tip = AroundBox(tip);
                    if (tip == from) break;
                    wall += tip - from;
                    dir = (tip - root).normalized;
                    tip = root + dir * n.length;
                }
                float floor = body != null && floorRadius > 0f ? body.transform.position.y + floorRadius : float.MinValue;
                if (tip.y < floor)
                {
                    // encosta no chao e estica o resto na horizontal
                    float dy = Mathf.Clamp((floor - root.y) / n.length, -1f, 1f);
                    var flat = new Vector3(dir.x, 0f, dir.z);
                    if (flat.sqrMagnitude < 1e-6f) flat = -body.transform.forward;
                    dir = flat.normalized * Mathf.Sqrt(1f - dy * dy) + Vector3.up * dy;
                    tip = root + dir * n.length;
                }

                // o que os limites corrigiram volta pra simulacao sem virar impulso; contra um corpo, a mecha escorrega em vez de quicar
                var fix = tip - root - shown;
                n.rel += fix; n.relPrev += fix;
                if (wall.sqrMagnitude > 1e-10f)
                {
                    wall.Normalize();
                    float into = Vector3.Dot(n.rel - n.relPrev, wall);
                    if (into < 0f) n.relPrev += wall * into;
                }

                n.bone.rotation = Quaternion.FromToRotation(restDir, dir) * n.bone.rotation;
            }
        }

        // Caixa nas costas: a parede da frente, que recua suave nas laterais. Uma saida so (pro lado da Izzy) e sem quina:
        // com quina a mecha fica pulando de uma face pra outra.
        Vector3 AroundBox(Vector3 world)
        {
            var p = box.transform.InverseTransformPoint(world);
            var v = Carrier.Volume;
            if (p.y < v.min.y - 0.3f || p.y > v.max.y + 0.2f) return world;
            float side = Mathf.InverseLerp(v.extents.x - 0.08f, v.extents.x + 0.2f, Mathf.Abs(p.x));
            float limit = v.min.z - thickness + side * side * (3f - 2f * side) * 0.3f;
            if (p.z <= limit || p.z > v.max.z) return world;
            p.z = limit;
            return box.transform.TransformPoint(p);
        }
    }
}
