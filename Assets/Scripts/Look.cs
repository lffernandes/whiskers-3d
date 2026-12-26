using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Whiskers
{
    // Acabamento visual da cena, num lugar so: cada efeito com a sua forca (0 desliga). Fica no objeto "Luz Quente".
    // Tabela dos valores e de onde cada um vale: docs/efeitos-visuais.md. A sombra lilas e a aquarela ficam no GameTime.
    public class Look : MonoBehaviour
    {
        public static Look Instance { get; private set; }

        [Header("Superficies")]
        [Tooltip("Cada telha, pedra, tabua, vaso e copa num tom um pouco diferente.")]
        [Range(0f, 2f)] public float pieces = 1f;
        [Tooltip("Troca o sorteio dos tons.")]
        public float pieceSeed = 3f;
        [Tooltip("Relevo macio de pedra, telha, tijolo, madeira e reboco.")]
        [Range(0f, 2f)] public float relief = 1f;
        [Tooltip("Brilho fosco de metal, louca e azulejo.")]
        [Range(0f, 2f)] public float sheen = 1f;

        [Header("Chao")]
        [Tooltip("Trevo, florzinha e pedrinha: parte do que foi sorteado que aparece.")]
        [Range(0f, 1f)] public float cover = 1f;

        [Header("Agua")]
        [Tooltip("Areia riscada e seixos no raso, entortados pela onda.")]
        [Range(0f, 1f)] public float seabed = 1f;

        [Header("Ar")]
        [Tooltip("Fumaca das chamines, polen e bruma.")]
        [Range(0f, 1f)] public float air = 1f;
        [Tooltip("Neblina propria do lugar (0 = a neblina comum, so no horizonte).")]
        [Range(0f, 1f)] public float haze = 0f;
        public float hazeFrom = 14f, hazeTo = 110f;
        public Color hazeTint = new(0.72f, 0.74f, 0.88f);

        /// <summary>Cor da neblina do periodo puxada pro tom do lugar, com a mesma claridade.</summary>
        public Color Hazed(Color fog) => Color.Lerp(fog, hazeTint * (fog.grayscale / Mathf.Max(0.05f, hazeTint.grayscale)), haze * 0.7f);

        /// <summary>Calibracao de um periodo.</summary>
        [System.Serializable] public struct Grade
        {
            [Range(0f, 1.5f)] public float bloom;
            [Range(-30f, 30f)] public float saturation, contrast;
            [Tooltip("Sombras pro lilas.")] [Range(0f, 1f)] public float lilac;
            [Tooltip("Luzes pro dourado.")] [Range(0f, 1f)] public float gold;
        }
        [Header("Brilho e cor")]
        [Tooltip("Halo em janela e lampada. De dia elas estao apagadas e o brilho fica em 0: ceu e parede clara nunca entram.")]
        [Range(0f, 2f)] public float bloom = 1f;
        [Tooltip("Correcao de cor do periodo inteira.")]
        [Range(0f, 1f)] public float grade = 1f;
        public Grade morning = new() { bloom = 0f, saturation = 5f, contrast = 4f, lilac = 0.25f, gold = 0.3f };
        public Grade afternoon = new() { bloom = 0f, saturation = 4f, contrast = 4f, lilac = 0.45f, gold = 0.3f };
        public Grade night = new() { bloom = 0.9f, saturation = 3f, contrast = 0f, lilac = 0.3f, gold = 0.3f };

        [Header("Foco (so em foto, gesto, conversa e entrega)")]
        [Tooltip("Desfoque macio do fundo. No jogo normal nunca aparece.")]
        [Range(0f, 1f)] public float focus = 1f;
        [Tooltip("Segundos pra entrar e sair.")]
        public float focusEase = 0.6f;

        DepthOfField blur; PhotoMode photo; TopDownCamera view; float focused, depth; bool weak;
        /// <summary>0 = tudo nitido, 1 = fundo desfocado.</summary>
        public float Focused => focused;

        // Sempre atras de quem aparece: o comeco do desfoque vem de longe ate parar logo depois do assunto.
        void LateUpdate()
        {
            if (blur == null) return;
            if (photo == null) photo = FindAnyObjectByType<PhotoMode>();
            var cam = Camera.main; if (cam == null) return;
            if (view == null) cam.TryGetComponent(out view);
            var who = photo != null && photo.Active ? (photo.LiveCat != null ? photo.LiveCat.transform : null) : view != null ? view.Subject : null;
            bool on = who != null && focus > 0f && Prefs.Now.softFocus && !weak;
            float ease = Prefs.Now.reduceMotion ? 1f : Time.unscaledDeltaTime / Mathf.Max(0.05f, focusEase);
            if (on)
            {
                float d = Mathf.Max(0.5f, Vector3.Dot(who.position + Vector3.up * 0.3f - cam.transform.position, cam.transform.forward));
                depth = focused <= 0f ? d : Mathf.Lerp(depth, d, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            }
            focused = Mathf.MoveTowards(focused, on ? 1f : 0f, ease);
            blur.active = focused > 0f;
            if (!blur.active) return;
            float k = Mathf.SmoothStep(0f, 1f, focused);
            blur.gaussianStart.value = depth + Mathf.Lerp(30f, 1.2f, k);
            blur.gaussianEnd.value = depth + Mathf.Lerp(60f, 4f + depth * 0.7f, k);
            blur.gaussianMaxRadius.value = Mathf.Lerp(0.5f, 1.1f, k * focus);
        }

        Bloom glow; ColorAdjustments tone; ShadowsMidtonesHighlights split;

        void Start()
        {
            var p = GetComponent<Volume>().profile;   // copia desta partida: o arquivo nao muda
            p.TryGet(out glow); p.TryGet(out tone); p.TryGet(out split); p.TryGet(out blur);
            weak = QualitySettings.names[QualitySettings.GetQualityLevel()] == "Mobile";   // Switch 1/celular: sem leitura de profundidade
            Paint();
            GameTime.PeriodChanged += Painted; Prefs.Changed += Paint;
        }

        void Painted(GameTime.Period _) => Paint();

        /// <summary>Brilho e cor do periodo de agora.</summary>
        public void Paint()
        {
            var g = GameTime.Instance == null ? morning : GameTime.Instance.Current switch { GameTime.Period.Manha => morning, GameTime.Period.Tarde => afternoon, _ => night };
            float b = Prefs.Now.glow ? bloom : 0f;
            Shader.SetGlobalFloat("_LuzForca", b > 0f ? 0.6f : 0f);
            if (glow != null) { glow.intensity.value = g.bloom * b; glow.active = b > 0f; }
            if (tone != null) { tone.saturation.value = g.saturation * grade; tone.contrast.value = g.contrast * grade; }
            if (split != null)
            {
                split.shadows.value = Vector4.Lerp(new(1f, 1f, 1f, 0f), new(0.97f, 0.92f, 1.10f, 0f), g.lilac * grade);
                split.highlights.value = Vector4.Lerp(new(1f, 1f, 1f, 0f), new(1.05f, 1f, 0.90f, 0f), g.gold * grade);
            }
        }

        void Awake() { Instance = this; Surfaces(); }
        void OnValidate() => Surfaces();
        void OnDestroy() { GameTime.PeriodChanged -= Painted; Prefs.Changed -= Paint; if (Instance == this) Instance = null; }

        public void Surfaces()
        {
            Shader.SetGlobalFloat("_Pecas", pieces); Shader.SetGlobalFloat("_PecasSemente", pieceSeed);
            Shader.SetGlobalFloat("_Relevo", relief);
            Shader.SetGlobalFloat("_BrilhoFosco", sheen);
            Shader.SetGlobalFloat("_FundoMar", seabed);
            if (haze > 0f) { RenderSettings.fogStartDistance = Mathf.Lerp(45f, hazeFrom, haze); RenderSettings.fogEndDistance = Mathf.Lerp(420f, hazeTo, haze); }
        }
    }
}
