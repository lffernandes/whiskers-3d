using UnityEngine;

namespace Whiskers
{
    // Corpo fisico do gato: pisa na superficie de verdade (calcada, degrau, caminha, ladeira), nao atravessa parede,
    // movel, outro gato nem a Izzy, e nenhuma pose enterra o corpo no chao (rolar, espreguicar, transicoes).
    // Quem decide aonde ir (StreetCat, HouseCat) pede Walk: o gato ve o obstaculo antes, vira o corpo e contorna, ou para.
    // Separate e so a rede de seguranca se mesmo assim dois corpos se encostarem.
    [DefaultExecutionOrder(900)]   // depois do Animator e do movimento, antes das molas do rabo (HairSpring)
    public class CatBody : MonoBehaviour
    {
        const int Layer = 2;               // Ignore Raycast: bloqueia a Izzy sem contar como obstaculo na foto
        const float Radius = 0.17f, Length = 0.62f, Center = 0.25f;
        [Tooltip("Degrau mais alto que o gato sobe andando (m).")]
        public float step = 0.19f;
        [Tooltip("Velocidade maxima (m/s) ao sair de dentro de alguem.")]
        public float yieldSpeed = 1f;

        // Raio do corpo em volta de cada osso (mesmo esqueleto em todos os gatos, Art/PrototypeV6).
        static readonly (string bone, float radius)[] Parts =
        {
            ("front_paw.L", 0.028f), ("front_paw.R", 0.028f), ("back_paw.L", 0.028f), ("back_paw.R", 0.028f),
            ("hips", 0f), ("spine", 0f), ("chest", 0f),   // tronco usa girth ao rolar; em pe o clipe ja respeita o chao
            ("neck", 0.07f), ("head", 0.05f),
        };

        // Cabeca e orelhas so encostam no chao quando ele rola: ponto a partir do osso (eixos do modelo) e raio.
        static readonly (string bone, Vector3 offset, float radius)[] HeadParts =
        {
            ("head", new Vector3(0f, 0.075f, 0.01f), 0.175f),
            ("ear.L", new Vector3(-0.07f, 0.05f, -0.03f), 0.04f), ("ear.R", new Vector3(0.07f, 0.05f, -0.03f), 0.04f),
        };

        [Tooltip("Meia largura do tronco (m), medida na malha pelo GreyboxBuilder.")]
        public float girth = 0.11f;
        [Tooltip("Meia largura da cabeca com as mechas (m), medida na malha pelo GreyboxBuilder.")]
        public float headGirth = 0.16f;
        float rolled;   // 0 em pe, 1 de lado ou de barriga pra cima

        static readonly Collider[] hits = new Collider[16];

        public CapsuleCollider Shape { get; private set; }
        public float GroundY { get; private set; }
        public float Speed { get; private set; }
        /// <summary>O que esta no caminho direto ate o destino (null = livre).</summary>
        public Collider Blocker { get; private set; }
        /// <summary>No meio de um pulo: quem pulou controla a altura.</summary>
        [System.NonSerialized] public bool airborne;
        /// <summary>Em cima de um movel: apoia so no meio do corpo, sem inclinar pra fora da beirada.</summary>
        [System.NonSerialized] public bool perched;

        /// <summary>No meio de uma interacao: ninguem empurra nem e empurrado por ele.</summary>
        [System.NonSerialized] public bool held;

        /// <summary>Parede alta e invisivel que segura a Izzy; brinquedo passa por ela.</summary>
        public Collider Wall => wall;
        BoxCollider wall;   // lados retos: contra a Izzy (na capsula ela subiria no gato) e contra objetos
        StreetCat street;
        CatPartner partner;
        Transform model;
        Transform[] bones, headBones;
        Vector3[] headPoints;
        Quaternion headAxes;   // do osso da cabeca pros eixos do modelo
        Vector3 modelPos;
        Quaternion modelRot;
        bool adjusted;
        float pitch;
        Renderer skin;
        float yawVel, side = 1f, sideUntil;
        Vector3 lookAt;
        float lookUntil, lookYaw, lookPitch, lookYawVel, lookPitchVel;

        void Awake()
        {
            street = GetComponent<StreetCat>();
            partner = GetComponent<CatPartner>();
            var go = new GameObject("Corpo (colisao)") { layer = Layer };
            go.transform.SetParent(transform, false);
            Shape = go.AddComponent<CapsuleCollider>();
            Shape.direction = 2;
            Shape.radius = Mathf.Max(Radius, girth + 0.05f);
            Shape.height = Length;
            Shape.center = Vector3.up * Center;
            wall = go.AddComponent<BoxCollider>();
            wall.size = new Vector3(Shape.radius * 2f, 1f, Length + 0.2f);   // o focinho passa da capsula
            wall.center = Vector3.up * 0.55f;
            var anim = GetComponentInChildren<Animator>();
            model = anim != null ? anim.transform : null;
            if (model == null) return;
            skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            bones = new Transform[Parts.Length];
            headBones = new Transform[HeadParts.Length];
            headPoints = new Vector3[HeadParts.Length];
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                int i = System.Array.FindIndex(Parts, p => p.bone == t.name);
                if (i >= 0) bones[i] = t;
                int h = System.Array.FindIndex(HeadParts, p => p.bone == t.name);
                if (h < 0) continue;
                headBones[h] = t;
                if (h == 0) headAxes = Quaternion.Inverse(t.rotation) * model.rotation;
                headPoints[h] = t.InverseTransformPoint(t.position + model.rotation * HeadParts[h].offset);
            }
            GroundY = transform.position.y;
        }

        // Tira o ajuste do quadro passado antes de alguem mexer no modelo (HouseCat escreve a pose absoluta).
        void Update()
        {
            if (!adjusted) return;
            model.SetLocalPositionAndRotation(modelPos, modelRot);
            adjusted = false;
        }

        void LateUpdate()
        {
            bool boxed = partner != null && partner.Boxed;
            Shape.enabled = !boxed && (street == null || street.CurrentState is StreetCat.State.Idle or StreetCat.State.Alert);
            wall.enabled = Shape.enabled;
            if (boxed) return;   // viaja na caixa: quem posiciona e o Carrier
            if (!airborne)
            {
                if (Shape.enabled && !held) Separate();
                Stand();
            }
            if (model != null) Settle();
        }

        // Pontos do corpo que a Izzy toca ou onde um objeto encosta (seguem o osso animado).
        public Vector3 Crown => Fur(0f).at;
        const float Skull = 0.128f;   // do meio da cabeca ate o pelo entre as orelhas (medido nos 7 modelos; as bochechas e que chegam a 0,175)
        /// <summary>Superficie da cabeca, no meio: 0 = topo, positivo vai pra testa, negativo pra nuca (graus).</summary>
        public (Vector3 at, Vector3 normal) Fur(float angle)
        {
            var n = headBones[0].rotation * headAxes * Quaternion.Euler(angle, 0f, 0f) * Vector3.up;
            return (headBones[0].TransformPoint(headPoints[0]) + n * Skull, n);
        }
        public Vector3 Muzzle => headBones[0].TransformPoint(headPoints[0]) + transform.forward * 0.15f - Vector3.up * 0.055f;
        public Transform FrontLeg => bones[0] != null ? bones[0].parent : null;

        public void IgnoreCollision(Collider other, bool on) { Physics.IgnoreCollision(Shape, other, on); Physics.IgnoreCollision(wall, other, on); }

        /// <summary>Lugar livre pra um gato ficar.</summary>
        public static bool Free(Vector3 p, float above = 0.21f) =>
            !Physics.CheckSphere(p + Vector3.up * (above + Radius), Radius, ~0, QueryTriggerInteraction.Ignore);

        /// <summary>Cabe o corpo inteiro (rabo ao focinho) virado pra dir, sem nada alem de degrau baixo.</summary>
        public static bool Fits(Vector3 p, Vector3 dir) =>
            !Physics.CheckBox(p + Vector3.up * 0.6f, new Vector3(0.2f, 0.39f, 0.42f), Quaternion.LookRotation(dir), ~0, QueryTriggerInteraction.Ignore);

        const float Nose = 0.46f, Feeler = 0.2f;   // do centro ate o focinho (com folga); raio do sensor

        /// <summary>Um quadro de caminhada ate goal, desviando do que estiver na frente. true = chegou.</summary>
        public bool Walk(Vector3 goal, float maxSpeed, float stopAt = 0.12f)
        {
            float dt = Time.deltaTime;
            var to = goal - transform.position; to.y = 0f;
            float dist = to.magnitude - stopAt;
            if (dist <= 0f) { Coast(maxSpeed); return true; }
            float look = Mathf.Clamp(dist, 0.06f, 0.4f + maxSpeed * 0.9f);
            var dir = Steer(to.normalized, look, out float open);
            LookAt(transform.position + dir * 1.5f + Vector3.up * 0.25f);   // a cabeca vira antes do corpo
            float off = Face(dir);
            float ahead = Clear(transform.forward, look, out _);
            // desacelera chegando, mas nunca rasteja (minimo de 40%)
            float want = open <= 0.02f ? 0f : maxSpeed * Mathf.Clamp(Mathf.Min(Mathf.Sqrt(dist) * 1.2f, ahead / 0.4f), ahead > 0.02f ? 0.4f : 0f, 1f)
                * Mathf.Lerp(1f, 0.1f, Mathf.InverseLerp(20f, 90f, off));
            Speed = Mathf.MoveTowards(Speed, want, maxSpeed * (want > Speed ? 1.8f : 4f) * dt);
            transform.position += transform.forward * Mathf.Min(Speed * dt, Mathf.Max(0f, ahead), dist);
            return false;
        }

        /// <summary>Freia sem parar seco. true = parado.</summary>
        public bool Coast(float maxSpeed)
        {
            Speed = Mathf.MoveTowards(Speed, 0f, maxSpeed * 3f * Time.deltaTime);
            if (Speed > 0f) transform.position += transform.forward * Mathf.Min(Speed * Time.deltaTime, Mathf.Max(0f, Clear(transform.forward, 0.3f, out _)));
            return Speed <= 0f;
        }

        public void Halt() => Speed = 0f;

        /// <summary>Vira o corpo com arranque e freada. Devolve quantos graus faltam.</summary>
        public float Face(Vector3 dir, float degPerSec = 190f)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return 0f;
            float yaw = transform.eulerAngles.y, goal = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            yaw = Mathf.SmoothDampAngle(yaw, goal, ref yawVel, 0.16f, degPerSec);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return Mathf.Abs(Mathf.DeltaAngle(yaw, goal));
        }

        /// <summary>A cabeca acompanha esse ponto por um instante (chamar todo quadro enquanto durar).</summary>
        public void LookAt(Vector3 point) { lookAt = point; lookUntil = Time.time + 0.15f; }

        /// <summary>Melhor direcao perto de want: a reta se der, senao o menor desvio com espaco. open = espaco livre nela.</summary>
        public Vector3 Steer(Vector3 want, float look, out float open)
        {
            open = Clear(want, look, out var hit);
            Blocker = hit;
            if (open >= look) return want;
            // Mantem o lado escolhido um tempo (nao fica em duvida na frente do obstaculo); no empate vai pela direita,
            // entao dois gatos de frente passam um pelo outro.
            if (Time.time > sideUntil) side = 1f;
            var best = want;
            float bestScore = float.MinValue, chosen = 0f;
            for (int k = 0; k <= 16; k++)
            {
                float s = k % 2 == 1 ? side : -side, angle = (k + 1) / 2 * 20f * s;
                var dir = Quaternion.Euler(0f, angle, 0f) * want;
                float free = k == 0 ? open : Clear(dir, look, out _);
                float score = Mathf.Cos(angle * Mathf.Deg2Rad) + 1.4f * Mathf.Clamp01(free / look)
                    + (s == side && Time.time < sideUntil ? 0.35f : 0f) - Vector3.Angle(dir, transform.forward) / 600f - (free <= 0.05f ? 3f : 0f);
                if (score <= bestScore) continue;
                bestScore = score; best = dir; open = free; chosen = k == 0 ? 0f : s;
            }
            if (chosen != 0f) { side = chosen; sideUntil = Time.time + 1.2f; }
            return best;
        }

        // Quanto o focinho pode avancar nessa direcao antes de encostar em algo que o gato nao sobe andando.
        float Clear(Vector3 dir, float look, out Collider blocker)
        {
            blocker = null;
            var from = transform.position + Vector3.up * (step + 0.03f + Feeler);
            // o SphereCast ignora o que ja encosta na esfera: esses so liberam a direcao de se afastar
            int n = Physics.OverlapSphereNonAlloc(from, Feeler, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                var away = hits[i].bounds.ClosestPoint(from) - from; away.y = 0f;
                if (Vector3.Dot(dir, away) > 0f) { blocker = hits[i]; return 0f; }
            }
            if (!Physics.SphereCast(from, Feeler, dir, out var hit, look + Nose - Feeler, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y > 0.6f) return look;
            blocker = hit.collider;
            return Mathf.Max(0f, hit.distance - (Nose - Feeler));
        }

        void Separate()
        {
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(wall.center), wall.size / 2f, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            Vector3 solid = Vector3.zero, soft = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h == Shape || h == wall || h.bounds.max.y <= transform.position.y + step) continue;   // baixo: sobe em cima
                bool alive = h is CharacterController || h.gameObject.layer == Layer;
                if (alive && h is CapsuleCollider) continue;   // outro gato: vale a caixa dele, que inclui o focinho
                Collider mine = alive ? Shape : wall;      // objeto baixo escaparia por baixo da curva da capsula
                if (!Physics.ComputePenetration(mine, Shape.transform.position, Shape.transform.rotation, h, h.transform.position, h.transform.rotation, out var dir, out float depth)) continue;
                if (dir.y > 0.7f) continue;   // chao inclinado: quem resolve e o Stand
                dir.y = 0f;
                if (dir.sqrMagnitude < 1e-4f) dir = transform.position - h.bounds.center;   // um em cima do outro
                dir.y = 0f;
                var push = dir.normalized * depth;
                if (alive) soft += push; else solid += push;
            }
            transform.position += solid + Vector3.ClampMagnitude(soft, yieldSpeed * Time.deltaTime);
        }

        bool Ground(Vector3 p, out float y)
        {
            y = 0f;
            const float paws = 0.1f;   // esfera da largura das patas: sente a quina ao lado, nao so no meio
            float top = transform.position.y + step + 0.02f + paws;
            if (!Physics.SphereCast(new Vector3(p.x, top, p.z), paws, Vector3.down, out var hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider is CharacterController) return false;
            y = hit.point.y;
            return true;
        }

        void Stand()
        {
            var f = transform.forward * 0.26f;   // um pouco alem das patas: sobe antes de bater na quina
            bool a = Ground(transform.position + f, out float ya), b = Ground(transform.position - f, out float yb);
            float tilt = 0f;
            if (perched) { if (Ground(transform.position, out float seat)) GroundY = seat; }
            else if (a || b)
            {
                GroundY = a && b ? (ya + yb) / 2f : a ? ya : yb;
                if (Ground(transform.position, out float mid)) GroundY = Mathf.Max(GroundY, mid);   // barriga em cima de algo
                if (a && b) tilt = -Mathf.Atan2(ya - yb, 0.52f) * Mathf.Rad2Deg;
            }
            float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(tilt, -40f, 40f), k);
            var p = transform.position;
            p.y = Mathf.Abs(p.y - GroundY) > 0.5f ? GroundY : Mathf.Lerp(p.y, GroundY, k);
            transform.position = p;
        }

        // Inclina o modelo com o terreno e sobe o que faltar pra parte mais baixa do corpo encostar no chao.
        void Settle()
        {
            model.GetLocalPositionAndRotation(out modelPos, out modelRot);
            adjusted = true;
            if (Mathf.Abs(pitch) > 0.1f) model.RotateAround(transform.position, transform.right, pitch);
            float roll = Mathf.DeltaAngle(0f, modelRot.eulerAngles.z);
            rolled = Mathf.InverseLerp(10f, 45f, Mathf.Abs(roll));
            // fora da tela o Animator nao reescreve os ossos: girar de novo acumularia
            bool drawn = skin == null || skin.isVisible;
            if (drawn && rolled <= 0f) TurnHead();
            if (drawn && rolled > 0f && headBones[0] != null)
            {
                // De barriga pra cima a cabeca (maior que o corpo) fica de lado no chao e o peito sobe com ela.
                headBones[0].RotateAround(headBones[0].position, model.forward, -roll * 0.5f * rolled);
                float dy = HeadSink() - BodySink();
                float reach = Vector3.Dot(headBones[0].position - bones[4].position, transform.forward);
                if (dy > 0f && reach > 0.1f) model.RotateAround(bones[4].position, transform.right, -Mathf.Atan2(dy, reach) * Mathf.Rad2Deg);
            }
            float lift = Mathf.Max(0f, BodySink());
            if (rolled > 0f) lift = Mathf.Max(lift, HeadSink());
            model.position += Vector3.up * lift;
        }

        // Olha pro alvo: pescoco e cabeca dividem o giro, dentro do que um gato alcanca.
        void TurnHead()
        {
            Transform neck = bones[7], head = bones[8];
            if (neck == null || head == null) return;
            float yaw = 0f, tilt = 0f;
            if (Time.time < lookUntil)
            {
                var d = transform.InverseTransformDirection(lookAt - head.position);
                yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -65f, 65f);
                tilt = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -40f, 35f);
            }
            lookYaw = Mathf.SmoothDamp(lookYaw, yaw, ref lookYawVel, 0.14f);
            lookPitch = Mathf.SmoothDamp(lookPitch, tilt, ref lookPitchVel, 0.14f);
            if (Mathf.Abs(lookYaw) + Mathf.Abs(lookPitch) < 0.5f) return;
            foreach (var (bone, share) in new[] { (neck, 0.4f), (head, 0.6f) })
            {
                bone.RotateAround(bone.position, transform.right, lookPitch * share);
                bone.RotateAround(bone.position, transform.up, lookYaw * share);
            }
        }

        // Quanto (m) o ponto mais fundo esta abaixo do terreno; negativo = no ar.
        float BodySink()
        {
            float sink = float.MinValue;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) sink = Mathf.Max(sink, Sink(bones[i].position, i is >= 4 and <= 6 ? Mathf.Lerp(0.06f, girth * 0.95f, rolled) : Parts[i].radius));
            return sink;
        }

        float HeadSink()
        {
            float sink = float.MinValue;
            for (int i = 0; i < headBones.Length; i++)
                if (headBones[i] != null) sink = Mathf.Max(sink, Sink(headBones[i].TransformPoint(headPoints[i]), i == 0 ? headGirth : HeadParts[i].radius));
            return sink;
        }

        float Sink(Vector3 p, float radius) =>
            transform.position.y - Vector3.Dot(p - transform.position, transform.forward) * Mathf.Tan(pitch * Mathf.Deg2Rad) + radius - p.y;
    }
}
