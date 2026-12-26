using UnityEngine;

namespace Whiskers
{
    // Lugar alto onde um gato cabe (banco, arranhador, caixote): de onde pular, onde cair e pra que lado ficar.
    public struct Perch
    {
        const float MinHeight = 0.21f, MaxHeight = 1.2f, Reach = 0.22f, Runup = 0.64f;
        static readonly Collider[] found = new Collider[48];

        public Vector3 start, land;
        public Quaternion facing;   // ao longo do lado comprido

        public static bool Near(Vector3 from, float radius, System.Func<Vector3, bool> allowed, out Perch best)
        {
            best = default;
            float bestDist = float.MaxValue;
            int n = Physics.OverlapSphereNonAlloc(from, radius, found, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (On(found[i], from, allowed, out var p) && Vector3.Distance(from, p.start) is var d && d < bestDist) { best = p; bestDist = d; }
            return bestDist < float.MaxValue;
        }

        public static bool On(Collider h, Vector3 from, System.Func<Vector3, bool> allowed, out Perch best)
        {
            best = default;
            if (h == null || h is CharacterController || h.name == "Canteiro" || h.name.StartsWith("Fonte")) return false;   // flor nao e poleiro, nem a agua
            var b = h.bounds;
            float height = b.max.y - from.y;
            if (height < MinHeight || height > MaxHeight || Mathf.Max(b.size.x, b.size.z) > 4f) return false;
            float bestDist = float.MaxValue;
            // primeiro o lado comprido
            var mid = new Vector3(b.center.x, b.max.y - 0.03f, b.center.z);
            int first = Half(h, mid, h.transform.right) > Half(h, mid, h.transform.forward) ? 1 : 0;
            for (int side = first; side < first + 2; side++)
            {
                var along = Quaternion.Euler(0f, h.transform.eulerAngles.y + side * 90f, 0f);
                Vector3 fwd = along * Vector3.forward, right = along * Vector3.right;
                foreach (float off in new[] { 0f, 0.08f, -0.08f })   // chega pro lado se tiver encosto
                {
                    var c = new Vector3(b.center.x, b.max.y, b.center.z) + right * off;
                    if (!Top(h, c, out float y) || !Top(h, c + fwd * Reach, out float y1) || !Top(h, c - fwd * Reach, out float y2)
                        || !Top(h, c + right * 0.1f, out _) || !Top(h, c - right * 0.1f, out _)   // muro fino nao
                        || Mathf.Abs(y1 - y) > 0.04f || Mathf.Abs(y2 - y) > 0.04f) continue;
                    c.y = y;
                    if (!CatBody.Free(c, 0.05f)) continue;   // ocupado, ou sem altura em cima
                    foreach (var dir in new[] { fwd, -fwd, right, -right })
                    {
                        // beirada desse lado, e o ponto de impulso antes dela
                        if (!h.Raycast(new Ray(c - dir * 4f + Vector3.down * 0.03f, dir), out var edge, 4f)) continue;
                        var s = edge.point - dir * Runup; s.y = from.y;
                        if (allowed != null && !allowed(s) || !CatBody.Free(s)) continue;
                        if (!Physics.Raycast(s + Vector3.up * 0.3f, Vector3.down, out var floor, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        s.y = floor.point.y;
                        float d = Vector3.Distance(from, s);
                        if (!Clear(s, c)) continue;
                        if (d > bestDist - 0.05f) continue;   // no empate fica o lado comprido, testado antes
                        bestDist = d;
                        best = new Perch { start = s, land = c, facing = along };
                    }
                    if (best.land == c) break;   // deu pra chegar aqui: nao precisa chegar pro lado
                }
            }
            return bestDist < float.MaxValue;
        }

        static float Half(Collider h, Vector3 mid, Vector3 dir) => h.Raycast(new Ray(mid + dir * 4f, -dir), out var hit, 4f) ? 4f - hit.distance : 0f;

        static bool Top(Collider h, Vector3 p, out float y)
        {
            y = 0f;
            if (!Physics.Raycast(new Vector3(p.x, p.y + 0.5f, p.z), Vector3.down, out var hit, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider != h || hit.normal.y < 0.95f) return false;
            y = hit.point.y;
            return true;
        }

        const float Gravity = 9f;

        static float Top(Vector3 from, Vector3 land) => Mathf.Max(from.y, land.y) + (land.y > from.y ? 0.16f : 0.07f);
        static float Rise(Vector3 from, Vector3 land) => Mathf.Sqrt(2f * (Top(from, land) - from.y) / Gravity);

        /// <summary>Duracao do pulo (s).</summary>
        public static float Flight(Vector3 from, Vector3 land) => Rise(from, land) + Mathf.Sqrt(2f * (Top(from, land) - land.y) / Gravity);

        /// <summary>Onde o gato esta no pulo, t segundos depois do impulso, e a velocidade vertical.</summary>
        public static Vector3 Arc(Vector3 from, Vector3 land, float t, out float vy)
        {
            float u = t / Flight(from, land), rise = Rise(from, land);
            var p = Vector3.Lerp(from, land, land.y > from.y ? Mathf.Pow(u, 1.5f) : u);   // subindo: primeiro altura, depois avanca
            vy = Gravity * (rise - t);
            p.y = Top(from, land) - Gravity / 2f * (t - rise) * (t - rise);
            return p;
        }

        // O corpo inteiro passa pela curva sem raspar em encosto, cerca ou na propria beirada.
        static bool Clear(Vector3 from, Vector3 land)
        {
            var dir = land - from; dir.y = 0f;
            var look = Quaternion.LookRotation(dir);
            float total = Flight(from, land);
            for (int i = 1; i <= 9; i++)
                if (Physics.CheckBox(Arc(from, land, total * i / 10f, out _) + Vector3.up * 0.27f, new Vector3(0.18f, 0.19f, 0.4f), look, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        /// <summary>Chao livre em volta pra descer, de preferencia pra onde o gato ja olha.</summary>
        public static bool Down(Vector3 from, Vector3 forward, System.Func<Vector3, bool> allowed, out Vector3 land)
        {
            land = from;
            for (int i = 0; i < 12; i++)
            {
                var dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f, 0f) * forward;
                foreach (float reach in new[] { 0.95f, 1.3f, 1.65f })
                {
                    var p = from + dir * reach;
                    if (!Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        || hit.point.y > from.y - 0.15f || hit.normal.y < 0.8f) continue;
                    p.y = hit.point.y;
                    if (allowed != null && !allowed(p) || !CatBody.Fits(p, dir)) continue;
                    if (!Clear(from, p)) continue;
                    land = p;
                    return true;
                }
            }
            return false;
        }
    }
}
