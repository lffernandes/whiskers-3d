using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Abertura do jogo e unica troca de cena. Um papel claro cobre a tela, tudo carrega por baixo e so entao aparece.
    // O gatinho brinca sozinho; o fio desenrolado e o progresso informado pela Unity, nunca um tempo inventado.
    // Lugar do jogo (Worlds) abre com a ilustracao dele e uma dica; a tela inicial, so com o gatinho.
    // Quem aparece fica pelo menos MinimumSeconds: a dica precisa dar tempo de ler. Cena mais demorada que isso nao espera mais nada.
    public class Loading : MonoBehaviour
    {
        /// <summary>Trocando de cena: ninguem recebe comando.</summary>
        public static bool Busy { get; private set; }
        /// <summary>O papel ainda tampa a cena: o que ela tem pra mostrar espera.</summary>
        public static bool Covered { get; private set; }
        /// <summary>A ultima troca falhou: o menu conta ao jogador quando o papel sai.</summary>
        public static (string title, string text)? Trouble;
        /// <summary>Tempo minimo de tela visivel (s). Unico lugar que decide isso.</summary>
        public const float MinimumSeconds = 5f;
        const float FadeTime = 0.3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Busy = Covered = false; Trouble = null; }

        VisualElement cover, content, yarn, ball, wool;
        Label percent;
        float shown, real, moved, since, seenAt;   // seenAt: quando a tela ficou visivel por inteiro; real: o que a Unity informou; shown: o que o fio mostra
        bool done, kitten, leaving;
        Texture2D art;   // so do lugar pra onde vai; sai da memoria com o papel
        string waiting = "Carregando";

        /// <summary>A cena so liga com tudo lido e a tela vista pelo tempo minimo.</summary>
        public static bool MayActivate(float progress, float seen) => progress >= 0.9f && seen >= MinimumSeconds;
        /// <summary>O que o fio mostra: nunca mais que o lido, e sem correr pro fim quando a leitura foi rapida.</summary>
        public static float Shown(float real, float seen) => Mathf.Min(real, 0.9f * seen / MinimumSeconds);
        float Seen => kitten ? Mathf.Max(0f, Time.realtimeSinceStartup - seenAt) : 0f;

        /// <summary>Ate onde o fio pode ir: a Unity para em 0,9 com a cena lida e ainda desligada; 1 so com ela pronta.</summary>
        public static float Follow(float current, float progress, bool done, float dt) => Mathf.MoveTowards(current, done ? 1f : Mathf.Max(current, Mathf.Min(progress, 0.9f)), dt * 1.6f);

        /// <summary>Abertura: a cena da tela inicial ja esta aberta, falta preparar o que ela mostra.</summary>
        public static void Boot() => Begin(null);
        public static void Go(string scene) => Begin(scene);

        static void Begin(string scene)
        {
            if (Busy) return;
            Busy = Covered = true; Trouble = null;
            var go = new GameObject("Carregando");
            DontDestroyOnLoad(go);
            var l = go.AddComponent<Loading>();
            l.Build(Ui.Overlay(go), Worlds.Of(scene));
            if (scene != null) Ui.Fade(l.cover, false);   // na abertura o papel ja esta la no primeiro quadro
            l.StartCoroutine(l.Run(scene));
        }

        void Build(VisualElement root, Worlds.World place)
        {
            cover = Ui.El("layer loading", root);
            if (place != null)
            {
                cover.AddToClassList("loading--place"); cover.AddToClassList("loading--" + place.art);
                Ui.El("loading__art", cover).style.backgroundImage = art = Resources.Load<Texture2D>("Viagem/" + place.art);
            }
            content = Ui.El("loading__content" + (place == null ? " away" : " card"), cover);
            if (place != null)
            {
                Ui.Text(place.name, "loading__name", content);
                Ui.Text(Worlds.Tip(place), "loading__tip", content);
                kitten = true;   // tudo junto com o papel: nada entra depois
            }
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
            Application.runInBackground = true;   // Alt+Tab no meio nao para o carregamento
            leaving = true;
            yield return null;
            since = moved = Time.realtimeSinceStartup;
            if (kitten) seenAt = since + FadeTime;
            Ui.Fade(cover, true);
            if (scene != null) yield return Open(scene, scene == SaveGame.Title ? 0.5f : 1f);
            if (SaveGame.Problem != null)   // a cidade abriu e o jogo salvo nao: volta sem gravar nada
            {
                Trouble = ("Não consegui abrir o jogo", SaveGame.Problem);
                SaveGame.Problem = null;
                waiting = "Voltando ao menu";
                yield return Open(SaveGame.Title, 0.5f);
            }
            var menus = FindAnyObjectByType<Menus>();
            if (menus != null && menus.NeedsTitle) { float from = scene == null ? 0f : 0.5f; yield return menus.Prepare(p => real = Mathf.Lerp(from, 1f, p)); }
            if (Trouble == null)
            {
                while (kitten && Seen < MinimumSeconds) yield return null;   // a tela inicial se prepara por baixo do papel
                done = true;
                if (kitten)
                {
                    while (shown < 1f) yield return null;
                    yield return new WaitForSecondsRealtime(0.25f);   // a patinha inteira, um instante
                }
            }
            else while (Time.realtimeSinceStartup - since < FadeTime) yield return null;
            cover.pickingMode = PickingMode.Ignore;
            Ui.Fade(cover, false);
            leaving = Covered = false;
            yield return new WaitForSecondsRealtime(FadeTime);
            Application.runInBackground = SceneManager.GetActiveScene().name == SaveGame.Title;   // jogando sem foco, tudo espera
            Busy = false;   // so agora os comandos voltam
            cover = null;   // daqui pra frente o OnDestroy nao mexe em nada: outra viagem pode comecar neste mesmo quadro
            Destroy(gameObject);
        }

        IEnumerator Open(string scene, float share)
        {
            float start = Time.realtimeSinceStartup;
            var op = Application.CanStreamedLevelBeLoaded(scene) ? SceneManager.LoadSceneAsync(scene) : null;
            if (op == null)
            {
                Debug.LogError($"[Loading] Cena {scene} fora do build: rode Whiskers/Build Tela Inicial.");
                Trouble = scene == SaveGame.Title ? ("Não consegui voltar ao menu", "O jogo já está salvo. Você pode tentar de novo ou continuar jogando.")
                    : ("Não consegui abrir este lugar", "O jogo salvo não foi alterado. Tente de novo; se continuar, reinstale o jogo.");
                yield break;
            }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f || Time.realtimeSinceStartup - since < FadeTime + 0.05f) { real = op.progress * share; yield return null; }
            real = op.progress * share;
            float read = Time.realtimeSinceStartup;
            while (kitten && !MayActivate(op.progress, Seen)) yield return null;
            yield return null;
            float began = Time.realtimeSinceStartup;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null;   // Awake, Start e o primeiro desenho da cena nova ficam embaixo do papel
            var grass = FindAnyObjectByType<GrassField>();
            while (grass != null && !grass.Ready) yield return null;
            Debug.Log($"[Loading] {scene}: lida em {read - start:F2} s, ligada em {Time.realtimeSinceStartup - began:F2} s, vista por {Seen:F2} s antes de abrir");
            yield return null;
        }

        void ShowKitten()
        {
            if (kitten) return;
            kitten = true; seenAt = Time.realtimeSinceStartup + FadeTime;
            Ui.Fade(content, true);
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup, dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (since == 0f) return;
            if (!kitten && leaving && !done && now - since > FadeTime) ShowKitten();   // mais rapido que isso: so o papel passando
            float before = shown;
            shown = Follow(shown, kitten ? Shown(real, Seen) : real, done, dt);
            if (shown != before) moved = now;
            percent.text = $"{(now - moved > 15f && !done ? "Está demorando mais que o normal" : waiting)} {Mathf.FloorToInt(shown * 100f + 0.01f)}%";
            // o novelo emagrece e gira conforme solta fio
            ball.style.scale = new Scale(Vector2.one * Mathf.Lerp(1f, 0.7f, shown));
            wool.style.rotate = new Rotate(Angle.Degrees(shown * 360f));
            yarn.MarkDirtyRepaint();
        }

        void OnDestroy()
        {
            if (art != null) Resources.UnloadAsset(art);
            if (cover == null) return;
            Busy = Covered = false;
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
