using UnityEngine;

namespace Whiskers
{
    // Izzy top-down (GDD §4.2.3): WASD/stick, Shift correr, Ctrl agachar (aproximacao silenciosa), E interagir.
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-10)]   // le o E antes de quem consome (UseInteract)
    public class Izzy : MonoBehaviour
    {
        public float walkSpeed = 3f;
        public float runSpeed = 5.5f;
        public float crouchSpeed = 1.4f;
        [Tooltip("Aceleracao e freada (m/s2): arranca e para suave em vez de velocidade fixa na hora.")]
        public float accel = 14f, decel = 18f;
        [Tooltip("Inclinacao do corpo ao arrancar/frear (graus por m/s2), com balanco depois de parar.")]
        public float leanPerAccel = 0.6f;
        [Tooltip("Giro do corpo: tempo de resposta (s) e teto (graus/s). Meia volta leva uns 0,4 s: ela freia, passa o peso e sai pro outro lado.")]
        public float turnTime = 0.08f, turnSpeed = 600f;

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public Vector3 Velocity { get; private set; }
        /// <summary>Pra onde ela quer virar (nulo = pra lugar nenhum): os ombros vao antes (IzzyBody).</summary>
        public Vector3? Heading { get; private set; }
        public bool InteractPressed { get; private set; }
        // E vale pra uma coisa so: quem usa apaga (loja e gato no mesmo quadro nao disparam juntos).
        public bool UseInteract() { if (!InteractPressed) return false; InteractPressed = false; return true; }
        // Alguma tela esta com a Izzy (foto, celular, mochila, loja, cuidado, leitura, Ver): congela andar e E.
        // Conduzida por uma interacao (Interactions): tambem conta como congelada, mas o corpo obedece a ActGoal/ActFace.
        public bool Frozen { get => frozen || Acting; set { if (frozen && !value) unfrozeFrame = Time.frameCount; frozen = value; } }
        // Regra unica pra abrir tela: ninguem com a Izzy, nem uma tela que fechou neste quadro (o mesmo B/Esc nao vaza).
        public bool Busy => Frozen || unfrozeFrame == Time.frameCount;
        bool frozen;
        public bool Acting { get => acting; set { if (acting && !value) unfrozeFrame = Time.frameCount; acting = value; } }
        bool acting;
        [System.NonSerialized] public Vector3? ActGoal;      // anda ate aqui
        [System.NonSerialized] public Vector3 ActFace;       // e olha pra ca (direcao)
        /// <summary>Parada, vira o corpo pra ca (a lanterna apontou longe demais pro braco). Andando nao conta.</summary>
        [System.NonSerialized] public Vector3? Face;
        /// <summary>Levada pelo barco (Ferry): a posicao vem de fora, daqui sai so o passo. Nulo = anda sozinha.</summary>
        [System.NonSerialized] public Vector3? Led;
        /// <summary>Quanto o jogador empurra o direcional, mesmo congelada (sair andando cancela a acao).</summary>
        public float RawMove { get; private set; }
        int unfrozeFrame = -1;

        CharacterController cc;
        Transform body;
        Animator anim;
        CareMenu care;
        Transform visual;
        Quaternion visualRest;
        Vector2 lean, leanVel;   // x = frente/tras, y = lado

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            body = transform.Find("Body");
            anim = GetComponentInChildren<Animator>();
            care = GetComponent<CareMenu>();
            visual = anim != null ? anim.transform : body;
            if (visual != null) visualRest = visual.localRotation;
        }

        void Update()
        {
            var move = Controls.Move.ReadValue<Vector2>();
            RawMove = Mathf.Clamp01(move.magnitude);
            if (Led is { } led)
            {
                Velocity = led; Heading = led.sqrMagnitude > 0.04f ? led.normalized : null;
                IsRunning = IsCrouching = InteractPressed = false;
                if (anim != null) { anim.SetFloat("Speed", led.magnitude, 0.12f, Time.deltaTime); anim.SetFloat("Passo", Mathf.Clamp(led.magnitude / 1.4f, 0.3f, 1f)); anim.SetBool("Crouch", false); }
                return;
            }
            move = Frozen ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);

            IsCrouching = Held(Controls.Crouch, Prefs.Now.crouchToggle, ref crouchOn);
            if (RawMove < 0.1f) runOn = false;   // parou: a corrida alternada desliga
            IsRunning = Held(Controls.Sprint, Prefs.Now.runToggle, ref runOn) && !IsCrouching;
            InteractPressed = !Frozen && Controls.Interact.WasPressedThisFrame();

            // Abaixar e levantar levam um quarto de segundo; parada, so da o primeiro passo depois de baixar.
            crouched = Mathf.MoveTowards(crouched, IsCrouching ? 1f : 0f, Time.deltaTime / 0.25f);
            float speed = Mathf.Lerp(IsRunning ? runSpeed : walkSpeed, crouchSpeed, crouched);
            if (IsCrouching && Velocity.magnitude < crouchSpeed) speed *= Mathf.InverseLerp(0.4f, 1f, crouched);
            // "frente" e pra onde a camera olha (no pier ela vira pro mar)
            float yaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            var target = Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y) * speed;
            if (Acting && ActGoal is { } goal) { target = goal - transform.position; target.y = 0f; target = Vector3.ClampMagnitude(target * 5f, walkSpeed); }
            Heading = target.sqrMagnitude > 0.04f ? target.normalized : Acting && ActFace.sqrMagnitude > 0.01f ? ActFace : Frozen ? null : Face;
            var before = Velocity;
            // Ela anda pra onde esta virada: com o destino nas costas, primeiro freia e gira, depois arranca (nunca desliza de costas).
            var desired = target;
            if (!Acting && Heading is { } h)
                desired = Vector3.RotateTowards(transform.forward, h, 25f * Mathf.Deg2Rad, 0f) * (target.magnitude * Mathf.InverseLerp(100f, 45f, Vector3.Angle(transform.forward, h)));
            float rate = (desired.sqrMagnitude >= Velocity.sqrMagnitude ? accel : decel) * Time.deltaTime;
            Velocity = Vector3.Dot(Velocity, desired) > 0f ? Vector3.RotateTowards(Velocity, desired, 14f * Time.deltaTime, rate) : Vector3.MoveTowards(Velocity, desired, rate);
            cc.SimpleMove(Acting ? Velocity : Around(Velocity));
            Lean((Velocity - before) / Mathf.Max(Time.deltaTime, 1e-4f));
            Turn();

            if (anim != null)
            {
                // so o que ela anda pra frente mexe as pernas; a velocidade ja vem suave (accel/decel), amortecer de novo atrasava o passo
                anim.SetFloat("Speed", Mathf.Max(0f, Vector3.Dot(cc.velocity, transform.forward)));
                anim.SetFloat("Passo", Mathf.Clamp(anim.GetFloat("Speed") / 1.4f, 0.3f, 1f));   // passada mais lenta: 1,4 m/s (IzzyGaits)
                anim.SetBool("Crouch", IsCrouching);
                anim.SetBool("Caring", care != null && care.IsOpen);
            }
            // Sem animacao (modelo estatico): corpo achatado mostra a postura agachada.
            else if (body != null)
                body.localScale = new Vector3(1f, IsCrouching ? 0.6f : 1f, 1f);
        }

        // Vira com aceleracao propria, igual em qualquer taxa de quadros. Olha pra onde quer ir; raspando na parede, acompanha a parede.
        float yawVel;
        void Turn()
        {
            float dt = Time.deltaTime, yaw = transform.eulerAngles.y;
            if (dt <= 0f) return;
            var face = Acting && ActFace.sqrMagnitude > 0.01f && Velocity.sqrMagnitude < 0.6f ? ActFace : Heading ?? Vector3.zero;
            face.y = 0f;
            if (face.sqrMagnitude < 0.01f) { yawVel *= Mathf.Exp(-14f * dt); yaw += yawVel * dt; }
            else
            {
                var went = cc.velocity; went.y = 0f;
                if (!Acting && went.sqrMagnitude > 0.25f && Vector3.Angle(went, Velocity) > 15f && Vector3.Angle(went, face) < 89f) face = went;
                float against = Mathf.Clamp01(-Vector3.Dot(Velocity, face.normalized) / walkSpeed);   // ainda indo pro outro lado: o peso segura o giro
                yaw = Mathf.SmoothDampAngle(yaw, Quaternion.LookRotation(face).eulerAngles.y, ref yawVel, turnTime, turnSpeed * (1f - 0.6f * against), dt);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // Segurar ou alternar, como o jogador preferir.
        bool crouchOn, runOn;
        float crouched;   // 0 em pe, 1 embaixo
        bool Held(UnityEngine.InputSystem.InputAction a, bool toggle, ref bool on)
        {
            if (!toggle) { on = false; return a.IsPressed(); }
            if (!Frozen && a.WasPressedThisFrame()) on = !on;
            return on;
        }

        // Gato, poste, caixote ou outra coisa estreita bem na frente: passa pelo lado mais perto em vez de empurrar.
        // Parede (larga) continua com o jogador: ela so escorrega pela lateral.
        Vector3 Around(Vector3 v)
        {
            float pace = v.magnitude;
            if (pace < 0.5f) return v;
            Vector3 dir = v / pace, foot = transform.TransformPoint(cc.center) + Vector3.down * (cc.height / 2f - cc.radius - cc.stepOffset);
            float ahead = 0.25f + pace * 0.12f;
            if (!Physics.CapsuleCast(foot, foot + Vector3.up * Mathf.Max(0f, cc.height - 2f * cc.radius - cc.stepOffset), cc.radius, dir, out var hit, ahead, ~0, QueryTriggerInteraction.Ignore)
                || hit.normal.y > 0.6f) return v;
            var right = Vector3.Cross(Vector3.up, dir);
            var b = hit.collider.bounds;
            float half = Mathf.Abs(right.x) * b.extents.x + Mathf.Abs(right.z) * b.extents.z;
            if (half > 0.75f) return v;
            float side = Vector3.Dot(b.center - transform.position, right);
            var pass = right * (side > 0f ? -1f : 1f);
            return Vector3.Slerp(dir, pass, Mathf.Lerp(0.75f, 0.3f, hit.distance / ahead)) * pace;
        }

        // Corpo inclina na direcao da aceleracao (pra frente ao arrancar, pra tras ao frear) e, ao parar,
        // passa do ponto e volta (mola amortecida): o follow-through que tira a cara de boneco deslizando.
        /// <summary>Deitada: quem deita cuida do modelo.</summary>
        [System.NonSerialized] public bool Lying;
        void Lean(Vector3 acc)
        {
            if (visual == null || Lying) return;
            float dt = Time.deltaTime;
            var local = transform.InverseTransformDirection(acc);
            var target = new Vector2(Mathf.Clamp(local.z * leanPerAccel, -10f, 10f), Mathf.Clamp(-local.x * leanPerAccel, -8f, 8f));
            leanVel += (target - lean) * 90f * dt;
            leanVel *= Mathf.Exp(-9f * dt);
            lean += leanVel * dt;
            visual.localRotation = visualRest * Quaternion.Euler(lean.x, 0f, lean.y);
        }

        /// <summary>Dispara uma acao curta do Animator ("Interact", "PickUp").</summary>
        public void Play(string trigger)
        {
            if (anim != null) anim.SetTrigger(trigger);
        }
    }
}
