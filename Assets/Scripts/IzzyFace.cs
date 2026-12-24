using System;
using UnityEngine;

namespace Whiskers
{
    public enum Mood { Neutra, Feliz, Acolhedora, Curiosa, Surpresa, Preocupada, Triste, Medo, Concentrada }

    // Rosto da Izzy (Art/izzy_v4_build.py): mistura as shape keys de cada expressao, pisca, fala e move os olhos.
    // O humor vem de quem conduz a cena (Show); sem ninguem mandando, ela reage ao gato mais perto.
    [DefaultExecutionOrder(620)]   // depois das maos, que inclinam a cabeca
    public class IzzyFace : MonoBehaviour
    {
        static readonly string[] Shapes = { "Piscar_L", "Piscar_R", "OlhosFelizes", "Semicerrar", "OlhosAbertos", "OlhosTristes", "SobrCima", "SobrTriste", "SobrFranzir", "SobrUma",
                                            "BochechaCima", "BocaSorriso", "BocaRiso", "BocaTriste", "BocaAberta", "BocaFala", "BocaApertada" };
        const int Fala = 15;

        // Sutis de proposito: nenhuma chega ao limite das chaves, pra continuar sendo a mesma pessoa.
        static (string, float)[] Recipe(Mood m) => m switch
        {
            Mood.Feliz => new[] { ("OlhosFelizes", 1f), ("BocaRiso", 0.85f), ("SobrCima", 0.35f), ("BochechaCima", 1f) },
            Mood.Acolhedora => new[] { ("BocaSorriso", 0.9f), ("Semicerrar", 0.22f), ("SobrCima", 0.15f), ("BochechaCima", 0.6f) },
            Mood.Curiosa => new[] { ("SobrUma", 0.9f), ("OlhosAbertos", 0.4f), ("BocaSorriso", 0.25f) },
            Mood.Surpresa => new[] { ("OlhosAbertos", 0.9f), ("SobrCima", 0.9f), ("BocaAberta", 0.85f) },
            Mood.Preocupada => new[] { ("SobrTriste", 0.75f), ("BocaApertada", 0.8f), ("OlhosAbertos", 0.15f) },
            Mood.Triste => new[] { ("SobrTriste", 0.9f), ("OlhosTristes", 0.9f), ("BocaTriste", 0.9f) },
            Mood.Medo => new[] { ("SobrTriste", 1f), ("SobrCima", 0.35f), ("OlhosAbertos", 0.75f), ("BocaTriste", 0.6f), ("BocaFala", 0.35f) },
            Mood.Concentrada => new[] { ("SobrFranzir", 0.7f), ("Semicerrar", 0.6f), ("BocaApertada", 0.7f) },
            _ => Array.Empty<(string, float)>(),
        };

        public Mood Current { get; private set; }
        /// <summary>Pra onde os olhos vao (o alvo das maos tem prioridade). Nulo = olha solto.</summary>
        public Vector3? Interest { get; private set; }

        /// <summary>Alvo do olhar de quem nao e a Izzy (o morador no computador).</summary>
        public Vector3? Watch;

        Animator anim;
        Izzy izzy;
        IzzyHands hands;
        SkinnedMeshRenderer[] skins;
        int[,] index;                       // [malha, chave]
        readonly float[] now = new float[Shapes.Length], goal = new float[Shapes.Length], sent = new float[Shapes.Length];
        Transform head;
        readonly Transform[] eyes = new Transform[2];
        readonly Quaternion[] rest = new Quaternion[2];
        Vector3 fwd, up;                    // frente e cima da cabeca, no espaco dela
        float moodUntil, nextBlink, blink = 1f, talkUntil, nextGlance, nextScan;
        Vector2 look, glance;
        CatPartner near;

        void Start()
        {
            anim = GetComponent<Animator>();
            izzy = GetComponentInParent<Izzy>();
            hands = GetComponent<IzzyHands>();
            skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            index = new int[skins.Length, Shapes.Length];
            for (int s = 0; s < skins.Length; s++)
                for (int k = 0; k < Shapes.Length; k++) index[s, k] = Find(skins[s].sharedMesh, Shapes[k]);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) { enabled = false; return; }
            for (int i = 0; i < 2; i++) { eyes[i] = head.Find(i == 0 ? "Face_Olho.L" : "Face_Olho.R"); if (eyes[i] == null) { enabled = false; return; } rest[i] = eyes[i].localRotation; }
            // frente da cabeca pelos olhos: nao depende da pose do momento
            fwd = ((eyes[0].localRotation * Vector3.up + eyes[1].localRotation * Vector3.up) / 2f).normalized;   // eixo do osso (Blender) = Y
            var across = (eyes[1].localPosition + eyes[1].localRotation * Vector3.up * 0.1f) - (eyes[0].localPosition + eyes[0].localRotation * Vector3.up * 0.1f);
            up = Vector3.Cross(fwd, across).normalized;
            nextBlink = Time.time + 1.5f;
        }

        // O FBX pode trazer o nome com o da malha na frente ("Izzy_LOD0.Piscar_L").
        static int Find(Mesh m, string shape)
        {
            for (int i = 0; i < m.blendShapeCount; i++) { var n = m.GetBlendShapeName(i); if (n == shape || n.EndsWith("." + shape)) return i; }
            return -1;
        }

        /// <summary>Expressao por um tempo (0 = ate a proxima).</summary>
        public void Show(Mood m, float seconds = 0f) { moodUntil = seconds > 0f ? Time.time + seconds : float.MaxValue; Set(m); }
        /// <summary>Devolve o rosto pro automatico.</summary>
        public void Free() => moodUntil = 0f;
        /// <summary>Olhos fechados ate segunda ordem.</summary>
        public bool Sleeping { get; set; }
        public void Talk(float seconds) => talkUntil = Time.time + seconds;

        void Set(Mood m)
        {
            if (m == Current) return;
            Current = m;
            Array.Clear(goal, 0, goal.Length);
            foreach (var (n, w) in Recipe(m)) goal[Array.IndexOf(Shapes, n)] = w;
        }

        void Update()
        {
            if (izzy != null && Time.time >= nextScan) { nextScan = Time.time + 0.25f; Scan(); }
            if (Time.time >= moodUntil) Set(Mind());
        }

        void Scan()
        {
            near = null;
            float best = 3.6f;
            bool fright = false;
            foreach (var c in FindObjectsByType<CatPartner>())
            {
                fright |= c.Scared && Vector3.Distance(c.transform.position, izzy.transform.position) < 5f;
                if (c.Boxed) continue;
                var d = c.transform.position - izzy.transform.position;
                if (d.magnitude < best && Vector3.Angle(izzy.transform.forward, d) < 80f) { best = d.magnitude; near = c; }
            }
            if (fright && !startled && !izzy.Acting) Show(Mood.Surpresa, 0.9f);   // o gato se assustou: ela tambem, por um instante
            startled = fright;
        }

        bool startled;

        Mood Mind()
        {
            if (near == null) return Mood.Neutra;
            var s = near.Street;
            if (s != null && (near.Scared || s.injury > Injury.Nenhum || s.sick)) return Mood.Preocupada;
            return near.Trusts(70f) ? Mood.Acolhedora : Mood.Curiosa;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Interest = near != null ? near.Body.Crown : Watch;

            if (Time.time >= nextBlink) { blink = 0f; nextBlink = Time.time + (UnityEngine.Random.value < 0.15f ? 0.32f : UnityEngine.Random.Range(2.4f, 5.6f)); }
            blink = Mathf.Min(1f, blink + dt / 0.17f);
            float lid = blink < 0.35f ? blink / 0.35f : 1f - (blink - 0.35f) / 0.65f;   // fecha rapido, abre devagar
            float ease = 1f - Mathf.Exp(-11f * dt);
            float quiet = 1f - Mathf.Max(now[2], now[4]);                                                   // fechado de rir ou arregalado de susto nao pisca
            bool talk = Time.time < talkUntil;
            for (int k = 0; k < Shapes.Length; k++)
            {
                now[k] = Mathf.Lerp(now[k], goal[k], ease);
                float v = now[k];
                if (k < 2) v = Sleeping ? now[k] = Mathf.MoveTowards(sent[k] / 100f, 1f, dt * 2.5f) : lid * quiet;
                else if (k == 3 || k == 5) v *= 1f - lid;                                 // meia palpebra e piscada somadas passariam do olho
                else if (talk && k >= 11) v = k == Fala ? 0.25f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 9f) * Mathf.Sin(Time.time * 5.3f + 1f)) : v * 0.35f;
                v *= 100f;
                if (Mathf.Abs(v - sent[k]) < 0.4f && !(v == 0f && sent[k] != 0f)) continue;
                sent[k] = v;
                for (int s = 0; s < skins.Length; s++) if (index[s, k] >= 0) skins[s].SetBlendShapeWeight(index[s, k], v);
            }

            // olhos: deslizam na superficie do rosto (o osso gira no centro da cabeca)
            var to = hands != null ? hands.Gaze ?? Interest : Interest;
            Vector2 want;
            if (to is { } p)
            {
                var d = head.InverseTransformPoint(p).normalized;
                var right = Vector3.Cross(up, fwd);
                want = new Vector2(Mathf.Atan2(Vector3.Dot(d, right), Mathf.Max(0.1f, Vector3.Dot(d, fwd))), Mathf.Atan2(Vector3.Dot(d, up), Mathf.Max(0.1f, Vector3.Dot(d, fwd)))) * Mathf.Rad2Deg / 38f;
            }
            else
            {
                if (Time.time >= nextGlance) { nextGlance = Time.time + UnityEngine.Random.Range(1.2f, 3.6f); glance = UnityEngine.Random.value < 0.45f ? Vector2.zero : new Vector2(UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(-0.35f, 0.3f)); }
                want = glance;
            }
            look = Vector2.Lerp(look, Vector2.ClampMagnitude(want, 1f), 1f - Mathf.Exp(-22f * dt));   // olho e rapido: chega antes da cabeca
            var turn = Quaternion.AngleAxis(look.x * 3.8f, up) * Quaternion.AngleAxis(-look.y * 2.6f, Vector3.Cross(up, fwd));
            for (int i = 0; i < 2; i++) eyes[i].localRotation = turn * rest[i];
        }
    }
}
