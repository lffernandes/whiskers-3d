using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // Luz do ambiente que acende a noite (postes, janelas): GDD §14.3 "pontos dourados (janelas, lampadas)".
    // Cada uma acende num tempo proprio e pisca antes de firmar; apaga direto.
    public class NightLight : MonoBehaviour
    {
        static readonly float[] Flicker = { 0.07f, 0.09f, 0.05f, 0.16f, 0.06f };   // aceso/apagado alternado, depois fica aceso

        // Acende pelo relogio continuo (fim da tarde), nao pela troca de periodo.
        void OnEnable() { GameTime.LightsChanged += Apply; if (GameTime.Instance != null) Set(GameTime.Instance.LightsOn); }   // ligada no meio da noite (enfeite, feira) ja acende
        void OnDisable() => GameTime.LightsChanged -= Apply;

        void Apply(bool on)
        {
            StopAllCoroutines();
            if (on && isActiveAndEnabled) StartCoroutine(TurnOn());
            else Set(on);
        }

        IEnumerator TurnOn()
        {
            yield return new WaitForSeconds(Random.Range(0f, 1.5f));
            bool s = true;
            foreach (float d in Flicker) { Set(s); s = !s; yield return new WaitForSeconds(d); }
            Set(true);
        }

        void Set(bool on)
        {
            foreach (var l in GetComponentsInChildren<Light>(true)) l.enabled = on;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Brilho")) r.enabled = on;
        }
    }
}
