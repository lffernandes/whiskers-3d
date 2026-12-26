using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Pegadas de gato no chao ate o proximo ponto da missao acompanhada. So existe quando ha um caminho a pe inteiro.
    // O caminho sai da malha gravada com a cena (Atlas.ground). Todas as pegadas sao uma malha so, montada uma vez por
    // caminho; aparecer, andar junto e sumir e conta do shader. Nada e refeito por quadro.
    public class PawTrail : MonoBehaviour
    {
        const float Pace = 0.56f, Side = 0.12f, Size = 0.36f;   // m entre pegadas, afastamento da linha, tamanho
        const float Near = 0.7f, Stray = 2.4f, Arrive = 2.2f;    // comeca a frente dela; saiu do caminho; chegou
        const float Grow = 9f, Hide = 4f;                        // m/s em que aparecem; 1/s em que somem

        Izzy izzy; Tracker tracker; PhotoMode photo;
        NavMeshDataInstance ground;
        GameObject go; Mesh mesh; Material mat; MeshRenderer view;

        readonly List<Vector3> route = new(); readonly List<float> along = new();
        Atlas.Place goal;                     // destino do caminho desenhado
        float fade, front, walked, shownWalked, checkAt, retryAt;

        public enum Why { Nada, Mostrando, Chegou, SemCaminho }
        public Why State { get; private set; }
        /// <summary>O caminho a pe de agora, pro mapa desenhar (vazio = nenhum).</summary>
        public IReadOnlyList<Vector3> Route => route;
        public int Prints { get; private set; }
        public int Built { get; private set; }     // quantas vezes montou (medida)
        public bool Seen => view != null && view.enabled;

        static readonly int Walk = Shader.PropertyToID("_Walk"), Front = Shader.PropertyToID("_Front"), Ahead = Shader.PropertyToID("_Ahead"), Fade = Shader.PropertyToID("_Fade"), Day = Shader.PropertyToID("_Day");

        void Start()
        {
            izzy = GetComponent<Izzy>(); tracker = GetComponent<Tracker>(); photo = FindAnyObjectByType<PhotoMode>();
            if (Atlas.Of(gameObject.scene.name) is { ground: { } data }) ground = NavMesh.AddNavMeshData(data);
            mat = new Material(Resources.Load<Shader>("WhiskersPaws"));
            go = new GameObject("Pegadas da missao");
            mesh = new Mesh { name = "Pegadas" }; mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = go.AddComponent<MeshRenderer>(); view.sharedMaterial = mat;
            view.shadowCastingMode = ShadowCastingMode.Off; view.receiveShadows = false; view.lightProbeUsage = LightProbeUsage.Off; view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            view.enabled = false;
        }

        void OnDestroy() { ground.Remove(); if (go != null) Destroy(go); if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        /// <summary>O destino que merece trilha agora: nada quando a missao esta impedida, no barco ou com a trilha desligada.</summary>
        Atlas.Place Wanted => tracker.Step is { blocked: null } && !Ferry.Sailing ? tracker.Target : null;

        void Update()
        {
            var want = Wanted;
            if (Time.time >= checkAt)
            {
                checkAt = Time.time + 0.2f;
                Check(want);
            }
            bool on = State == Why.Mostrando && want == goal && want != null && Prefs.Now.trail > 0 && !(photo != null && photo.Active);
            fade = Prefs.Now.reduceMotion ? on ? 1f : 0f : Mathf.MoveTowards(fade, on ? 1f : 0f, Time.deltaTime * Hide);
            if (view.enabled != fade > 0f) view.enabled = fade > 0f;
            if (fade <= 0f) return;
            front = Prefs.Now.reduceMotion ? 1e5f : front + Grow * Time.deltaTime;
            shownWalked = Mathf.Lerp(shownWalked, walked, 1f - Mathf.Exp(-8f * Time.deltaTime));
            mat.SetFloat(Walk, shownWalked + Near); mat.SetFloat(Front, front); mat.SetFloat(Ahead, Prefs.Now.trail == 1 ? 4.5f : 11f);
            mat.SetFloat(Fade, fade); mat.SetFloat(Day, GameTime.Daylight);
        }

        void Check(Atlas.Place want)
        {
            if (want == null) { State = Why.Nada; goal = null; if (fade <= 0f) Clear(); return; }
            var me = transform.position;
            if (Tracker.Flat(me, want.at) < Mathf.Max(Arrive, want.radius) && Mathf.Abs(me.y - want.at.y) < 1.5f) { State = Why.Chegou; goal = want; return; }
            bool same = want == goal && State == Why.Mostrando;
            if (same && Follow(me) < Stray) return;
            if (State == Why.SemCaminho && want == goal && Time.time < retryAt) return;
            if (fade > 0f && Prints > 0 && !Prefs.Now.reduceMotion) { State = Why.Nada; return; }   // as antigas somem antes de as novas nascerem
            goal = want; retryAt = Time.time + 2f;
            State = Find(me, want) ? Why.Mostrando : Why.SemCaminho;
        }

        // Ponto do caminho mais perto dela, procurando so em volta de onde ela estava: numa curva fechada nao pula de lado.
        float Follow(Vector3 me)
        {
            float best = float.MaxValue, at = walked;
            for (int i = 1; i < route.Count; i++)
            {
                if (along[i] < walked - 3f || along[i - 1] > walked + 6f) continue;
                var ab = route[i] - route[i - 1]; float t = Mathf.Clamp01(Vector3.Dot(me - route[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                float d = Vector3.Distance(me, route[i - 1] + ab * t);
                if (d < best) { best = d; at = Mathf.Lerp(along[i - 1], along[i], t); }
            }
            walked = at;
            return best;
        }

        void Clear() { if (route.Count == 0) return; route.Clear(); along.Clear(); mesh.Clear(); Prints = 0; }

        static NavMeshPath path;   // criado no uso: como campo, o Unity recusa e o componente inteiro morre
        /// <summary>Caminho a pe inteiro entre dois pontos, ja arredondado; falso = nao existe.</summary>
        public static bool Walkable(Vector3 from, Vector3 to, List<Vector3> into)
        {
            into.Clear();
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            for (int i = 0; i < 32; i++) filter.SetAreaCost(i, i == Atlas.Street ? 1f : 2.2f);
            if (!NavMesh.SamplePosition(from, out var a, 1.2f, filter) || !NavMesh.SamplePosition(to, out var b, 1.2f, filter)) return false;
            path ??= new();
            if (!NavMesh.CalculatePath(a.position, b.position, filter, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            var c = path.corners;
            // quina vira curva curta; o corte e menor que a folga da malha ate as paredes
            for (int i = 0; i < c.Length; i++)
            {
                if (i == 0 || i == c.Length - 1) { into.Add(c[i]); continue; }
                Vector3 back = c[i - 1] - c[i], on = c[i + 1] - c[i];
                float r = Mathf.Min(0.5f, back.magnitude * 0.45f, on.magnitude * 0.45f);
                Vector3 p = c[i] + back.normalized * r, q = c[i] + on.normalized * r;
                for (int k = 0; k <= 4; k++) { float t = k / 4f; into.Add(Vector3.Lerp(Vector3.Lerp(p, c[i], t), Vector3.Lerp(c[i], q, t), t)); }
            }
            return into.Count > 1;
        }

        bool Find(Vector3 me, Atlas.Place to)
        {
            Clear();
            if (!Walkable(me, to.at, route)) { route.Clear(); return false; }
            along.Add(0f);
            for (int i = 1; i < route.Count; i++) along.Add(along[i - 1] + Vector3.Distance(route[i - 1], route[i]));
            // area de busca: as pegadas param na beira dela, a partir dali e procurar
            if (to.radius > 0f)
                for (int i = 1; i < route.Count; i++)
                    if (Tracker.Flat(route[i], to.at) < to.radius)
                    {
                        float a = Tracker.Flat(route[i - 1], to.at), b = Tracker.Flat(route[i], to.at), t = Mathf.InverseLerp(a, b, to.radius);
                        route[i] = Vector3.Lerp(route[i - 1], route[i], t); along[i] = Mathf.Lerp(along[i - 1], along[i], t);
                        route.RemoveRange(i + 1, route.Count - i - 1); along.RemoveRange(i + 1, along.Count - i - 1);
                        break;
                    }
            walked = shownWalked = 0f; front = 0f;
            Stamp();
            return true;
        }

        static readonly RaycastHit[] hits = new RaycastHit[12];
        /// <summary>Chao de verdade perto desta altura (gente, gato e gatilho nao contam).</summary>
        static bool Floor(Vector3 p, out RaycastHit floor)
        {
            floor = default; float best = 0.4f; bool any = false;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, hits, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Abs(hits[i].point.y - p.y);
                if (d >= best || hits[i].collider is CharacterController || hits[i].normal.y < 0.6f) continue;
                best = d; floor = hits[i]; any = true;
            }
            return any;
        }

        static readonly List<Vector3> verts = new(); static readonly List<Vector3> uvs = new(); static readonly List<int> tris = new();
        void Stamp()
        {
            verts.Clear(); uvs.Clear(); tris.Clear();
            float total = along[^1]; int seg = 1, n = 0;
            for (float s = Pace * 0.5f; s < total - 0.2f; s += Pace, n++)
            {
                while (seg < along.Count - 1 && along[seg] < s) seg++;
                var dir = route[seg] - route[seg - 1]; dir.y = 0f;
                if (dir.sqrMagnitude < 1e-6f) continue;
                dir.Normalize();
                var p = Vector3.Lerp(route[seg - 1], route[seg], Mathf.InverseLerp(along[seg - 1], along[seg], s)) + Vector3.Cross(Vector3.up, dir) * (n % 2 == 0 ? Side : -Side);
                if (!Floor(p, out var hit)) continue;   // sem chao firme, sem pegada
                var fwd = Vector3.ProjectOnPlane(dir, hit.normal).normalized * (Size * 0.5f); var right = Vector3.Cross(hit.normal, fwd);
                var at = hit.point + hit.normal * 0.02f; int v = verts.Count;
                verts.Add(at - right - fwd); verts.Add(at - right + fwd); verts.Add(at + right + fwd); verts.Add(at + right - fwd);
                uvs.Add(new(-1f, -1f, s)); uvs.Add(new(-1f, 1f, s)); uvs.Add(new(1f, 1f, s)); uvs.Add(new(1f, -1f, s));
                tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
            }
            Prints = verts.Count / 4; Built++;
            mesh.Clear(); mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
        }
    }
}
