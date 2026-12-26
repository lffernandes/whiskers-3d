using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // Gato que vive solto numa area (quintal da Izzy, Praca dos Gatos). Nao e' resgatavel.
    // Sempre esta fazendo alguma coisa sorteada: passear, sentar, deitar, rolar, se espreguicar ou cacar um inseto
    // (persegue, da o bote, erra; o bicho se afasta, o gato fica olhando um pouco e vai fazer outra coisa).
    // Movimento independente do modelo (regras de animacao: acelera e freia devagar, antecipa o pulo):
    // anda pelo CatBody (que desvia do que estiver na frente) e faz o salto no filho do modelo; a pose vem do Animator se tiver (CatAnimator).
    [RequireComponent(typeof(CatPartner))]
    public partial class HouseCat : MonoBehaviour
    {
        public Bounds yard;              // area (mundo); com ringOuter > 0 vale o anel em volta de ringCenter
        public Vector3 ringCenter;
        public float ringInner, ringOuter;
        public float speed = 0.7f;
        public Vector2 restSeconds = new(3f, 8f);
        [Tooltip("Tempo a toa entre uma acao e outra (s): olha em volta, senta, se lambe.")]
        public Vector2 pauseSeconds = new(5f, 12f);
        const float StalkSpeed = 0.26f;

        CatAnimator poser;
        Transform model;
        Vector3 basePos, baseScale = Vector3.one;
        Quaternion baseRot = Quaternion.identity;
        CatBody body;
        Izzy izzy;
        Bug bug;
        float dodgeAgainAt;

        bool started;
        void Awake()
        {
            poser = GetComponent<CatAnimator>();
            body = GetComponent<CatBody>();
            if (transform.childCount > 0)
            {
                model = transform.GetChild(0);
                basePos = model.localPosition; baseRot = model.localRotation; baseScale = model.localScale;
            }
        }

        void Start()
        {
            started = true;
            izzy = FindAnyObjectByType<Izzy>();
            if (!Boxed && !held) StartCoroutine(Life());
        }

        /// <summary>Dentro da caixa de transporte da Izzy.</summary>
        public bool Boxed
        {
            get => GetComponent<CatPartner>().Boxed;
            set { StopAllCoroutines(); Drop(); GetComponent<CatPartner>().SetBoxed(value); }
        }

        bool held;
        /// <summary>Para o que estava fazendo e espera (roda aberta, interacao); solto, volta pra vida dele de onde estiver.</summary>
        public void Hold(bool on)
        {
            if (held == on) return;
            held = on;
            StopAllCoroutines();
            Drop();
            if (bug != null) bug.Leave();
            StartCoroutine(Brake());
            Pose(-1);
            Upright();
            if (!on && !Boxed) StartCoroutine(Life());
        }

        IEnumerator Brake() { while (!body.Coast(speed)) yield return null; }   // chamaram no meio do passo: freia, nao congela

        // Sorteia ate achar um ponto livre (sem banco, arvore ou outro gato em cima).
        Vector3 RandomSpot()
        {
            var p = AnySpot();
            for (int i = 0; i < 8 && !CatBody.Free(p); i++) p = AnySpot();
            return p;
        }

        Vector3 AnySpot()
        {
            if (ringOuter > 0f)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Random.Range(ringInner * ringInner, ringOuter * ringOuter));
                return new Vector3(ringCenter.x + Mathf.Cos(a) * r, transform.position.y, ringCenter.z + Mathf.Sin(a) * r);
            }
            return new Vector3(Random.Range(yard.min.x, yard.max.x), transform.position.y, Random.Range(yard.min.z, yard.max.z));
        }

        bool Inside(Vector3 p)
        {
            if (ringOuter > 0f) { var d = p - ringCenter; d.y = 0f; return d.magnitude <= ringOuter + 0.5f && d.magnitude >= ringInner - 0.2f; }
            return p.x >= yard.min.x - 0.5f && p.x <= yard.max.x + 0.5f && p.z >= yard.min.z - 0.5f && p.z <= yard.max.z + 0.5f;
        }

        void Pose(int p) { if (poser != null) poser.poseOverride = p; }   // -1 = automatico (pela velocidade)

        IEnumerator Life()
        {
            if (first != null) { var s = first; first = null; if (plaza.Take(s, this)) yield return Nest(s, 20f, true); Drop(); Pose(-1); }
            yield return new WaitForSeconds(Random.Range(0f, 2f));
            while (true)
            {
                float r = Random.value;
                if (plaza != null && Random.value < Curious) yield return Errand();
                else if (r < 0.26f) yield return WalkTo(RandomSpot(), speed);
                else if (r < 0.36f && Perch.Near(transform.position, 5f, NearHome, out var perch)) yield return Climb(perch);
                else if (r < 0.47f) yield return Hold(1, Random.Range(restSeconds.x, restSeconds.y));                  // sentado
                else if (r < 0.62f) yield return Hold(2, Random.Range(restSeconds.x * 1.5f, restSeconds.y * 1.5f));   // deitado
                else if (r < 0.74f) yield return Roll();
                else if (r < 0.82f) yield return Stretch();
                else yield return Hunt();
                Pose(-1);
                SetModel(Vector3.zero, Quaternion.identity);
                yield return new WaitForSeconds(Random.Range(pauseSeconds.x, pauseSeconds.y));
                while (poser != null && poser.Busy) yield return null;   // termina o banho antes de inventar outra coisa
            }
        }

        // Anda ate o ponto. Se algo no caminho der pra subir, as vezes sobe; se ficar preso, desiste e vai pra outro lado.
        IEnumerator WalkTo(Vector3 goal, float maxSpeed, float stopAt = 0.12f, float maxTime = 14f, bool curious = true)
        {
            Pose(-1);
            float best = float.MaxValue, stuck = 0f;
            Collider seen = null;
            for (float t = 0f; t < maxTime && !body.Walk(goal, maxSpeed, stopAt); t += Time.deltaTime)
            {
                float dist = Vector3.Distance(goal, transform.position);
                if (dist < best - 0.05f) { best = dist; stuck = 0f; }
                else if ((stuck += Time.deltaTime) > 3f) break;   // dar a volta afasta um pouco: so desiste depois
                if (curious && body.Blocker != null && body.Blocker != seen)
                {
                    seen = body.Blocker;
                    if (Random.value < 0.4f && Perch.On(seen, transform.position, NearHome, out var perch)) { yield return Climb(perch); yield break; }
                }
                yield return null;
            }
            while (!body.Coast(maxSpeed)) yield return null;
        }

        IEnumerator Hold(int pose, float seconds)
        {
            Pose(pose);
            yield return new WaitForSeconds(seconds);
        }

        // Deita, rola ate ficar de costas e volta: clipe Roll, com o corpo apoiado no chao.
        IEnumerator Roll()
        {
            Pose(2);
            yield return new WaitForSeconds(0.8f);
            if (poser != null) { poser.PlayAction(5); yield return new WaitForSeconds(0.4f); while (poser.Busy) yield return null; }
            yield return new WaitForSeconds(Random.Range(1f, 3f));
        }

        // Espreguica: peito no chao, traseiro alto, patas la na frente.
        IEnumerator Stretch()
        {
            Sound.Play("espreguica", 0.2f, this, group: Sound.Group.Voz);
            yield return Hold(4, Random.Range(1.4f, 2.2f));   // clipe Stretch: patas plantadas
        }

        // Caca um inseto: aproxima agachado, rebola o quadril (antecipacao), bote em arco; o inseto sempre escapa.
        IEnumerator Hunt()
        {
            bug = Bug.Spawn(transform.position + transform.forward * 2.2f + transform.right * Random.Range(-0.8f, 0.8f));
            int pounces = Random.Range(1, 4);
            for (int k = 0; k < pounces && bug != null; k++)
            {
                // espreita: anda agachado ate ~0.9 m do inseto
                Pose(3);
                for (float t = 0f; bug != null && t < 9f; t += Time.deltaTime)
                {
                    var to = bug.Ground - transform.position; to.y = 0f;
                    if (to.magnitude < 0.9f) break;
                    if (!Inside(transform.position + to.normalized * 0.3f)) break;   // fugiu da area: tenta daqui mesmo
                    body.Walk(bug.Ground, StalkSpeed, 0.85f);
                    body.LookAt(bug.transform.position);   // olho cravado na presa
                    yield return null;
                }
                while (!body.Coast(StalkSpeed)) yield return null;
                if (bug == null) break;
                // mira: encolhe e rebola o quadril (o clipe Coil rebola com as patas plantadas)
                Pose(5);
                float aim = Random.Range(0.7f, 1.3f);
                for (float a = 0f; a < aim && bug != null; a += Time.deltaTime)
                {
                    body.Face(bug.Ground - transform.position);
                    body.LookAt(bug.transform.position);
                    yield return null;
                }
                if (bug == null) break;
                // bote: o inseto foge no comeco do salto
                var from = transform.position;
                var dir = bug.Ground - from; dir.y = 0f;
                var land = from + Vector3.ClampMagnitude(dir, 1.1f);
                if (!Inside(land) || !CatBody.Free(land) || !CatBody.Free((from + 2f * land) / 3f)) land = from;   // banco ou outro gato na frente: pula no lugar
                bug.Flee(transform.position, k == pounces - 1);
                if (poser != null) poser.PlayAction(4); // clipe de bote acompanha a curva do salto do gato
                yield return Tween(0.38f, u =>
                {
                    transform.position = Vector3.Lerp(from, land, u);
                    SetModel(Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.35f, Quaternion.Euler(-25f * Mathf.Cos(u * Mathf.PI) * Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.25f), 0f, 0f));   // sai e chega nivelado
                }, linear: true);
                Sound.Play("salto", 0.25f, this);
                // aterrissa: amassa e volta
                yield return Tween(0.2f, u => SetModel(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f - 0.1f * Mathf.Sin(u * Mathf.PI), 1f)));
                SetModel(Vector3.zero, Quaternion.identity);
                Pose(3);
                for (float w = Random.Range(0.8f, 1.6f); w > 0f && bug != null; w -= Time.deltaTime) { body.LookAt(bug.transform.position); yield return null; }   // errou: procura antes de tentar de novo
            }
            // o bicho foi embora: senta e acompanha com a cabeca pra onde ele foi, depois desiste
            Pose(1);
            for (float w = Random.Range(1.8f, 3.2f); w > 0f; w -= Time.deltaTime)
            {
                if (bug != null) body.LookAt(bug.transform.position);
                yield return null;
            }
            if (bug != null) bug.Leave();
        }

        // Fora da area so um pouco: os bancos ficam na borda da praca.
        bool NearHome(Vector3 p) => Inside(p) || Inside(Vector3.MoveTowards(p, ringOuter > 0f ? ringCenter : yard.center, 0.6f));

        // Sobe num movel: vai ate a beira, encara, agacha medindo a altura, pula, fica um tempo la em cima e desce.
        IEnumerator Climb(Perch perch)
        {
            yield return WalkTo(perch.start, speed, curious: false);
            var gap = perch.start - transform.position; gap.y = 0f;
            if (gap.magnitude > 0.25f || !CatBody.Free(perch.land, 0.05f)) yield break;   // nao chegou, ou outro gato subiu antes
            yield return Aim(perch.land, Random.Range(0.5f, 0.9f));
            if (!CatBody.Free(perch.land, 0.05f)) { Pose(-1); yield break; }
            body.perched = true;   // daqui ate descer ninguem interrompe
            yield return Leap(perch.land);
            var along = perch.facing * Vector3.forward;
            if (Vector3.Dot(along, transform.forward) < 0f) along = -along;
            Pose(-1);
            for (float t = 0f; t < 1.5f && body.Face(along, 120f) > 3f; t += Time.deltaTime) yield return null;
            yield return Hold(Random.value < 0.5f ? 1 : 2, Random.Range(restSeconds.x * 1.5f, restSeconds.y * 1.5f));
            Vector3 down = perch.start;   // cercado por muito tempo: volta por onde subiu
            for (int i = 0; i < 8 && !Perch.Down(transform.position, transform.forward, NearHome, out down); i++) { down = perch.start; yield return new WaitForSeconds(1f); }
            Pose(-1);
            yield return new WaitForSeconds(0.3f);
            yield return Aim(down, Random.Range(0.35f, 0.6f));
            yield return Leap(down);
            body.perched = false;
            Pose(-1);
        }

        // Preparacao do pulo: vira pro alvo, olha pra ele, agacha e rebola.
        IEnumerator Aim(Vector3 at, float seconds)
        {
            for (float t = 0f; t < 1.5f && body.Face(at - transform.position) > 5f; t += Time.deltaTime) { body.LookAt(at); yield return null; }
            Pose(5);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                body.Face(at - transform.position);
                body.LookAt(at);
                SetModel(Vector3.zero, Quaternion.Euler(0f, Mathf.Sin(t * 20f) * 5f * Mathf.InverseLerp(0.15f, 0.4f, t), 0f));
                yield return null;
            }
        }

        // Pulo de um chao pro outro: parabola de verdade, corpo inclinado na direcao do voo, amassa ao pousar.
        IEnumerator Leap(Vector3 land)
        {
            var from = transform.position;
            float total = Perch.Flight(from, land), reach = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(land.x, land.z));
            body.Halt();
            body.airborne = true;
            if (poser != null) { poser.Pace = 0.38f / total; poser.PlayAction(4); }
            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                transform.position = Perch.Arc(from, land, t, out float vy);
                float tilt = -Mathf.Atan2(vy, reach / total) * Mathf.Rad2Deg * 0.6f * Mathf.Clamp01(Mathf.Min(t, total - t) / 0.08f);
                SetModel(Vector3.zero, Quaternion.Euler(Mathf.Clamp(tilt, -45f, 40f), 0f, 0f));
                yield return null;
            }
            transform.position = land;
            body.airborne = false;
            Sound.Play("salto", 0.35f, this);
            if (poser != null) poser.Pace = 1f;
            yield return Tween(0.22f, u => SetModel(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f - 0.12f * Mathf.Sin(u * Mathf.PI), 1f)));
            SetModel(Vector3.zero, Quaternion.identity);
        }

        // A Izzy vem na direcao dele: levanta e sai de lado antes de encostar.
        void Update()
        {
            if (izzy == null || held || settled || Boxed || body.airborne || body.perched || Time.time < dodgeAgainAt) return;
            Vector3 v = izzy.Velocity, rel = transform.position - izzy.transform.position;
            v.y = rel.y = 0f;
            float pace = v.magnitude;
            if (pace < 0.5f || rel.magnitude > 0.8f + pace * 0.3f || Vector3.Dot(v / pace, rel.normalized) < 0.75f) return;
            dodgeAgainAt = Time.time + 2f;
            StopAllCoroutines();
            Drop();
            StartCoroutine(Dodge(v / pace, rel));
        }

        IEnumerator Dodge(Vector3 heading, Vector3 rel)
        {
            if (bug != null) bug.Leave();
            Pose(-1);
            var across = Vector3.Cross(Vector3.up, heading) * (Vector3.Cross(heading, rel).y >= 0f ? 1f : -1f);
            var goal = transform.position + across * 1.1f + heading * 0.3f;
            Upright();
            yield return WalkTo(goal, 1.4f, maxTime: 1.5f, curious: false);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { body.LookAt(izzy.transform.position + Vector3.up * 1.2f); yield return null; }
            yield return Life();
        }

        // Estava no bote: o modelo volta pro lugar sem pulo seco.
        void Upright()
        {
            if (model == null) return;
            Vector3 p = model.localPosition, s = model.localScale;
            var q = model.localRotation;
            StartCoroutine(Tween(0.2f, u =>
            {
                model.localPosition = Vector3.Lerp(p, basePos, u);
                model.localRotation = Quaternion.Slerp(q, baseRot, u);
                model.localScale = Vector3.Lerp(s, baseScale, u);
            }));
        }

        // Deslocamento/rotacao/escala do modelo relativos a pose original dele.
        void SetModel(Vector3 offset, Quaternion rot, Vector3? scale = null)
        {
            if (model == null) return;
            model.localPosition = basePos + offset;
            model.localRotation = baseRot * rot;
            model.localScale = Vector3.Scale(baseScale, scale ?? Vector3.one);
        }

        // Roda f(u) com u de 0 a 1 em 'seconds', com ease in/out (ou linear, quando o proprio f ja curva).
        static IEnumerator Tween(float seconds, System.Action<float> f, bool linear = false)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                f(linear ? u : Ease.InOut(u));
                yield return null;
            }
            f(1f);
        }
    }
}
