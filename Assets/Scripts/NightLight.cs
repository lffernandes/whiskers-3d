using UnityEngine;

namespace Whiskers
{
    // Luz do ambiente que acende a noite (postes, janelas): GDD §14.3 "pontos dourados (janelas, lampadas)".
    public class NightLight : MonoBehaviour
    {
        // Acende pelo relogio continuo (fim da tarde), nao pela troca de periodo.
        void OnEnable() => GameTime.LightsChanged += Apply;
        void OnDisable() => GameTime.LightsChanged -= Apply;

        void Apply(bool on)
        {
            foreach (var l in GetComponentsInChildren<Light>(true)) l.enabled = on;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Brilho")) r.enabled = on;
        }
    }
}
