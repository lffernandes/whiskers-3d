using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Construcao com interior aberto (mercado, pet shop, casa dos vizinhos), sem cena nova.
    // Izzy passando ao lado: o telhado fica meio transparente. Izzy dentro: o telhado e as paredes entre a
    // camera e o interior ficam invisiveis (continuam bloqueando a passagem). Qual parede some depende da
    // posicao da camera, nao de onde fica a porta.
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

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Dictionary<Material, Material> Transparent = new();
        readonly Dictionary<Renderer, Material> opaque = new();
        Renderer[] front = new Renderer[0];
        Renderer[] noShadowInside = new Renderer[0];
        Light[] lights;
        bool lit = true;
        Transform izzy;
        MaterialPropertyBlock mpb;
        float roofFade, frontFade, labelUntil;
        bool inside;

        public bool IzzyInside => inside;

        void Start()
        {
            izzy = FindAnyObjectByType<Izzy>()?.transform;
            mpb = new MaterialPropertyBlock();
            foreach (var r in roof) opaque[r] = r.sharedMaterial;
            PickWallsFacingCamera();
            foreach (var r in front) opaque[r] = r.sharedMaterial;
            // luzes internas (lampadas e abajures) so com a Izzy por perto: longe, ficam so as janelas
            lights = System.Array.FindAll(GetComponentsInChildren<Light>(true), l => l.GetComponentInParent<NightLight>() == null);
            SetLit(false);
        }

        void SetLit(bool on)
        {
            if (lit == on) return;
            lit = on;
            foreach (var l in lights) l.enabled = on;
        }

        void Update()
        {
            if (izzy == null) return;
            var p = transform.InverseTransformPoint(izzy.position + Vector3.up * 0.5f);
            bool now = area.Contains(p);
            var nearArea = area;
            nearArea.Expand(new Vector3(nearMargin * 2f, 0f, nearMargin * 2f));
            bool near = !now && nearArea.Contains(p);
            if (now && !inside) labelUntil = Time.time + 3.5f;
            inside = now;
            SetLit(inside || near);

            float step = fadeSpeed * Time.deltaTime;
            float roofGoal = inside ? 1f : near ? nearFade : 0f;
            float frontGoal = inside ? 1f : 0f;
            if (!Mathf.Approximately(roofFade, roofGoal)) Apply(roof, roofFade = Mathf.MoveTowards(roofFade, roofGoal, step));
            if (!Mathf.Approximately(frontFade, frontGoal))
            {
                Apply(front, frontFade = Mathf.MoveTowards(frontFade, frontGoal, step));
                foreach (var r in noShadowInside)
                    r.shadowCastingMode = frontFade > 0.5f ? ShadowCastingMode.Off : ShadowCastingMode.On;
                foreach (var g in offInside) g.SetActive(frontFade < 0.5f);
                if (doorSideHidden) foreach (var g in doorDecor) g.SetActive(frontFade < 0.5f);
            }
        }

        bool doorSideHidden;

        // A face externa de cada parede aponta do centro da construcao pra ela (eixo dominante no plano).
        // Somem as que olham pra camera: sao elas que tapam o interior visto de cima.
        void PickWallsFacingCamera()
        {
            var cam = Camera.main;
            var toCam = cam != null ? -cam.transform.forward : Vector3.back;
            toCam.y = 0f;
            toCam.Normalize();
            var hide = new List<Renderer>();
            var keep = new List<Renderer>();
            foreach (var r in walls)
            {
                var local = transform.InverseTransformPoint(r.bounds.center);
                var outward = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? new Vector3(Mathf.Sign(local.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(local.z));
                bool faces = Vector3.Dot(transform.TransformDirection(outward), toCam) > facingCamera;
                (faces ? hide : keep).Add(r);
                if (faces && outward.z < 0f) doorSideHidden = true;   // porta fica em z local negativo
            }
            front = hide.ToArray();
            noShadowInside = keep.ToArray();
        }

        // Opaco quando inteiro (sombra, profundidade, contorno); copia transparente enquanto some.
        void Apply(Renderer[] rs, float f)
        {
            foreach (var r in rs)
            {
                var mat = opaque[r];
                r.sharedMaterial = f > 0.001f ? TransparentOf(mat) : mat;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, f);
                r.SetPropertyBlock(mpb);
                r.shadowCastingMode = f > 0.3f ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
        }

        static Material TransparentOf(Material m)
        {
            if (Transparent.TryGetValue(m, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " (transparente)", renderQueue = (int)RenderQueue.Transparent };
            t.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            t.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_ZWrite", 0f);
            return Transparent[m] = t;
        }

        void OnGUI()
        {
            if (Time.time > labelUntil || string.IsNullOrEmpty(displayName)) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width / 2f - 130f, 60f, 260f, 44f), displayName, style);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
