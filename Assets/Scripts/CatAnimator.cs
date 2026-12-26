using UnityEngine;

namespace Whiskers
{
    // Liga o comportamento do StreetCat as animacoes do gato cozy: velocidade real do movimento
    // e uma pose quando parado (sentar, depois deitar; alerta agachado com pouca confianca).
    public class CatAnimator : MonoBehaviour
    {
        public float sitAfter = 3f;
        public float lieAfter = 14f;
        [Tooltip("Abaixo desta Confianca, com a Izzy perto, o gato fica agachado em alerta.")]
        public float alertBelowTrust = 30f;
        [Tooltip("Pose pedida por quem controla o gato (HouseCat): -1 = automatico. 0 em pe, 1 sentado, 2 deitado, 3 agachado (espreita se andar), 4 espreguicando, 5 encolhido pro pulo; com a Izzy: 6 carinho, 7 cheirando, 8 comendo, 9 patadas no brinquedo, 10 na caixa.")]
        public int poseOverride = -1;

        /// <summary>Ocupado com a Izzy: nao inventa banho nem miado no meio.</summary>
        [System.NonSerialized] public bool quiet;
        /// <summary>Eventos dos clipes (CatSetup.Events): cheirou, mordida, patadaE, patadaD.</summary>
        public event System.Action<string> Event;

        /// <summary>Pose que o Animator esta recebendo agora.</summary>
        public int Pose { get; private set; }

        StreetCat cat;
        CatVoice voice;
        Animator anim;
        Vector3 lastPos;
        float lastYaw;
        float speed, stillFor;
        float nextActionAt, actionResetAt;

        void Start()
        {
            cat = GetComponent<StreetCat>();
            anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.gameObject.AddComponent<AnimRelay>().Fired += e => Event?.Invoke(e);
            voice = gameObject.AddComponent<CatVoice>();
            lastPos = transform.position;
            lastYaw = transform.eulerAngles.y;
            nextActionAt = Time.time + Random.Range(6f, 12f);
        }

        void Update()
        {
            if (anim == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            // virar no lugar tambem mexe as patas (raio do corpo ~0,2 m)
            float yaw = transform.eulerAngles.y, turn = Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) * Mathf.Deg2Rad * 0.2f;
            lastYaw = yaw;
            speed = Mathf.Lerp(speed, Mathf.Max(d.magnitude, turn) / dt, 1f - Mathf.Exp(-10f * dt));
            if (poseOverride == 10) speed = 0f;   // na caixa quem anda e a Izzy
            bool moving = speed > 0.08f;
            stillFor = moving ? 0f : stillFor + dt;

            int pose = 0;
            if (!moving)
            {
                if (cat != null && cat.CurrentState == StreetCat.State.Alert && cat.Trust < alertBelowTrust) pose = 3;
                else if (stillFor > lieAfter && Alone) pose = 2;
                else if (stillFor > sitAfter) pose = 1;
            }
            if (poseOverride >= 0) pose = poseOverride;
            if (Time.time >= actionResetAt && actionResetAt > 0f)
            {
                anim.SetInteger("Action", 0);
                actionResetAt = 0f;
            }
            if (!quiet && !moving && stillFor > 3.5f && Time.time >= nextActionAt && Pose == 1 &&
                Alone)
            {
                PlayAction(Random.Range(1, 4)); // higiene, brincadeira de pata ou miado: os tres clipes sao sentados
                nextActionAt = Time.time + Random.Range(9f, 17f);
            }
            anim.SetFloat("Speed", speed, 0.1f, dt);
            anim.SetInteger("Pose", Pose = pose);
        }

        bool Alone => cat == null || cat.CurrentState is StreetCat.State.Idle or StreetCat.State.Sheltered;

        /// <summary>Ritmo dos clipes (1 = normal): o pulo alto dura mais que o bote.</summary>
        public float Pace { set { if (anim != null) anim.speed = value; } }

        // ---- marco da confianca: pisca devagar e o rabo sobe
        const float BlinkAt = 0.3f, BlinkFor = 0.5f, TailAt = 1f, TailFor = 1.3f, TailLift = 38f;
        float trusting = -99f;
        Transform[] lids; Transform tail;
        public void Trusting()
        {
            trusting = Time.time;
            if (lids != null || anim == null) return;
            var bones = anim.GetComponentsInChildren<Transform>();
            lids = System.Array.FindAll(bones, t => t.name is "eye.L" or "eye.R");
            tail = System.Array.Find(bones, t => t.name == "Tail_1");
        }

        void LateUpdate()
        {
            float t = Time.time - trusting;
            if (t > TailAt + TailFor || lids == null) return;
            float shut = Mathf.Sin(Mathf.Clamp01((t - BlinkAt) / BlinkFor) * Mathf.PI);
            foreach (var l in lids) { var s = l.localScale; s.y *= 1f - 0.88f * shut; l.localScale = s; }   // o clipe reescreve a escala a cada quadro
            float up = Mathf.Sin(Mathf.Clamp01((t - TailAt) / TailFor) * Mathf.PI);
            if (tail != null && up > 0f) tail.RotateAround(tail.position, transform.right, TailLift * up);
        }

        public const string ActionTag = "Acao";

        /// <summary>No meio do banho, da brincadeira ou do miado.</summary>
        public bool Busy => anim != null && (actionResetAt > 0f || anim.GetCurrentAnimatorStateInfo(0).IsTag(ActionTag) || anim.GetNextAnimatorStateInfo(0).IsTag(ActionTag));

        public void PlayAction(int action)
        {
            if (anim == null || action < 1 || action > 5) return;
            anim.SetInteger("Action", action);
            if (action == 3) voice.Idle(); else if (action == 1) Sound.Play("lambe", 0.2f, this, gap: 3f);
            actionResetAt = Time.time + 0.25f;   // so dispara: o clipe toca ate o fim e nao repete
        }
    }
}
