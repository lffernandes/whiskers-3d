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
        [Header("Direcao: chega mais perto de um gato de rua e mais ainda no gesto (carinho, caixa, cuidado)")]
        public float catDistance = 8.5f, gestureDistance = 7f;
        public float zoomTime = 0.42f;    // resposta do SmoothDamp: assenta em cerca de 1,2 s
        /// <summary>Cena conduzida (entrega): distancia e quem enquadrar junto com a Izzy. Zero = sem cena.</summary>
        [System.NonSerialized] public float sceneDistance;
        [System.NonSerialized] public Transform sceneWith;
        Interactions acts; Transform nearCat;
        float zoomed, zoomVel;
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
            if (target != null) { lastTarget = target.position; acts = target.GetComponent<Interactions>(); }
            zoomed = 0f;
            CollectOccluders();
        }

        float calm; bool jump;
        /// <summary>Volta devagar de onde estiver (fim da viagem de barco).</summary>
        public void Settle() => calm = 1f;
        /// <summary>Ja aparece no lugar certo.</summary>
        public void Jump() { jump = true; lead = talk = Vector3.zero; k = -1f; zoomed = zoomVel = 0f; }
        void OnEnable() { if (target != null) lastTarget = target.position; }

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
            k = jump ? (horizonZone.Contains(at) ? 1f : 0f) : Mathf.MoveTowards(k, horizonZone.Contains(at) ? 1f : 0f, dt * 0.8f);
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
            var with = sceneWith != null ? sceneWith : Gesture;
            var pair = talkingTo != null ? (talkingTo.position - target.position) * 0.5f - rot * Vector3.up * 1.7f
                : with != null ? Vector3.ClampMagnitude(with.position - target.position, 3f) * 0.5f : rot * Vector3.left * aside;
            zoomed = Mathf.SmoothDamp(zoomed, Closer(), ref zoomVel, zoomTime, Mathf.Infinity, dt);
            talk = Vector3.Lerp(talk, pair, 1f - Mathf.Exp(-3f * dt));
            var goal = target.position + talk + lead + Vector3.up * lookHeight - rot * Vector3.forward * Mathf.Lerp(distance - zoomed, horizonDistance, e) + rot * sway;
            calm = Mathf.MoveTowards(calm, 0f, dt / 2.5f);
            float a = jump ? 1f : 1f - Mathf.Exp(-Mathf.Lerp(smooth, 0.9f, calm) * dt);
            jump = false;   // amortecimento igual em 30 ou 144 fps
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, goal, a), Quaternion.Slerp(transform.rotation, rot, a));
            // FOV volta pro da camera com ease (ex.: saindo do modo foto)
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, a);

            UpdateOcclusion(dt);
        }

        /// <summary>Quem a cena mostra agora: conversa, entrega ou gesto com um gato (nulo = jogo normal, tudo nitido).</summary>
        public Transform Subject => talkingTo != null ? talkingTo : sceneWith != null ? sceneWith : Gesture;

        /// <summary>O gato do gesto em andamento (nulo = nenhum).</summary>
        Transform Gesture => acts != null && acts.Running && acts.Cat != null ? acts.Cat.transform : null;

        // Quantos metros a camera chega mais perto. Solta so a 4 m do gato, senao iria e voltaria na beira do alcance.
        float Closer()
        {
            if (Prefs.Now.reduceMotion || talkingTo != null) return 0f;
            if (sceneDistance > 0f) return distance - sceneDistance;
            if (Gesture != null) return distance - gestureDistance;
            var pick = InteractionWheel.Target;
            if (pick != null && pick.Street != null) nearCat = pick.transform;
            else if (nearCat != null && (!nearCat.gameObject.activeInHierarchy || CatPartner.InCarrier != null || (nearCat.position - target.position).sqrMagnitude > 16f)) nearCat = null;
            return nearCat != null ? distance - catDistance : 0f;
        }

        // ---- oclusao ----------------------------------------------------------------------------------
        // Casa com interior abre (Interior.Peek) e so a parede do fundo fica translucida; construcao fechada, arvore, moita e poste ficam translucidos.
        // Chao, mar e horizonte ficam de fora pelo tamanho.
        // shortcut: lista fixa feita no Start; objeto criado depois nao entra (recolher quando houver mapa dinamico)
        sealed class Occluder { public Renderer r; public Renderer[] whole; public HouseShell house; public SeeThrough group; public float see; }
        readonly List<Occluder> occluders = new();
        public Shader veilShader;   // ligado na cena: achado so pelo nome, ficaria fora do jogo gerado

        void CollectOccluders()
        {
            SeeThrough.VeilShader = veilShader;
            foreach (var h in FindObjectsByType<HouseShell>(FindObjectsInactive.Exclude))
                occluders.Add(new Occluder { house = h, group = h.Interior == null ? new SeeThrough(h.Body()) : null });   // aberta: as paredes do fundo, depois do Start do Interior
            foreach (var w in FindObjectsByType<FadesWhole>(FindObjectsSortMode.None)) { var all = w.GetComponentsInChildren<Renderer>(); occluders.Add(new Occluder { whole = all, group = new SeeThrough(all) }); }
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var b = r.bounds;
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;   // so sombra, nao tapa nada
                if (b.size.y < 1.6f || b.size.x > 25f || b.size.z > 25f) continue;
                if (System.Array.TrueForAll(r.sharedMaterials, m => m == null || m.shader.name != "Whiskers/Toon")) continue;
                if (r.GetComponentInParent<FadesWhole>() != null || r.GetComponentInParent<HouseShell>() != null || r.GetComponentInParent<Izzy>() != null) continue;
                if (r.GetComponentInParent<Ferry>() != null) continue;   // casco translucido mostrava a agua dentro do barco
                if (r.GetComponentInParent<HouseCat>() != null || r.GetComponentInParent<StreetCat>() != null) continue;
                occluders.Add(new Occluder { r = r, group = new SeeThrough(new Renderer[] { r }) });
            }
        }

        // A sombra fica: ela sumindo chamava mais atencao que a arvore.
        static void SetSee(Occluder o, float see)
        {
            o.see = see;
            o.group?.Set(Ease.InOut(see));
        }

        static bool Crosses(Renderer r, Ray ray, float len)
        {
            var b = r.bounds;
            b.Expand(new Vector3(0.6f, 0f, 0.6f));   // um pouco de folga: o corpo inteiro dela, nao so o raio
            return b.IntersectRay(ray, out float d) && d < len;
        }

        void UpdateOcclusion(float dt)
        {
            var eye = transform.position;
            var feet = target.position;
            var ray = new Ray(eye, feet + Vector3.up * lookHeight - eye);
            float len = Vector3.Distance(eye, feet + Vector3.up * lookHeight) - 0.6f;
            foreach (var o in occluders)
            {
                bool hides;
                if (o.house != null)
                {
                    hides = o.house.Hides(eye, feet);
                    var room = o.house.Interior;
                    if (room != null) { room.Peek = hides; o.group ??= new SeeThrough(room.BackWalls, true); }
                }
                else if (o.whole != null)
                {
                    hides = false;
                    foreach (float up in new[] { 0.35f, 0.95f, 1.55f })   // perna, peito, cabeca: a tabua pode tapar so o rosto
                    {
                        var to = feet + Vector3.up * up - eye;
                        foreach (var r in o.whole) hides |= r != null && Crosses(r, new Ray(eye, to), to.magnitude - 0.3f);
                    }
                }
                else
                {
                    if (o.r == null || !o.r.enabled) continue;
                    hides = Crosses(o.r, ray, len);
                }
                SetSee(o, Mathf.MoveTowards(o.see, hides ? treeSee : 0f, dt * (o.house != null && o.house.Interior != null ? o.house.Interior.fadeSpeed * treeSee : treeSpeed)));   // parede do fundo no compasso do telhado
            }
        }
    }
}
