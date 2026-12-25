using System;
using UnityEngine;

namespace Whiskers
{
    // Um canteiro dos gatos: as vagas, o regador que mora no tampo e a plaquinha "pronto" vista de longe.
    public class GardenBed : MonoBehaviour
    {
        public string id, place;      // id vai pro save; place: "praça", "casa"
        public PlantSpot[] spots = new PlantSpot[0];
        public Transform can;         // origem na alca
        public ParticleSystem drops;

        /// <summary>Alguma vaga pede agua hoje.</summary>
        public bool Dry => Array.Exists(spots, s => s.Thirsty);

        /// <summary>Uma gota do bico ate a terra desta vaga: a velocidade sai certa pra cair dentro dela.</summary>
        public void Drop(Transform rose, Vector3 soil)
        {
            if (drops == null) return;
            var from = rose.position + UnityEngine.Random.insideUnitSphere * 0.022f;
            var to = soil + new Vector3(UnityEngine.Random.Range(-0.13f, 0.13f), 0f, UnityEngine.Random.Range(-0.13f, 0.13f));
            float g = -Physics.gravity.y * drops.main.gravityModifier.constant, t = 0.3f;
            var v = (to - from) / t + Vector3.up * (g * t / 2f);
            float day = GameTime.Daylight;
            drops.Emit(new ParticleSystem.EmitParams { position = from, velocity = v, startLifetime = t, startColor = new Color(0.72f * day, 0.88f * day, 0.96f * day, 0.95f) }, 1);
        }

        Izzy izzy; Ui.Prompt ready;
        void Start() => izzy = FindAnyObjectByType<Izzy>();
        void LateUpdate()
        {
            if (izzy == null) return;
            var ripe = Array.Find(spots, s => s.Ripe);
            float d = ripe == null ? 99f : Spot.Reach(izzy.transform.position, transform.position, 5f);
            if (izzy.Frozen || d > 5f || Array.Exists(spots, s => !float.IsInfinity(Spot.Reach(izzy.transform.position, s.transform.position, s.radius)))) { ready?.Hide(); return; }
            ready ??= new Ui.Prompt();
            ready.Set(ripe.transform.position + Vector3.up * 0.6f, "check", "Pronta para colher", false);
        }
        void OnDisable() => ready?.Hide();
    }
}
