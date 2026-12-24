using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Camera em tres quartos seguindo a Izzy (referencia de genero: Cozy Grove): baixa e perto o bastante
    // pra ver a frente das casas, das arvores e o rosto da Izzy e dos gatos, sem perder o mapa ao redor.
    // Direcao de camera: segue amortecida (independe do fps), olha um pouco pra onde a Izzy anda, respira
    // quase nada com ela parada e abre um recorte redondo no que fica entre a camera e ela.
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
        [Header("Oclusao: recorte em volta da Izzy na casa ou arvore que a tapa")]
        public float cutRadius = 2.3f;
        public float cutSpeed = 4.5f;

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

        // Desligada (Ver, modo foto): fecha na hora o recorte, senao fica congelado assim.
        void OnDisable() { foreach (var o in occluders) SetCut(o, 0f); }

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
        // Construcao (HouseShell) abre inteira, com moveis e enfeites; arvore abre sozinha. Poste e haste fina nao
        // tapam nada, e chao, mar e horizonte ficam de fora pelo tamanho.
        // shortcut: lista fixa feita no Start; objeto criado depois nao entra (recolher quando houver mapa dinamico)
        sealed class Occluder { public Renderer[] rs; public HouseShell house; public float cut; }
        readonly List<Occluder> occluders = new();
        static readonly int CutId = Shader.PropertyToID("_Cut"), CutAtId = Shader.PropertyToID("_CutAt");
        MaterialPropertyBlock mpb;

        void CollectOccluders()
        {
            mpb = new MaterialPropertyBlock();
            foreach (var h in FindObjectsByType<HouseShell>(FindObjectsInactive.Exclude))
                occluders.Add(new Occluder { house = h, rs = System.Array.FindAll(h.GetComponentsInChildren<Renderer>(true), r => r is not ParticleSystemRenderer) });
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var b = r.bounds;
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;   // so sombra, nao tapa nada
                if (b.size.y < 1.6f || b.size.x > 25f || b.size.z > 25f || Mathf.Max(b.size.x, b.size.z) < 0.8f) continue;
                if (System.Array.TrueForAll(r.sharedMaterials, m => m == null || m.shader.name != "Whiskers/Toon")) continue;
                if (r.GetComponentInParent<HouseShell>() != null || r.GetComponentInParent<Izzy>() != null) continue;
                if (r.GetComponentInParent<HouseCat>() != null || r.GetComponentInParent<StreetCat>() != null) continue;
                occluders.Add(new Occluder { rs = new Renderer[] { r } });
            }
        }

        void SetCut(Occluder o, float cut)
        {
            if (Mathf.Approximately(o.cut, cut)) return;
            o.cut = cut;
            foreach (var r in o.rs)
            {
                if (r == null) continue;   // saindo do Play a cena some antes
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(CutId, cut * cut * (3f - 2f * cut));
                r.SetPropertyBlock(mpb);
            }
        }

        void UpdateOcclusion(float dt)
        {
            var eye = transform.position;
            var feet = target.position;
            Shader.SetGlobalVector(CutAtId, new Vector4(feet.x, feet.y + 0.85f, feet.z, cutRadius));
            var ray = new Ray(eye, feet + Vector3.up * lookHeight - eye);
            float len = Vector3.Distance(eye, feet + Vector3.up * lookHeight) - 0.6f;
            foreach (var o in occluders)
            {
                bool hides;
                if (o.house != null) hides = o.house.Hides(eye, feet);
                else
                {
                    if (o.rs[0] == null || !o.rs[0].enabled) continue;
                    var b = o.rs[0].bounds;
                    b.Expand(new Vector3(0.6f, 0f, 0.6f));   // um pouco de folga: o corpo inteiro dela, nao so o raio
                    hides = b.IntersectRay(ray, out float d) && d < len;
                }
                SetCut(o, Mathf.MoveTowards(o.cut, hides ? 1f : 0f, cutSpeed * dt));
            }
        }
    }
}
