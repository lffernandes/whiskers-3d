using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Camera em tres quartos seguindo a Izzy (referencia de genero: Cozy Grove): baixa e perto o bastante
    // pra ver a frente das casas, das arvores e o rosto da Izzy e dos gatos, sem perder o mapa ao redor.
    // Direcao de camera: segue amortecida (independe do fps), olha um pouco pra onde a Izzy anda, respira
    // quase nada com ela parada. O que tapa a Izzy: casa com interior abre e mostra
    // os moveis; construcao fechada, arvore e moita ficam translucidas.
    public class TopDownCamera : MonoBehaviour
    {
        public Transform target;
        public float pitch = 42f;
        public float distance = 11f;      // com FOV 45: Izzy do mesmo tamanho que a 15 m com FOV 34
        public float lookHeight = 0.9f;   // mira no peito da Izzy, nao no pe
        [Header("Horizonte: no pier a camera abaixa e vira pro mar aberto (de onde sai o barco)")]
        public Bounds horizonZone = new(Vector3.one * 9999f, Vector3.zero);
        public float horizonYaw = 90f, horizonPitch = 6f, horizonDistance = 8f;   // pitch baixo: farol e ceu cabem na tela
        float k;
        /// <summary>Com quem ela conversa: enquadra as duas, acima da caixa de fala.</summary>
        [System.NonSerialized] public Transform talkingTo;
        /// <summary>Menu principal: metros que ela fica pra direita do centro, longe dos botoes.</summary>
        [System.NonSerialized] public float aside;
        Vector3 talk;
        public float smooth = 6f;
        [Header("Antecipacao: mira um pouco a frente da Izzy andando")]
        public float leadSeconds = 0.35f, leadMax = 1.2f, leadSmooth = 2.5f;
        [Header("Respiracao com a Izzy parada (quase imperceptivel)")]
        public float breathAfter = 2f, breathMeters = 0.035f, breathDegrees = 0.12f;
        [Header("Oclusao: quanto se ve atraves do que tapa a Izzy")]
        [Range(0, 1)] public float treeSee = 0.7f;
        public float treeSpeed = 4f;

        Camera cam;
        float baseFov, still, breath;
        Vector3 lead, lastTarget;

        void Start()
        {
            cam = GetComponent<Camera>();
            baseFov = cam != null ? cam.fieldOfView : 45f;
            if (target != null) lastTarget = target.position;
            CollectOccluders();
        }

        // Desligada (Ver, modo foto): volta tudo ao normal na hora, senao fica congelado assim.
        void OnDisable()
        {
            foreach (var o in occluders)
            {
                SetSee(o, 0f);
                if (o.house != null && o.house.Interior != null) o.house.Interior.Peek = false;
            }
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-5f);
            var at = target.position;
            at.y = horizonZone.center.y;
            k = Mathf.MoveTowards(k, horizonZone.Contains(at) ? 1f : 0f, dt * 0.8f);
            float e = Mathf.SmoothStep(0f, 1f, k);

            // antecipacao: velocidade da Izzy vira um deslocamento suave pra frente dela (some no pier)
            var vel = (target.position - lastTarget) / dt; vel.y = 0f;
            lastTarget = target.position;
            lead = Vector3.Lerp(lead, Vector3.ClampMagnitude(vel * leadSeconds, leadMax) * (1f - e), 1f - Mathf.Exp(-leadSmooth * dt));

            // respiracao: entra devagar depois de alguns segundos parada, sai na hora que ela anda
            still = vel.sqrMagnitude < 0.01f ? still + dt : 0f;
            breath = Mathf.MoveTowards(breath, still > breathAfter && Prefs.Now.cameraSway ? 1f : 0f, dt * (still > breathAfter ? 0.3f : 2f));
            float t = Time.time;
            var sway = new Vector3(Mathf.Sin(t * 0.5f), Mathf.Sin(t * 0.37f + 1f) * 0.7f, 0f) * breathMeters * breath;

            var rot = Quaternion.Euler(Mathf.Lerp(pitch, horizonPitch, e), Mathf.LerpAngle(0f, horizonYaw, e), Mathf.Sin(t * 0.29f) * breathDegrees * breath);
            var pair = talkingTo != null ? (talkingTo.position - target.position) * 0.5f - rot * Vector3.up * 1.7f : rot * Vector3.left * aside;
            talk = Vector3.Lerp(talk, pair, 1f - Mathf.Exp(-3f * dt));
            var goal = target.position + talk + lead + Vector3.up * lookHeight - rot * Vector3.forward * Mathf.Lerp(distance, horizonDistance, e) + rot * sway;
            float a = 1f - Mathf.Exp(-smooth * dt);   // amortecimento igual em 30 ou 144 fps
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, goal, a), Quaternion.Slerp(transform.rotation, rot, a));
            // FOV volta pro da camera com ease (ex.: saindo do modo foto)
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, a);

            UpdateOcclusion(dt);
        }

        // ---- oclusao ----------------------------------------------------------------------------------
        // Casa com interior abre (Interior.Peek) e so a parede do fundo fica translucida; construcao fechada, arvore, moita e poste ficam translucidos.
        // Chao, mar e horizonte ficam de fora pelo tamanho.
        // shortcut: lista fixa feita no Start; objeto criado depois nao entra (recolher quando houver mapa dinamico)
        sealed class Occluder { public Renderer[] rs; public HouseShell house; public float see; public Material[][] opaque, clear; }
        readonly List<Occluder> occluders = new();
        static readonly int CutAtId = Shader.PropertyToID("_CutAt"), SeeId = Shader.PropertyToID("_See");
        static readonly Dictionary<Material, Material> Clear = new();
        MaterialPropertyBlock mpb;

        void CollectOccluders()
        {
            mpb = new MaterialPropertyBlock();
            foreach (var h in FindObjectsByType<HouseShell>(FindObjectsInactive.Exclude))
                occluders.Add(new Occluder { house = h, rs = h.Interior == null ? h.Body() : null });   // aberta: as paredes do fundo, depois do Start do Interior
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var b = r.bounds;
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;   // so sombra, nao tapa nada
                if (b.size.y < 1.6f || b.size.x > 25f || b.size.z > 25f) continue;
                if (System.Array.TrueForAll(r.sharedMaterials, m => m == null || m.shader.name != "Whiskers/Toon")) continue;
                if (r.GetComponentInParent<HouseShell>() != null || r.GetComponentInParent<Izzy>() != null) continue;
                if (r.GetComponentInParent<HouseCat>() != null || r.GetComponentInParent<StreetCat>() != null) continue;
                occluders.Add(new Occluder { rs = new Renderer[] { r } });
            }
        }

        void SetSee(Occluder o, float see)
        {
            if (Mathf.Approximately(o.see, see)) return;
            o.see = see;
            float eased = see * see * (3f - 2f * see);   // a sombra fica: ela sumindo chamava mais atencao que a arvore
            o.opaque ??= System.Array.ConvertAll(o.rs, r => r != null ? r.sharedMaterials : null);   // arvore: tronco + folhas, todos somem juntos
            o.clear ??= System.Array.ConvertAll(o.opaque, ms => ms != null ? System.Array.ConvertAll(ms, ClearOf) : null);
            for (int i = 0; i < o.rs.Length; i++)
            {
                var r = o.rs[i];
                if (r == null) continue;
                r.sharedMaterials = see > 0f ? o.clear[i] : o.opaque[i];
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(SeeId, eased);
                r.SetPropertyBlock(mpb);
            }
        }

        // Profundidade da construcao inteira antes da cor: so a face mais perto da camera se mistura com o fundo.
        public Shader veilShader;   // ligado na cena: achado so pelo nome, ficaria fora do jogo gerado
        Material veil;
        void Veil(Occluder o)
        {
            if (veil == null) veil = new Material(veilShader);
            var rp = new RenderParams(veil);
            foreach (var r in o.rs)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || !r.TryGetComponent<MeshFilter>(out var mf)) continue;
                bool batch = r.isPartOfStaticBatch;   // no lote a malha ja esta em coordenadas do mundo
                int first = batch ? ((MeshRenderer)r).subMeshStartIndex : 0;
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                    Graphics.RenderMesh(rp, mf.sharedMesh, first + i, batch ? Matrix4x4.identity : r.localToWorldMatrix);
            }
        }

        static Material ClearOf(Material m)
        {
            if (m == null || m.shader.name is not ("Whiskers/Toon" or "Whiskers/Sign")) return m;
            if (Clear.TryGetValue(m, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " (translucido)", renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + (m.shader.name == "Whiskers/Sign" ? 60 : 50) };   // depois do Veil; a letra depois da placa
            t.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            t.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_ZWrite", 1f);   // com profundidade: uma folha nao aparece por tras da outra
            return Clear[m] = t;
        }

        void UpdateOcclusion(float dt)
        {
            var eye = transform.position;
            var feet = target.position;
            Shader.SetGlobalVector(CutAtId, new Vector4(feet.x, feet.y + 0.85f, feet.z, 0f));
            var ray = new Ray(eye, feet + Vector3.up * lookHeight - eye);
            float len = Vector3.Distance(eye, feet + Vector3.up * lookHeight) - 0.6f;
            foreach (var o in occluders)
            {
                bool hides;
                if (o.house != null)
                {
                    hides = o.house.Hides(eye, feet);
                    var room = o.house.Interior;
                    if (room != null) { room.Peek = hides; o.rs ??= room.BackWalls; }
                }
                else
                {
                    if (o.rs[0] == null || !o.rs[0].enabled) continue;
                    var b = o.rs[0].bounds;
                    b.Expand(new Vector3(0.6f, 0f, 0.6f));   // um pouco de folga: o corpo inteiro dela, nao so o raio
                    hides = b.IntersectRay(ray, out float d) && d < len;
                }
                SetSee(o, Mathf.MoveTowards(o.see, hides ? treeSee : 0f, treeSpeed * dt));
                if (o.house != null && o.see > 0f) Veil(o);
            }
        }
    }
}
