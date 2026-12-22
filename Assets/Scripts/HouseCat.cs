using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // Gato que vive solto numa area (quintal da Izzy, Praca dos Gatos). Nao e' resgatavel.
    // Sempre esta fazendo alguma coisa sorteada: passear, sentar, deitar, rolar, se espreguicar ou cacar um inseto
    // (persegue, da o bote, erra; o bicho se afasta, o gato fica olhando um pouco e vai fazer outra coisa).
    // Movimento independente do modelo (regras de animacao: acelera e freia devagar, antecipa o pulo):
    // anda pelo transform do gato e faz salto/rolada no filho do modelo; a pose vem do Animator se tiver (CatAnimator).
    public class HouseCat : MonoBehaviour
    {
        public Bounds yard;              // area (mundo); com ringOuter > 0 vale o anel em volta de ringCenter
        public Vector3 ringCenter;
        public float ringInner, ringOuter;
        public float speed = 0.7f;
        public Vector2 restSeconds = new(3f, 8f);

        CatAnimator poser;
        Transform model;
        Vector3 basePos, baseScale = Vector3.one;
        Quaternion baseRot = Quaternion.identity;
        float curSpeed;

        void Start()
        {
            poser = GetComponent<CatAnimator>();
            if (transform.childCount > 0)
            {
                model = transform.GetChild(0);
                basePos = model.localPosition; baseRot = model.localRotation; baseScale = model.localScale;
            }
            StartCoroutine(Life());
        }

        Vector3 RandomSpot()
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
            yield return new WaitForSeconds(Random.Range(0f, 2f));
            while (true)
            {
                float r = Random.value;
                if (r < 0.32f) yield return WalkTo(RandomSpot(), speed);
                else if (r < 0.47f) yield return Hold(1, Random.Range(restSeconds.x, restSeconds.y));                  // sentado
                else if (r < 0.62f) yield return Hold(2, Random.Range(restSeconds.x * 1.5f, restSeconds.y * 1.5f));   // deitado
                else if (r < 0.74f) yield return Roll();
                else if (r < 0.82f) yield return Stretch();
                else yield return Hunt();
                Pose(-1);
                SetModel(Vector3.zero, Quaternion.identity);
                yield return new WaitForSeconds(Random.Range(0.3f, 1.2f));
            }
        }

        // Anda ate o ponto: acelera devagar, freia chegando (velocidade ~ raiz da distancia), vira suave.
        IEnumerator WalkTo(Vector3 goal, float maxSpeed, float stopAt = 0.08f, float maxTime = 12f)
        {
            Pose(-1);
            for (float t = 0f; t < maxTime; t += Time.deltaTime)
            {
                var to = goal - transform.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist <= stopAt) break;
                float want = Mathf.Min(maxSpeed, Mathf.Sqrt(dist) * maxSpeed * 0.9f);
                curSpeed = Mathf.MoveTowards(curSpeed, want, maxSpeed * 1.8f * Time.deltaTime);
                Turn(to, 5f);
                // anda pra onde esta virado (curva natural em vez de deslizar de lado)
                var step = transform.forward * curSpeed * Time.deltaTime;
                if (Vector3.Dot(transform.forward, to) < 0f) step *= 0.2f;
                transform.position += Vector3.ClampMagnitude(step, dist);
                yield return null;
            }
            while (curSpeed > 0.01f)
            {
                curSpeed = Mathf.MoveTowards(curSpeed, 0f, maxSpeed * 3f * Time.deltaTime);
                var next = transform.position + transform.forward * curSpeed * Time.deltaTime;
                if (Inside(next)) transform.position = next;
                yield return null;
            }
            curSpeed = 0f;
        }

        void Turn(Vector3 dir, float rate)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), rate * Time.deltaTime);
        }

        IEnumerator Hold(int pose, float seconds)
        {
            Pose(pose);
            yield return new WaitForSeconds(seconds);
        }

        // Deita e rola de lado ate as costas e volta (as vezes duas vezes), com ease nas duas pontas.
        IEnumerator Roll()
        {
            Pose(2);
            yield return new WaitForSeconds(0.8f);
            int times = Random.value < 0.4f ? 2 : 1;
            float side = Random.value < 0.5f ? 1f : -1f;
            for (int k = 0; k < times; k++)
            {
                yield return Ease(0.55f, u => SetModel(Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.06f, Quaternion.Euler(0f, 0f, side * 160f * u)));
                yield return new WaitForSeconds(Random.Range(0.4f, 1.0f));   // de barriga pra cima um instante
                yield return Ease(0.6f, u => SetModel(Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.06f, Quaternion.Euler(0f, 0f, side * 160f * (1f - u))));
                yield return new WaitForSeconds(0.3f);
            }
            SetModel(Vector3.zero, Quaternion.identity);
            yield return new WaitForSeconds(Random.Range(1f, 3f));
        }

        // Espreguica: estica pra frente com o traseiro alto, segura, volta passando um pouco (follow-through).
        IEnumerator Stretch()
        {
            Pose(-1);
            yield return Ease(0.6f, u => SetModel(Vector3.forward * 0.04f * u, Quaternion.Euler(14f * u, 0f, 0f), new Vector3(1f, 1f - 0.12f * u, 1f + 0.12f * u)));
            yield return new WaitForSeconds(0.9f);
            yield return Ease(0.5f, u =>
            {
                float back = 1f - u + Mathf.Sin(u * Mathf.PI) * 0.15f;   // passa do ponto e volta
                SetModel(Vector3.forward * 0.04f * back, Quaternion.Euler(14f * (1f - u) - 4f * Mathf.Sin(u * Mathf.PI), 0f, 0f), new Vector3(1f, 1f - 0.12f * back, 1f + 0.12f * back));
            });
            SetModel(Vector3.zero, Quaternion.identity);
        }

        // Caca um inseto: aproxima agachado, rebola o quadril (antecipacao), bote em arco; o inseto sempre escapa.
        IEnumerator Hunt()
        {
            var bug = Bug.Spawn(transform.position + transform.forward * 1.6f + transform.right * Random.Range(-0.8f, 0.8f));
            int pounces = Random.Range(1, 4);
            for (int k = 0; k < pounces && bug != null; k++)
            {
                // espreita: anda agachado ate ~0.9 m do inseto
                Pose(3);
                for (float t = 0f; bug != null && t < 5f; t += Time.deltaTime)
                {
                    var to = bug.Ground - transform.position; to.y = 0f;
                    if (to.magnitude < 0.9f) break;
                    Turn(to, 6f);
                    curSpeed = Mathf.MoveTowards(curSpeed, 0.45f, 1.5f * Time.deltaTime);
                    var next = transform.position + transform.forward * curSpeed * Time.deltaTime;
                    if (Inside(next)) transform.position = next;
                    yield return null;
                }
                curSpeed = 0f;
                if (bug == null) break;
                // mira: parado, abaixa e rebola o quadril
                float aim = Random.Range(0.5f, 1.0f);
                for (float a = 0f; a < aim && bug != null; a += Time.deltaTime)
                {
                    Turn(bug.Ground - transform.position, 10f);
                    SetModel(Vector3.down * 0.02f, Quaternion.Euler(-3f, Mathf.Sin(a * 22f) * 7f, 0f));
                    yield return null;
                }
                if (bug == null) break;
                // bote: o inseto foge no comeco do salto
                var from = transform.position;
                var dir = bug.Ground - from; dir.y = 0f;
                var land = from + Vector3.ClampMagnitude(dir, 1.1f);
                if (!Inside(land)) land = from;
                bug.Flee(transform.position, k == pounces - 1);
                if (poser != null) poser.PlayAction(4); // clipe de bote acompanha a curva do salto do gato
                yield return Ease(0.38f, u =>
                {
                    transform.position = Vector3.Lerp(from, land, u);
                    SetModel(Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.35f, Quaternion.Euler(-25f * Mathf.Cos(u * Mathf.PI), 0f, 0f));
                }, linear: true);
                // aterrissa: amassa e volta
                yield return Ease(0.2f, u => SetModel(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f - 0.1f * Mathf.Sin(u * Mathf.PI), 1f)));
                SetModel(Vector3.zero, Quaternion.identity);
                yield return new WaitForSeconds(Random.Range(0.2f, 0.5f));
            }
            // o bicho foi embora: fica olhando pra onde ele foi, depois desiste
            Pose(1);
            for (float w = Random.Range(1.8f, 3.2f); w > 0f; w -= Time.deltaTime)
            {
                if (bug != null) Turn(bug.Ground - transform.position, 3f);
                yield return null;
            }
            if (bug != null) bug.Leave();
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
        static IEnumerator Ease(float seconds, System.Action<float> f, bool linear = false)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                f(linear ? u : u * u * (3f - 2f * u));
                yield return null;
            }
            f(1f);
        }
    }
}
