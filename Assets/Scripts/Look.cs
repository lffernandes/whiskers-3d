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

        void Awake() { Instance = this; Surfaces(); }
        void OnValidate() => Surfaces();
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Surfaces()
        {
            Shader.SetGlobalFloat("_Pecas", pieces); Shader.SetGlobalFloat("_PecasSemente", pieceSeed);
            Shader.SetGlobalFloat("_Relevo", relief);
            Shader.SetGlobalFloat("_BrilhoFosco", sheen);
        }
    }
}
