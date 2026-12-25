using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Whiskers
{
    // A missao que a Izzy esta acompanhando (uma por vez) e os lugares que ela ja conhece. Acompanhar so orienta:
    // trocar ou parar nunca mexe no andamento do pedido. Quem mostra e o Hud, o MapScreen e o PawTrail.
    public class Tracker : MonoBehaviour
    {
        public static Tracker Instance { get; private set; }

        Whiskbook phone; Inventory bag;
        string cat;      // catId do pedido acompanhado; vazio = nenhum
        bool off;        // o jogador escolheu nao acompanhar nada: nao escolher sozinho
        readonly HashSet<string> seen = new();
        float lookAt;
        string scene;

        /// <summary>O passo de agora da missao acompanhada (nulo = nenhuma).</summary>
        public Quest.Step Step { get; private set; }
        /// <summary>Pra onde ir agora, nesta cena. Nulo = sem destino, ja chegou nao conta aqui.</summary>
        public Atlas.Place Target { get; private set; }

        void Awake()
        {
            Instance = this;
            phone = GetComponent<Whiskbook>(); bag = GetComponent<Inventory>();
            scene = SceneManager.GetActiveScene().name;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public Whiskbook.Request Tracked => string.IsNullOrEmpty(cat) ? null : phone.Requests.Find(r => r.catId == cat);
        public bool Tracks(Whiskbook.Request r) => r != null && r.catId == cat;

        /// <summary>Acompanha este pedido no lugar do anterior; nulo = nenhum.</summary>
        public void Track(Whiskbook.Request r)
        {
            cat = r?.catId; off = r == null;
            Look();
        }

        public Quest.State Now()
        {
            var inside = CatPartner.InCarrier; var street = StreetCat.Carried();
            var s = new Quest.State
            {
                here = scene, period = GameTime.Instance != null ? GameTime.Instance.Current : GameTime.Period.Manha,
                houseCat = inside != null && inside.House != null, otherCat = street != null,
                hasBox = bag.Count("caixa") > 0 || inside != null, hasCure = bag.Count(CatCorner.Cure) > 0,
            };
            return s;
        }

        /// <summary>O passo de qualquer pedido (a lista do mapa e do diario mostra todos).</summary>
        public Quest.Step StepOf(Whiskbook.Request r)
        {
            var s = Now();
            if (StreetCat.Carried() is { } c && c.id == r.catId) { s.carrying = true; s.otherCat = false; s.dirt = c.dirt; s.injury = c.injury; s.sick = c.sick; }
            return Quest.Now(r, s);
        }

        void Update() { if (Time.time >= lookAt) Look(); }

        void Look()
        {
            lookAt = Time.time + 0.25f;
            if (Tracked is { state: Whiskbook.RequestState.Delivered }) { cat = null; off = false; }
            // reconhecida ou ja na caixa: comeca a guiar sozinho, como antes, a menos que o jogador tenha desligado
            if (Tracked == null && !off && phone.Requests.Find(Whiskbook.Active) is { } ready) cat = ready.catId;
            Step = Tracked is { } r ? StepOf(r) : null;
            var atlas = Atlas.Of(scene);
            Target = Step != null && atlas != null ? atlas.Find(Step.Next) : null;
            if (atlas == null) return;
            foreach (var p in atlas.places)
                if (!p.known && !p.hidden && !seen.Contains(p.id) && Flat(transform.position, p.at) < Mathf.Max(6f, p.radius)) { seen.Add(p.id); if (p.id != Atlas.Pier) Ui.Toast("location_on", $"{p.name} entrou no mapa."); }
        }

        public static float Flat(Vector3 a, Vector3 b) { a.y = b.y; return Vector3.Distance(a, b); }

        /// <summary>Ja esteve la, conhece de casa, ou um pedido em andamento contou.</summary>
        public bool Knows(Atlas.Place p) => p.known || seen.Contains(p.id) || phone.Requests.Exists(r => r.state != Whiskbook.RequestState.Delivered && StepOf(r).place == p.id);
        public bool Visited(Atlas.Place p) => p.known || seen.Contains(p.id);

        public void Write(SaveData d) { d.tracked = cat; d.trackOff = off; d.places.AddRange(seen); }
        public void Read(SaveData d) { cat = d.tracked; off = d.trackOff; seen.Clear(); seen.UnionWith(d.places); }
    }
}
