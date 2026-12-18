using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Cabelo com balanco (pedido do usuario; GDD §14: cabelo vermelho e a identidade da Izzy).
    // Molas verlet nos ossos de cabelo: cada osso aponta pra uma ponta simulada que sofre inercia,
    // gravidade e volta pra pose da animacao (rigidez). Roda depois do Animator (LateUpdate).
    [DefaultExecutionOrder(1000)]
    public class HairSpring : MonoBehaviour
    {
        [Tooltip("Prefixo dos ossos de cabelo (cada cadeia: Hair_X_1 -> Hair_X_2 ...).")]
        public string bonePrefix = "Hair";
        [Range(0f, 1f)] public float stiffness = 0.12f;
        [Range(0f, 1f)] public float damping = 0.18f;
        public float gravity = 2.5f;
        [Tooltip("Raio da cabeca pra mecha nao atravessar o rosto (0 = sem colisao).")]
        public float headRadius = 0.11f;
        public Transform head;
        [Tooltip("Ossos tambem animados pelo Animator (rabo do gato): a pose animada vira o repouso a cada frame.")]
        public bool followAnimation;
        [Tooltip("Brisa: empurrao que oscila devagar com rajadas; cabelo mexe mesmo parada (0 = sem vento).")]
        public float wind = 1.2f;
        public Vector3 windDir = new(1f, 0f, 0.35f);

        class Node
        {
            public Transform bone;
            public Quaternion restLocal;   // pose original (Animator nao anima ossos de cabelo)
            public Vector3 localTipRest;   // ponta (filho) em espaco local do osso, pose de repouso
            public float length;
            public Vector3 tip, prevTip;
            public float phase;
        }

        readonly List<Node> nodes = new();

        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (!t.name.StartsWith(bonePrefix) || t.childCount == 0) continue;
                var child = t.GetChild(0);
                var n = new Node { bone = t, restLocal = t.localRotation, localTipRest = child.localPosition, length = child.localPosition.magnitude };
                n.tip = n.prevTip = child.position;
                n.phase = nodes.Count * 0.9f;   // cada mecha num tempo: nao balancam em bloco
                nodes.Add(n);
            }
            // Pais antes dos filhos (ordem da hierarquia ja garante isso em GetComponentsInChildren).
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            float tm = Time.time;
            float gust = Mathf.PerlinNoise(tm * 0.35f, 0.5f);   // rajada lenta comum a todas
            foreach (var n in nodes)
            {
                if (n.length < 1e-4f) continue;
                if (!followAnimation) n.bone.localRotation = n.restLocal;
                var root = n.bone.position;
                var restTip = n.bone.TransformPoint(n.localTipRest);   // onde a animacao quer a ponta

                var vel = (n.tip - n.prevTip) * (1f - damping);
                n.prevTip = n.tip;
                float w = wind * (0.4f + gust) * (0.6f + 0.4f * Mathf.Sin(tm * 2.1f + n.phase));
                n.tip += vel + (Vector3.down * gravity + windDir.normalized * w) * dt * dt;
                n.tip = Vector3.Lerp(n.tip, restTip, stiffness);

                if (head != null && headRadius > 0f)
                {
                    var away = n.tip - head.position;
                    if (away.magnitude < headRadius) n.tip = head.position + away.normalized * headRadius;
                }
                n.tip = root + (n.tip - root).normalized * n.length;   // mecha nao estica

                // Gira o osso da direcao de repouso pra direcao simulada.
                var from = restTip - root;
                var to = n.tip - root;
                n.bone.rotation = Quaternion.FromToRotation(from, to) * n.bone.rotation;
            }
        }
    }
}
