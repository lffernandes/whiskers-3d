using UnityEngine;

namespace Whiskers
{
    // Quem mora com a Izzy e vive no computador: sentado, digita, usa o mouse, confere um monitor e o outro. Sem fala e sem nome.
    // Por cima do clipe sentado: bracos por IK, punho e dedos nas teclas e no mouse, olhar nas telas. Longe da vista, nada roda.
    [RequireComponent(typeof(Animator)), DefaultExecutionOrder(600)]   // depois do Animator, antes do rosto
    public class Dweller : MonoBehaviour
    {
        public Transform keyboard, mouse;          // as teclas; o mouse
        public Renderer code, scene;               // telas
        public float codeSpeed = 0.035f;           // linhas de codigo subindo enquanto digita (fracao da textura por s)
        public int cols = 4, rows = 2;             // quadros do modelo girando na outra tela

        enum Doing { Digita, Mouse, Confere }
        Doing doing;
        Animator anim;
        IzzyFace face;
        Renderer[] body;
        MaterialPropertyBlock block;
        HandPoses left, right;
        readonly float[,] tap = new float[2, 4];   // 1 = tecla no fundo
        readonly float[] shift = new float[2], goal = new float[2];
        float until, scroll, nextKey, pauseUntil, nextPause, mouseK, readK, turn, click;
        Vector2 slide, slideGoal;
        float nextSlide;
        Vector3 gaze;
        static readonly int St = Shader.PropertyToID("_BaseMap_ST");
        const float Wrist = 0.118f;                // do punho ate a ponta dos dedos em arco, na horizontal
        const float Above = 0.084f;                // altura do punho sobre as teclas
        const float Lean = 9f;                     // tronco pra frente: o braco dele e curto

        internal struct Arm { public Transform shoulder, elbow, hand; }
        Arm armL, armR;
        Transform spine, head;

        void Awake()
        {
            anim = GetComponent<Animator>();
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            body = GetComponentsInChildren<Renderer>();
            left = new HandPoses(anim, true); right = new HandPoses(anim, false);
            Arm Of(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) => new() { shoulder = anim.GetBoneTransform(a), elbow = anim.GetBoneTransform(b), hand = anim.GetBoneTransform(c) };
            armL = Of(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            armR = Of(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            spine = anim.GetBoneTransform(HumanBodyBones.Spine); head = anim.GetBoneTransform(HumanBodyBones.Head);
            home = mouse.localPosition;
            block = new MaterialPropertyBlock();
            Tile(scene, new Vector4(1f / cols, 1f / rows, 0f, 1f - 1f / rows));
        }
        void Start() { face = GetComponent<IzzyFace>(); if (face != null) face.Show(Mood.Concentrada); }
        void OnEnable() => anim.Play("Sentada", 0, 0.3f);

        void Tile(Renderer r, Vector4 st) { if (r == null) return; r.GetPropertyBlock(block); block.SetVector(St, st); r.SetPropertyBlock(block); }
        bool Seen => !body[0].forceRenderingOff && System.Array.Exists(body, r => r.isVisible);
        bool Typing => doing == Doing.Digita && Time.time >= pauseUntil;

        void Update()
        {
            if (!Seen) return;
            float dt = Time.deltaTime, now = Time.time;
            if (now > until)
            {
                // quase sempre digitando: e a pessoa mais concentrada da ilha
                doing = doing != Doing.Digita ? Doing.Digita : Random.value < 0.55f ? Doing.Mouse : Doing.Confere;
                until = now + (doing == Doing.Digita ? Random.Range(5f, 10f) : Random.Range(3f, 5f));
            }
            if (now > nextPause) { pauseUntil = now + Random.Range(0.3f, 0.9f); nextPause = pauseUntil + Random.Range(1.2f, 3.2f); }   // digita em rajadas, para, pensa
            mouseK = Mathf.MoveTowards(mouseK, doing == Doing.Mouse ? 1f : 0f, dt * 2.2f);
            readK = Mathf.MoveTowards(readK, doing == Doing.Confere ? 1f : 0f, dt * 1.8f);

            // teclas: um dedo de cada vez, trocando de mao, e a mao desliza pra alcancar a tecla seguinte
            if (Typing && now >= nextKey)
            {
                int hand = mouseK > 0.1f ? 0 : Random.value < 0.5f ? 0 : 1;
                tap[hand, Random.value < 0.4f ? 0 : Random.Range(1, 4)] = 1f;
                goal[hand] = Random.Range(-1f, 1f);
                nextKey = now + Random.Range(0.07f, 0.17f);
            }
            for (int h = 0; h < 2; h++)
            {
                shift[h] = Mathf.Lerp(shift[h], goal[h], 1f - Mathf.Exp(-9f * dt));
                for (int f = 0; f < 4; f++) tap[h, f] = Mathf.MoveTowards(tap[h, f], 0f, dt * 7f);
            }
            // mouse: arrasta, para, clica
            if (doing == Doing.Mouse && now >= nextSlide)
            {
                nextSlide = now + Random.Range(0.45f, 1.1f);
                slideGoal = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                if (Random.value < 0.6f) click = 1f;
            }
            slide = Vector2.Lerp(slide, doing == Doing.Mouse ? slideGoal : Vector2.zero, 1f - Mathf.Exp(-6f * dt));
            click = Mathf.MoveTowards(click, 0f, dt * 5f);

            if (Typing) scroll = Mathf.Repeat(scroll + codeSpeed * dt, 1f);
            Tile(code, new Vector4(1f, 0.5f, 0f, -scroll));
            if (mouseK > 0.9f) turn += dt * (2f + 6f * (slideGoal - slide).magnitude);   // o modelo gira junto com a mao
            int q = (int)turn % (cols * rows);
            Tile(scene, new Vector4(1f / cols, 1f / rows, q % cols / (float)cols, 1f - (q / cols + 1f) / rows));

            var look = doing == Doing.Mouse || doing == Doing.Confere && Mathf.Sin(now * 1.4f) > 0f ? scene : code;
            var want = look.transform.position + look.transform.up * (0.05f * Mathf.Sin(now * 0.8f));
            gaze = gaze == default ? want : Vector3.Lerp(gaze, want, 1f - Mathf.Exp(-4f * dt));
            if (face != null) face.Watch = gaze;
        }

        // mouse e filho da mesa e a mao vai junto dele
        Vector3 MouseAt => mouse.parent.TransformPoint(home + new Vector3(0.012f + slide.x * 0.02f, 0f, slide.y * 0.018f));
        Vector3 home;

        static Vector3 Forward(Transform t) => Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;

        void OnAnimatorIK(int layer)
        {
            anim.SetLookAtWeight(1f, 0.18f + 0.12f * readK, 0.8f, 0f, 0.6f);   // conferindo, inclina mais pra tela
            anim.SetLookAtPosition(gaze);
        }

        // Dois ossos (lei dos cossenos), cotovelo pra fora e pra baixo. O IK do Animator erra o punho por 3 a 4 cm.
        internal static void Reach(Arm a, Vector3 at, Vector3 outward)
        {
            var o = a.shoulder.position;
            float up = Vector3.Distance(o, a.elbow.position), fore = Vector3.Distance(a.elbow.position, a.hand.position);
            var to = at - o;
            float d = Mathf.Clamp(to.magnitude, 0.05f, (up + fore) * 0.995f);
            to.Normalize();
            var pole = Vector3.ProjectOnPlane(outward * 0.6f + Vector3.down, to).normalized;
            float along = (up * up - fore * fore + d * d) / (2f * d);
            var bend = o + to * along + pole * Mathf.Sqrt(Mathf.Max(0f, up * up - along * along));
            a.shoulder.rotation = Quaternion.FromToRotation(a.elbow.position - o, bend - o) * a.shoulder.rotation;
            a.elbow.rotation = Quaternion.FromToRotation(a.hand.position - a.elbow.position, o + to * d - a.elbow.position) * a.elbow.rotation;
        }

        void LateUpdate()
        {
            if (!Seen || !left.Ready) return;
            var fwd = Forward(keyboard); var side = Vector3.Cross(Vector3.up, fwd);
            float m = Mathf.SmoothStep(0f, 1f, mouseK);
            float lean = Lean + 7f * m;
            spine.rotation = Quaternion.AngleAxis(lean, side) * spine.rotation;
            head.rotation = Quaternion.AngleAxis(-lean * 0.8f, side) * head.rotation;
            Vector3 Keys(int h) => keyboard.position + side * ((h == 0 ? -0.095f : 0.095f) + 0.022f * shift[h]) - fwd * Wrist + Vector3.up * Above;
            mouse.position = MouseAt;
            var onMouse = mouse.position - fwd * 0.115f + Vector3.up * 0.085f;
            Reach(armL, Keys(0), -side);
            Reach(armR, Vector3.Lerp(Keys(1), onMouse, m) + Vector3.up * (0.05f * Mathf.Sin(mouseK * Mathf.PI)), side);   // levanta de um pro outro
            Turn(left, fwd + side * 0.16f);
            Turn(right, fwd - side * (0.16f * (1f - m)));
            left.Pose(Grip.Digitar); right.Pose(mouseK > 0.5f ? Grip.Mouse : Grip.Digitar);
            for (int f = 0; f < 4; f++)
            {
                left.press[f] = Press(tap[0, f]);
                right.press[f] = Press(tap[1, f]) * (1f - m) + (f == 0 ? 7f * Mathf.Sin(click * Mathf.PI) * m : 0f);
            }
            left.Apply(Time.deltaTime); right.Apply(Time.deltaTime);
        }

        // levanta um pouco antes, desce na tecla e volta
        static float Press(float t) => t <= 0f ? 0f : t > 0.7f ? -5f * (1f - t) / 0.3f : 9f * Mathf.Sin(t / 0.7f * Mathf.PI);

        // punho na direcao do teclado, palma pra baixo
        static void Turn(HandPoses h, Vector3 fwd)
        {
            fwd = (fwd.normalized - Vector3.up * 0.12f).normalized;
            h.Hand.rotation = Quaternion.LookRotation(fwd, Vector3.ProjectOnPlane(Vector3.down, fwd)) * Quaternion.Inverse(Quaternion.LookRotation(h.Fingers, h.PalmOut)) * h.Hand.rotation;
        }

        /// <summary>Pra prova: folga (m) entre a ponta do dedo mais baixo e o que esta embaixo dela (teclas; direita no mouse, o mouse).</summary>
        public (float left, float right) Clearance
        {
            get
            {
                float a = float.MaxValue, b = float.MaxValue, top = keyboard.GetComponent<Renderer>().bounds.max.y, on = mouseK > 0.98f ? mouse.GetComponent<Renderer>().bounds.max.y : top;
                for (int f = 0; f < 4; f++) { a = Mathf.Min(a, left.Tip(f).y - top); b = Mathf.Min(b, right.Tip(mouseK > 0.98f ? f % 2 : f).y - on); }
                return (a, b);
            }
        }
    }
}
