using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Construcao com interior aberto (mercado, pet shop, casa dos vizinhos), sem cena nova.
    // De fora a casa e solida; se ela tapa a Izzy (Peek, dito pela TopDownCamera), abre igual e mostra os moveis.
    // Izzy dentro: o telhado e as paredes entre a camera e o interior se abrem a partir dela (continuam bloqueando a passagem).
    // Qual parede some depende da posicao da camera, nao de onde fica a porta.
    // Com andar de cima (floorY > 0, casa da Izzy): embaixo, some tudo que esta acima dela; em cima, o terreo fica
    // inteiro e so abre o andar dela.
    public class Interior : MonoBehaviour
    {
        public string displayName;
        public Renderer[] roof;
        [Tooltip("Todas as paredes. Com a Izzy dentro, somem as viradas pra camera; as outras so param de fazer sombra.")]
        public Renderer[] walls;
        [Tooltip("Enfeites da fachada da porta (brilho das janelas): somem junto se a parede da porta sumir.")]
        public GameObject[] doorDecor = new GameObject[0];
        [Tooltip("Desligados com a Izzy dentro (placa em cima do telhado).")]
        public GameObject[] offInside = new GameObject[0];
        [Tooltip("Parede some se a face dela olha pra camera alem deste limite (0 = perpendicular).")]
        public float facingCamera = 0.3f;
        public Bounds area;                 // espaco interno, em coordenadas locais da construcao
        public float nearMargin = 2.2f;     // a essa distancia as luzes de dentro acendem
        [Tooltip("Aberturas por segundo: 1,6 = pouco mais de meio segundo.")]
        public float fadeSpeed = 1.6f;

        [Header("Andar de cima (floorY 0 = construcao terrea)")]
        [Tooltip("Altura local do piso de cima.")]
        public float floorY;
        [Tooltip("Tudo que pertence ao andar de cima: laje, paredes, moveis e luzes.")]
        public Transform upstairs;
        public Renderer[] upperWalls = new Renderer[0];
        [Tooltip("Moveis e enfeites do terreo.")]
        public Transform downstairs;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        readonly Dictionary<Renderer, ShadowCastingMode> casts = new();   // miudeza nunca fez sombra: volta como era
        Light[] lights;
        Transform izzy;
        MaterialPropertyBlock mpb;
        bool inside, up;

        public bool IzzyInside => inside;
        /// <summary>Izzy escondida atras: abre como se ela estivesse no terreo.</summary>
        public bool Peek { get; set; }
        /// <summary>O que sobra em pe com a casa aberta: paredes do fundo do terreo e o quadro pendurado nelas.</summary>
        public Renderer[] BackWalls => back.rs.Concat(GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Quadro"))).ToArray();
        /// <summary>Andar da Izzy: 0 terreo, 1 de cima.</summary>
        public int Floor => up ? 1 : 0;

        // Pecas que somem juntas.
        sealed class Group { public Renderer[] rs; public float fade; public bool noShadow; }
        Group top, front, back, upFront, upBack, slab;
        Renderer[] upStuff = new Renderer[0];

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>()?.transform;
            mpb = new MaterialPropertyBlock();
            Split(walls, out front, out back);
            Split(upperWalls, out upFront, out upBack);
            top = new Group { rs = roof };
            var shell = new HashSet<Renderer>(roof.Concat(walls).Concat(upperWalls));
            var rest = upstairs != null ? upstairs.GetComponentsInChildren<Renderer>(true).Where(r => !shell.Contains(r)).ToArray() : new Renderer[0];
            slab = new Group { rs = rest.Where(r => r.name.StartsWith("Laje")).ToArray() };
            upStuff = rest.Except(slab.rs).ToArray();
            foreach (var r in shell.Concat(slab.rs)) casts[r] = r.shadowCastingMode;
            // luzes internas (lampadas e abajures) so com a Izzy por perto: longe, ficam so as janelas
            lights = System.Array.FindAll(GetComponentsInChildren<Light>(true), l => l.GetComponentInParent<NightLight>() == null);
            SetLit(false);
            Hide(upStuff, floorY > 0f);
        }

        void SetLit(bool on)
        {
            foreach (var l in lights)
            {
                bool mine = floorY <= 0f || transform.InverseTransformPoint(l.transform.position).y > floorY == up;   // luz sem sombra atravessaria a laje
                if (l.enabled != (on && mine)) l.enabled = on && mine;
            }
        }

        void Update()
        {
            if (izzy == null) return;
            var p = transform.InverseTransformPoint(izzy.position + Vector3.up * 0.5f);
            // com dois andares, a casa so fecha com ela ja fora da soleira: parada na porta, nao abre e fecha
            var room = area;
            if (inside && floorY > 0f) room.Expand(new Vector3(1.2f, 0f, 1.2f));
            bool now = room.Contains(p);
            var nearArea = area;
            nearArea.Expand(new Vector3(nearMargin * 2f, 0f, nearMargin * 2f));
            bool near = !now && nearArea.Contains(p);
            if (now && !inside && !string.IsNullOrEmpty(displayName)) Ui.Banner(displayName.StartsWith("Casa") ? "home" : "storefront", displayName);
            inside = now;
            bool open = inside || Peek;

            if (floorY > 0f) TwoFloors(transform.InverseTransformPoint(izzy.position).y, near, open);
            else
            {
                Fade(top, open ? 1f : 0f);
                Fade(front, open ? 1f : 0f);
                SetLit(open || near);
            }
            Calm(back, front.fade > 0.5f);
            foreach (var g in offInside) FadeDecor(g);
            if (doorSideHidden) foreach (var g in doorDecor) FadeDecor(g);
            shownDecor = front.fade;
        }

        // ---------- dois andares ----------
        void TwoFloors(float y, bool near, bool open)
        {
            // troca no meio da escada, com folga: parada num degrau ela nao fica alternando
            up = inside && y > floorY * (up ? 0.4f : 0.6f);
            Fade(top, open ? 1f : 0f);
            Fade(upFront, open ? 1f : 0f);
            Fade(upBack, open && !up ? 1f : 0f);
            Fade(slab, open && !up ? 1f : 0f);
            Fade(front, open && !up ? 1f : 0f);
            Calm(upBack, up && upFront.fade > 0.5f);
            Hide(upStuff, !up || slab.fade > 0.5f);
            SetLit(open || near);
        }

        static void Hide(Renderer[] rs, bool off)
        {
            if (rs.Length == 0 || rs[0] == null || rs[0].forceRenderingOff == off) return;
            foreach (var r in rs) if (r != null) r.forceRenderingOff = off;
        }

        void Calm(Group g, bool on)
        {
            if (g.noShadow == on) return;
            g.noShadow = on;
            foreach (var r in g.rs) r.shadowCastingMode = on ? ShadowCastingMode.Off : casts[r];
        }

        // Placa e enfeite da fachada abrem junto com a parede: sumindo depois dela, ficavam no ar.
        float shownDecor;
        void FadeDecor(GameObject g)
        {
            if (front.fade == shownDecor) return;
            if (g.activeSelf != front.fade < 1f) g.SetActive(front.fade < 1f);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, Eased(front.fade));
                r.SetPropertyBlock(mpb);
            }
        }

        bool doorSideHidden;

        // A face externa de cada parede aponta do centro da construcao pra ela (eixo dominante no plano).
        // Somem as que olham pra camera: sao elas que tapam o interior visto de cima.
        void Split(Renderer[] all, out Group hidden, out Group kept)
        {
            var toCam = Vector3.back;   // a camera do jogo olha sempre pro norte (so vira no pier, longe das casas)
            var hide = new List<Renderer>();
            var keep = new List<Renderer>();
            foreach (var r in all)
            {
                var local = transform.InverseTransformPoint(r.bounds.center) - area.center;
                float x = local.x / area.extents.x, z = local.z / area.extents.z;
                var outward = Mathf.Abs(x) > Mathf.Abs(z) ? new Vector3(Mathf.Sign(x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(z));
                bool faces = Vector3.Dot(transform.TransformDirection(outward), toCam) > facingCamera;
                (faces ? hide : keep).Add(r);
                if (faces && outward.z < 0f) doorSideHidden = true;   // porta fica em z local negativo
            }
            hidden = new Group { rs = hide.ToArray() };
            kept = new Group { rs = keep.ToArray() };
        }

        void Fade(Group g, float goal)
        {
            if (Mathf.Approximately(g.fade, goal)) return;
            g.fade = Mathf.MoveTowards(g.fade, goal, fadeSpeed * Time.deltaTime);
            Apply(g.rs, Eased(g.fade));
        }

        // A abertura cresce a partir dela (WhiskersCut.hlsl); invisivel nem e desenhado.
        void Apply(Renderer[] rs, float f)
        {
            foreach (var r in rs)
            {
                r.forceRenderingOff = f > 0.999f;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, f);
                r.SetPropertyBlock(mpb);
                r.shadowCastingMode = f > 0.3f ? ShadowCastingMode.Off : casts[r];
            }
        }

        static float Eased(float f) => f * f * (3f - 2f * f);   // some e volta com ease nas duas pontas, nao em ritmo constante

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
