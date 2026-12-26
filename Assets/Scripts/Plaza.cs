using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Whiskers
{
    // Praca dos Gatos: abrigos, comedouros, bebedouro da fonte e camas, e quem esta usando cada coisa agora (um gato por ponto).
    // So diz o que existe e o que esta livre; quem anda, come e dorme e o HouseCat, e quem acolhe e o Interactions.
    [DefaultExecutionOrder(-50)]
    public class Plaza : MonoBehaviour
    {
        public static Plaza Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        [Tooltip("Raio da fonte com folga pro corpo do gato: por dentro disso ninguem corta caminho.")]
        public float fountain = 2.1f;
        [Tooltip("Anel onde os gatos passeiam.")]
        public float ringInner = 2.1f, ringOuter = 4f;
        [Tooltip("Ate onde ainda e praca.")]
        public float radius = 9f;
        [Tooltip("Cada gato come de novo depois disto (s). Nao comer nao muda nada nele.")]
        public float mealEvery = 150f;
        public Shelter[] shelters = new Shelter[0];     // a capacidade e o tamanho da lista
        public FoodBowl[] bowls = new FoodBowl[0];
        public Transform[] sips = new Transform[0];     // onde o gato fica pra beber, virado pra agua
        public Transform[] naps = new Transform[0];     // camas de todos
        public Transform way;                           // no anel, na frente dos abrigos: a passagem ate eles

        void Awake() => Instance = this;

        public static bool Near(Vector3 p) { if (Instance == null) return false; p -= Instance.transform.position; p.y = 0f; return p.magnitude < Instance.radius; }

        // ---- um gato por ponto ----
        readonly Dictionary<Component, Object> users = new();
        public bool Taken(Component point) => users.TryGetValue(point, out var u) && u != null;
        public bool Take(Component point, Object who)
        {
            if (point == null || users.TryGetValue(point, out var u) && u != null && u != who) return false;
            users[point] = who;
            return true;
        }
        public void Leave(Object who) { foreach (var k in users.Where(p => p.Value == who || p.Value == null).Select(p => p.Key).ToList()) users.Remove(k); }

        /// <summary>Um ponto livre qualquer da lista (null = todos ocupados).</summary>
        public T Any<T>(IEnumerable<T> points) where T : Component
        {
            var free = points.Where(p => p != null && !Taken(p)).ToList();
            return free.Count == 0 ? null : free[Random.Range(0, free.Count)];
        }

        // ---- abrigos ----
        public int Housed => shelters.Count(s => s.Owner != null);
        public Shelter Of(StreetCat cat) => System.Array.Find(shelters, s => s.Owner == cat);

        /// <summary>Da um abrigo ao gato: o que ele ja tem, o pedido se estiver livre, ou o primeiro vago. Todos cheios: null, e ele dorme nas camas de todos.</summary>
        public Shelter House(StreetCat cat, string wanted = null)
        {
            var s = Of(cat);
            if (s != null) return s;
            s = System.Array.Find(shelters, x => x.Owner == null && x.id == wanted) ?? System.Array.Find(shelters, x => x.Owner == null);
            if (s != null) s.Owner = cat;
            return s;
        }
        public void Vacate(StreetCat cat) { var s = Of(cat); if (s != null) s.Owner = null; }

        /// <summary>Os acolhidos que esperam tutor, estejam na praca ou na caixa da Izzy.</summary>
        public static List<StreetCat> Waiting() => FindObjectsByType<StreetCat>(FindObjectsInactive.Include).Where(c => c.resident && !c.Gone).OrderBy(c => c.catName).ToList();

        const float Beds = 3.45f, Walk = 3.65f;   // ate onde vao os canteiros; a volta por fora deles

        /// <summary>
        /// Caminho entre dois pontos sem cruzar fonte nem canteiro: sai pelo vao entre dois canteiros, da a volta por fora e entra pelo vao do destino.
        /// Os vaos ficam a 22,5 graus e a cada 90. Vazio = da pra ir reto.
        /// </summary>
        public static List<Vector3> Route(Vector3 c, float inner, Vector3 from, Vector3 to)
        {
            var path = new List<Vector3>();
            Vector2 a = new(from.x - c.x, from.z - c.z), b = new(to.x - c.x, to.z - c.z), ab = b - a;
            float k = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(-Vector2.Dot(a, ab) / ab.sqrMagnitude);
            if ((a + ab * k).magnitude >= Beds) return path;
            Vector3 At(float deg, float r) => new(c.x + Mathf.Sin(deg * Mathf.Deg2Rad) * r, from.y, c.z + Mathf.Cos(deg * Mathf.Deg2Rad) * r);
            static float Yaw(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            static float Gap(float yaw) => Mathf.Round((yaw - 22.5f) / 90f) * 90f + 22.5f;
            bool aIn = a.magnitude < Beds, bIn = b.magnitude < Beds;
            float y0 = aIn ? Gap(Yaw(a)) : Yaw(a), y1 = bIn ? Gap(Yaw(b)) : Yaw(b), turn = Mathf.DeltaAngle(y0, y1);
            if (aIn && bIn && Mathf.Abs(turn) < 1f) return path;   // mesmo vao
            if (aIn) path.Add(At(y0, inner + 0.15f));
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / 30f));
            for (int i = 0; i <= n; i++) path.Add(At(y0 + turn * i / n, Walk));
            if (bIn && Mathf.Abs(Mathf.DeltaAngle(y1, Yaw(b))) > 20f) path.Add(At(y1, inner + 0.15f));
            return path;
        }

        // ---- save ----
        public void Write(SaveData d) { foreach (var b in bowls) if (b.Left > 0) d.bowls.Add(new SaveData.Bowl { id = b.id, item = b.Food.id, left = b.Left }); }
        public void Read(SaveData d) { foreach (var b in bowls) { int i = d.bowls.FindIndex(x => x.id == b.id); b.Set(i < 0 ? null : Items.Get(d.bowls[i].item), i < 0 ? 0 : d.bowls[i].left); } }
    }
}
