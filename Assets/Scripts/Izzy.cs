using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Izzy top-down (GDD §4.2.3): WASD/stick, Shift correr, Ctrl agachar (aproximacao silenciosa), E interagir.
    // shortcut: le teclado/gamepad direto, sem InputActions; trocar por actions quando entrar o toque (mobile).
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

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool InteractPressed { get; private set; }
        // E vale pra uma coisa so: quem usa apaga (loja e gato no mesmo quadro nao disparam juntos).
        public bool UseInteract() { if (!InteractPressed) return false; InteractPressed = false; return true; }
        // Alguma tela esta com a Izzy (foto, celular, mochila, loja, cuidado, leitura, Ver): congela andar e E.
        public bool Frozen { get => frozen; set { if (frozen && !value) unfrozeFrame = Time.frameCount; frozen = value; } }
        // Regra unica pra abrir tela: ninguem com a Izzy, nem uma tela que fechou neste quadro (o mesmo B/Esc nao vaza).
        public bool Busy => frozen || unfrozeFrame == Time.frameCount;
        bool frozen;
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
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            if (kb != null)
                move = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                                   (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            if (pad != null && pad.leftStick.ReadValue().sqrMagnitude > move.sqrMagnitude)
                move = pad.leftStick.ReadValue();
            move = Frozen ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);

            IsCrouching = (kb != null && kb.leftCtrlKey.isPressed) || (pad != null && pad.leftTrigger.isPressed);
            IsRunning = !IsCrouching && ((kb != null && kb.leftShiftKey.isPressed) || (pad != null && pad.rightTrigger.isPressed));
            InteractPressed = !Frozen && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame));

            float speed = IsCrouching ? crouchSpeed : IsRunning ? runSpeed : walkSpeed;
            // "frente" e pra onde a camera olha (no pier ela vira pro mar)
            float yaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            var target = Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y) * speed;
            var before = Velocity;
            Velocity = Vector3.MoveTowards(Velocity, target, (target.sqrMagnitude >= Velocity.sqrMagnitude ? accel : decel) * Time.deltaTime);
            cc.SimpleMove(Velocity);
            Lean((Velocity - before) / Mathf.Max(Time.deltaTime, 1e-4f));

            if (Velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Velocity), 12f * Time.deltaTime);

            if (anim != null)
            {
                var v = cc.velocity; v.y = 0f;
                anim.SetFloat("Speed", v.magnitude, 0.1f, Time.deltaTime);
                anim.SetBool("Crouch", IsCrouching);
                anim.SetBool("Caring", care != null && care.IsOpen);
            }
            // Sem animacao (modelo estatico): corpo achatado mostra a postura agachada.
            else if (body != null)
                body.localScale = new Vector3(1f, IsCrouching ? 0.6f : 1f, 1f);
        }

        // Corpo inclina na direcao da aceleracao (pra frente ao arrancar, pra tras ao frear) e, ao parar,
        // passa do ponto e volta (mola amortecida): o follow-through que tira a cara de boneco deslizando.
        void Lean(Vector3 acc)
        {
            if (visual == null) return;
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
