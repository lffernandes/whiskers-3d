using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Ponto de uso da casa e da praca (cama, notebook, bau, canto dos gatos, barco): chega perto, aparece a dica, E usa.
    // So um por vez: o mais perto, no mesmo andar. Gato solto ao lado ganha do movel (a roda dele usa o mesmo E).
    [DefaultExecutionOrder(-5)]
    public abstract class Spot : MonoBehaviour
    {
        public float radius = 1.2f;
        [Tooltip("Altura da dica acima deste ponto.")]
        public float promptHeight = 1.3f;

        static readonly List<Spot> all = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        protected Izzy izzy;
        Ui.Prompt prompt;

        /// <summary>O que o E faz agora (null = nada, sem dica).</summary>
        protected abstract (string icon, string label)? Offer { get; }
        public abstract void Use();

        protected virtual void Start() => izzy = FindAnyObjectByType<Izzy>();
        protected virtual void OnEnable() => all.Add(this);
        protected virtual void OnDisable() { all.Remove(this); prompt?.Hide(); }

        /// <summary>Distancia no plano; infinito fora do alcance ou em outro andar.</summary>
        public static float Reach(Vector3 from, Vector3 spot, float radius)
        {
            var d = from - spot;
            if (Mathf.Abs(d.y) > 1f) return float.PositiveInfinity;
            d.y = 0f;
            return d.magnitude <= radius ? d.magnitude : float.PositiveInfinity;
        }

        /// <summary>Ganha do gato solto quando ela esta mais perto deste ponto que dele.</summary>
        protected virtual bool BeforeCats => false;
        public static bool Beats(Vector3 from, float cat) { foreach (var s in all) if (s.BeforeCats && Reach(from, s.transform.position, s.radius) < cat && s.Offer != null) return true; return false; }

        bool Mine
        {
            get
            {
                if (izzy == null || InteractionWheel.Target != null || Offer == null) return false;
                float d = Reach(izzy.transform.position, transform.position, radius);
                if (float.IsInfinity(d)) return false;
                foreach (var s in all) if (s != this && Reach(izzy.transform.position, s.transform.position, s.radius) < d && s.Offer != null) return false;
                return true;
            }
        }

        protected virtual void Update() { if (izzy != null && !izzy.Busy && Mine && izzy.UseInteract()) Use(); }

        void LateUpdate()
        {
            prompt ??= new Ui.Prompt();
            if (izzy == null || izzy.Frozen || !Mine) { prompt.Hide(); return; }
            var (icon, label) = Offer.Value;
            prompt.Set(transform.position + Vector3.up * promptHeight, icon, label);
        }
    }
}
