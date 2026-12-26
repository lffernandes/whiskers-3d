using UnityEngine;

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

        void Awake() { Instance = this; Surfaces(); }
        void OnValidate() => Surfaces();
        void OnDestroy() { if (Instance == this) Instance = null; }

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
