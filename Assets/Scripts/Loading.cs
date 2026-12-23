using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Unica troca de cena do jogo. Um papel claro cobre a tela, a cena carrega por baixo e so entao aparece.
    // O gatinho brinca sozinho; o fio desenrolado e o progresso informado pela Unity, nunca um tempo inventado.
    public class Loading : MonoBehaviour
    {
        /// <summary>Trocando de cena: ninguem recebe comando.</summary>
        public static bool Busy { get; private set; }
        const float FadeTime = 0.3f;
        static float activation = 1f;   // quanto a ultima cena demorou pra ligar; a primeira vez conta como demorada

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Busy = false; activation = 1f; }

        VisualElement cover, content, yarn, ball, wool;
        Label percent;
        float shown;

        /// <summary>Ate onde o fio pode ir: a Unity para em 0,9 com a cena lida e ainda desligada; 1 so com ela pronta.</summary>
        public static float Follow(float current, float progress, bool done, float dt) => Mathf.MoveTowards(current, done ? 1f : Mathf.Min(progress, 0.9f), dt * 1.6f);

        public static void Go(string scene)
        {
            if (Busy) return;
            if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError($"[Loading] Cena {scene} fora do build: rode Whiskers/Build Tela Inicial."); return; }
            Busy = true;
            var go = new GameObject("Carregando");
            DontDestroyOnLoad(go);
            var l = go.AddComponent<Loading>();
            l.Build(Ui.Overlay(go));
            l.StartCoroutine(l.Run(scene));
        }

        void Build(VisualElement root)
        {
            cover = Ui.El("layer loading away", root);
            content = Ui.El("loading__content away", cover);
            var stage = Ui.El("loading__stage", content);
            yarn = Ui.El("loading__yarn", stage);
            yarn.generateVisualContent += DrawYarn;
            Ui.Flipbook("Titulo/gatinho", 8, 4, 32, 10f, "loading__cat", stage);
            ball = Ui.El("loading__ball", stage);
            wool = Ui.El("loading__wool", ball);
            wool.style.backgroundImage = Resources.Load<Texture2D>("Titulo/novelo");
            Ui.Flipbook("Titulo/gatinho_pata", 8, 4, 32, 10f, "loading__cat", stage);
            percent = Ui.Text("Carregando 0%", "loading__text", content);
        }

        IEnumerator Run(string scene)
        {
            float start = Time.realtimeSinceStartup;
            var op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            yield return null;
            Ui.Fade(cover, true);
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime) { Advance(op); yield return null; }
            // Pronta antes de o papel cobrir a tela: so a transicao. Senao, o gatinho entra e fica o bastante pra nao piscar.
            bool perceptible = op.progress < 0.9f || activation > 0.3f;
            if (perceptible)
            {
                Ui.Fade(content, true);
                for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { Advance(op); yield return null; }
            }
            while (op.progress < 0.9f || perceptible && shown < 0.9f) { Advance(op); yield return null; }
            float began = Time.realtimeSinceStartup;
            op.allowSceneActivation = true;
            while (!op.isDone) { Advance(op); yield return null; }
            yield return null;   // Awake, Start e o primeiro desenho da cena nova ficam embaixo do papel
            activation = Time.realtimeSinceStartup - began;
            Debug.Log($"[Loading] {scene}: lida em {began - start:F2} s, ligada em {activation:F2} s");
            yield return null;
            if (perceptible)
            {
                while (shown < 1f) { Advance(op); yield return null; }
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) yield return null;
            }
            cover.pickingMode = PickingMode.Ignore;
            Ui.Fade(cover, false);
            Busy = false;
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime) yield return null;
            Destroy(gameObject);
        }

        void OnDestroy() { if (cover != null) Busy = false; }

        void Advance(AsyncOperation op)
        {
            shown = Follow(shown, op.progress, op.isDone, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            percent.text = $"Carregando {Mathf.FloorToInt(shown * 100f + 0.01f)}%";
            // o novelo emagrece e gira conforme solta fio
            ball.style.scale = new Scale(Vector2.one * Mathf.Lerp(1f, 0.7f, shown));
            wool.style.rotate = new Rotate(Angle.Degrees(shown * 360f));
            yarn.MarkDirtyRepaint();
        }

        // ---------- o fio: uma curva so, do novelo ate virar a patinha ----------
        static Vector2[] path;
        static float[] along;   // comprimento acumulado
        static readonly Vector2[] Toes = { new(903, 92), new(929, 62), new(965, 62), new(991, 92) };

        static void Trace()
        {
            var p = new System.Collections.Generic.List<Vector2>();
            Vector2 a = new(0, 214), b = new(300, 214), c = new(560, 180), d = new(947, 168);
            void Curve(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) { for (int i = 0; i < 24; i++) { float t = i / 24f, u = 1 - t; p.Add(u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3); } }
            Curve(a, new(110, 236), new(210, 236), b);
            Curve(b, new(470, 170), new(400, 40), new(330, 90));      // lacada
            Curve(new(330, 90), new(270, 150), new(420, 226), c);
            Curve(c, new(680, 142), new(800, 168), d);
            for (int i = 0; i <= 90; i++) { float t = i / 90f, w = Mathf.PI * (0.5f - 4.5f * t), r = Mathf.Lerp(30f, 5f, t); p.Add(new Vector2(947, 138) + new Vector2(Mathf.Cos(w) * r * 1.25f, Mathf.Sin(w) * r)); }   // enrola na almofada da pata
            path = p.ToArray();
            along = new float[path.Length];
            for (int i = 1; i < path.Length; i++) along[i] = along[i - 1] + Vector2.Distance(path[i - 1], path[i]);
        }

        void DrawYarn(MeshGenerationContext m)
        {
            if (path == null) Trace();
            var g = m.painter2D;
            float k = yarn.contentRect.width / 1020f;
            g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round;
            void Line(float upTo, float width, Color color)
            {
                g.strokeColor = color; g.lineWidth = width * k;
                g.BeginPath(); g.MoveTo(path[0] * k);
                float end = along[^1] * upTo;
                for (int i = 1; i < path.Length; i++)
                {
                    if (along[i] <= end) { g.LineTo(path[i] * k); continue; }
                    g.LineTo(Vector2.Lerp(path[i - 1], path[i], Mathf.InverseLerp(along[i - 1], along[i], end)) * k);
                    break;
                }
                g.Stroke();
            }
            var red = yarn.resolvedStyle.color;
            var hint = red; hint.a = 0.16f;
            Line(1f, 5f, hint);                                       // o caminho que falta, bem apagado
            foreach (var t in Toes) { g.fillColor = shown >= 1f ? red : hint; g.BeginPath(); g.Arc(t * k, 12f * k, 0f, 360f); g.Fill(); }
            if (shown <= 0f) return;
            Line(shown, 9f, red);
        }
    }
}
