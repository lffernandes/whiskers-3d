using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Construcao com interior aberto (mercado, pet shop, casa dos vizinhos), sem cena nova.
    // Izzy passando ao lado: o telhado fica meio transparente. Izzy dentro: o telhado e as paredes entre a
    // camera e o interior ficam invisiveis (continuam bloqueando a passagem). Qual parede some depende da
    // posicao da camera, nao de onde fica a porta.
    // Com andar de cima (floorY > 0, casa da Izzy): embaixo, some tudo que esta acima dela; em cima, o terreo fica
    // inteiro e so abre o andar dela. Atras da casa, so o que estiver entre ela e a camera fica translucido.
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
        public float nearMargin = 2.2f;     // ao lado da construcao a essa distancia, o telhado fica translucido
        [Range(0, 1)] public float nearFade = 0.55f;
        public float fadeSpeed = 3f;

        [Header("Andar de cima (floorY 0 = construcao terrea)")]
        [Tooltip("Altura local do piso de cima.")]
        public float floorY;
        [Tooltip("Tudo que pertence ao andar de cima: laje, paredes, moveis e luzes.")]
        public Transform upstairs;
        public Renderer[] upperWalls = new Renderer[0];
        [Tooltip("Moveis e enfeites do terreo.")]
        public Transform downstairs;
        [Tooltip("Altura da cumeeira (local): ate onde a casa tapa a vista de quem esta atras.")]
        public float ridgeY;
        [Range(0, 1)] public float behindFade = 0.8f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Dictionary<Material, Material> Transparent = new();
        readonly Dictionary<Renderer, Material> opaque = new();
        readonly Dictionary<Renderer, ShadowCastingMode> casts = new();   // miudeza nunca fez sombra: volta como era
        Light[] lights;
        Transform izzy;
        Camera cam;
        MaterialPropertyBlock mpb;
        bool inside, up;

        public bool IzzyInside => inside;
        /// <summary>Andar da Izzy: 0 terreo, 1 de cima.</summary>
        public int Floor => up ? 1 : 0;

        // Pecas que somem juntas.
        sealed class Group { public Renderer[] rs; public float fade; public bool noShadow; }
        Group top, front, back, upFront, upBack, slab;
        Renderer[] upStuff = new Renderer[0], downStuff = new Renderer[0];

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>()?.transform;
            cam = Camera.main;
            mpb = new MaterialPropertyBlock();
            Split(walls, out front, out back);
            Split(upperWalls, out upFront, out upBack);
            top = new Group { rs = roof };
            var shell = new HashSet<Renderer>(roof.Concat(walls).Concat(upperWalls));
            var rest = upstairs != null ? upstairs.GetComponentsInChildren<Renderer>(true).Where(r => !shell.Contains(r)).ToArray() : new Renderer[0];
            slab = new Group { rs = rest.Where(r => r.name.StartsWith("Laje")).ToArray() };
            upStuff = rest.Except(slab.rs).ToArray();
            if (downstairs != null) downStuff = downstairs.GetComponentsInChildren<Renderer>(true);
            foreach (var r in shell.Concat(slab.rs)) { opaque[r] = r.sharedMaterial; casts[r] = r.shadowCastingMode; }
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

            if (floorY > 0f) TwoFloors(transform.InverseTransformPoint(izzy.position).y, near);
            else
            {
                Fade(top, inside ? 1f : near ? nearFade : 0f);
                Fade(front, inside ? 1f : 0f);
                SetLit(inside || near);
            }
            Calm(back, front.fade > 0.5f);
            foreach (var g in offInside) if (g.activeSelf != front.fade < 0.5f) g.SetActive(front.fade < 0.5f);
            if (doorSideHidden) foreach (var g in doorDecor) if (g.activeSelf != front.fade < 0.5f) g.SetActive(front.fade < 0.5f);
        }

        // ---------- dois andares ----------
        bool ghost;   // ela atras da casa
        int veil;     // o que esta na frente dela: 0 nada, 1 telhado e quarto, 2 tambem a parede e a laje
        void TwoFloors(float y, bool near)
        {
            // troca no meio da escada, com folga: parada num degrau ela nao fica alternando
            up = inside && y > floorY * (up ? 0.4f : 0.6f);
            veil = inside ? 0 : Behind();
            ghost = veil > 0;
            float high = ghost ? behindFade : 0f, low = veil > 1 ? behindFade : 0f;
            Fade(top, inside ? 1f : high);
            Fade(upFront, inside ? 1f : high);
            Fade(upBack, inside && !up ? 1f : high);
            Fade(slab, inside && !up || veil > 1 ? 1f : 0f);
            Fade(front, inside && !up ? 1f : 0f);   // de fora, a parede da frente nunca esta entre ela e a camera
            Fade(back, low);
            Calm(upBack, up && upFront.fade > 0.5f);
            Hide(upStuff, !up || slab.fade > 0.5f);
            Hide(downStuff, veil > 1 && back.fade > 0.3f);
            SetLit(inside || near && !ghost);
        }

        // Ate onde a casa entra no caminho da camera ate ela. Folga maior depois de sumir, pra nao alternar na beirada.
        int Behind()
        {
            if (cam == null) return 0;
            var chest = transform.InverseTransformPoint(izzy.position + Vector3.up * 0.4f);
            var ray = new Ray(chest, transform.InverseTransformPoint(cam.transform.position) - chest);
            // do lado da casa que olha pra camera (porta, parede do sul) nada tapa a vista, nem encostada na parede
            if (chest.z < area.min.z && ray.direction.z <= 0f || chest.x < area.min.x && ray.direction.x <= 0f) return 0;
            bool Cut(float y0, float y1, float width, float margin) =>
                new Bounds(new Vector3(area.center.x, (y0 + y1) / 2f, area.center.z), new Vector3(area.size.x * width + 0.6f + margin, y1 - y0, area.size.z + 0.6f + margin)).IntersectRay(ray);
            float eave = floorY + (ridgeY - floorY) * 0.45f;
            if (Cut(0f, floorY, 1f, veil > 1 ? 0.6f : 0.1f)) return 2;
            return Cut(floorY, eave, 1f, veil > 0 ? 0.6f : 0.1f) || Cut(eave, ridgeY, 0.5f, veil > 0 ? 0.6f : 0.1f) ? 1 : 0;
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

        bool doorSideHidden;

        // A face externa de cada parede aponta do centro da construcao pra ela (eixo dominante no plano).
        // Somem as que olham pra camera: sao elas que tapam o interior visto de cima.
        void Split(Renderer[] all, out Group hidden, out Group kept)
        {
            var toCam = cam != null ? -cam.transform.forward : Vector3.back;
            toCam.y = 0f;
            toCam.Normalize();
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

        // Opaco quando inteiro (sombra, profundidade, contorno); copia transparente enquanto some; invisivel nem e desenhado.
        void Apply(Renderer[] rs, float f)
        {
            foreach (var r in rs)
            {
                var mat = opaque[r];
                // o forro some inteiro: por tras de um telhado translucido ele so somaria neblina na frente dela
                r.forceRenderingOff = f > (!mat.HasProperty(FadeId) || r.name == "Forro" && ghost ? 0.4f : 0.999f);
                if (!mat.HasProperty(FadeId)) continue;
                r.sharedMaterial = f > 0.001f ? TransparentOf(mat) : mat;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, f);
                r.SetPropertyBlock(mpb);
                r.shadowCastingMode = f > 0.3f && !ghost ? ShadowCastingMode.Off : casts[r];
            }
        }

        static float Eased(float f) => f * f * (3f - 2f * f);   // some e volta com ease nas duas pontas, nao em ritmo constante

        internal static Material TransparentOf(Material m)
        {
            if (Transparent.TryGetValue(m, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " (transparente)" };
            See(t);
            return Transparent[m] = t;
        }

        static void See(Material t)
        {
            t.renderQueue = (int)RenderQueue.Transparent;
            t.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            t.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_ZWrite", 1f);   // sem profundidade, o telhado meio transparente aparecia por tras das paredes
        }

        /// <summary>O material mudou de cor ou textura (Decor): a copia transparente acompanha.</summary>
        internal static void Repaint(Material m)
        {
            if (!Transparent.TryGetValue(m, out var t) || t == null) return;
            t.CopyPropertiesFromMaterial(m);
            See(t);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
