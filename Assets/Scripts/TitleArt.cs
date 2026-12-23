using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Whiskers
{
    // Arte animada da tela inicial (fonte: Art/Titulo): a Izzy com o Theo, o Gael, o Heitor e o Graveto na porta de casa.
    // Pelo e luz desse nivel nao cabem em tempo real no Switch, entao o jogo toca o ciclo pronto de 30 s. A capa e o primeiro
    // quadro do video: aparece na hora, segura a tela enquanto ele carrega e fica no lugar dele pra quem pediu menos movimento.
    public static class TitleArt
    {
        const float Ratio = 2560f / 1462f, Widest = 2.4f;

        /// <summary>Onde a imagem fica numa tela de w por h, sem nunca cortar a Izzy nem os gatos deitados.</summary>
        public static Rect Fit(float w, float h)
        {
            float spare = Mathf.Max(0f, w - h * Widest);   // telas alem de 21:9: a sobra fica do lado do titulo
            w -= spare;
            float height = Mathf.Max(h, w / Ratio), width = height * Ratio;
            return new Rect(spare + (w - width) * 0.58f, (h - height) * 0.76f, width, height);
        }

        static bool Still => Prefs.Now.reduceMotion || !Prefs.Now.cameraSway;

        public static VisualElement Build(VisualElement parent)
        {
            var box = Ui.El("layer title-art", parent);
            var art = Ui.El("title-art__img", box); art.style.backgroundImage = Resources.Load<Texture2D>("Titulo/capa");
            var film = Ui.El("title-art__img", box); film.style.display = DisplayStyle.None;
            var veil = Ui.El("title-art__veil", box); veil.style.backgroundImage = Resources.Load<Texture2D>("Titulo/veu");
            box.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float w = box.layout.width, h = box.layout.height;
                if (!(w > 0f && h > 0f)) return;
                var r = Fit(w, h);
                foreach (var e in new[] { art, film }) { e.style.left = r.x; e.style.top = r.y; e.style.width = r.width; e.style.height = r.height; }
            });

            var clip = Resources.Load<VideoClip>("Titulo/ciclo");
            if (clip == null) return box;
            var screen = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Video do titulo" };
            // waitForFirstFrame + skipOnDrop trava no quadro 0 quando o video comeca junto com a abertura do jogo; a capa ja cobre a espera
            var player = new GameObject("Video do titulo").AddComponent<VideoPlayer>();
            player.playOnAwake = false; player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; player.isLooping = true; player.skipOnDrop = true; player.waitForFirstFrame = false; player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = screen; player.clip = clip;
            film.style.backgroundImage = Background.FromRenderTexture(screen);
            player.errorReceived += (_, why) => { Debug.LogWarning($"[Titulo] Video indisponivel, fica a capa: {why}"); film.style.display = DisplayStyle.None; };
            bool on = false;   // o que foi pedido: isPlaying so vira verdade depois que o video carrega
            // fora de foco o video para onde esta; com menos movimento, volta pra capa
            box.schedule.Execute(() =>
            {
                if (player == null) return;
                bool run = !Still && Ui.Awake;
                if (run != on) { on = run; if (run) player.Play(); else player.Pause(); }
                film.style.display = !Still && player.frame > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }).Every(100);
            box.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (player != null) Object.Destroy(player.gameObject);
                screen.Release(); Object.Destroy(screen);
            });
            return box;
        }
    }
}
