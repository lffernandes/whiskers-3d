using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // Caixa de transporte: presa no CarrierSocket (osso do peito, lado das costas) ou apoiada no chao durante a acao.
    // Quem diz se ela existe e esta equipada e o Inventory; quem esta dentro e o CatPartner.InCarrier.
    [DefaultExecutionOrder(950)]   // depois do Animator e do CatBody, antes das molas do pelo
    public class Carrier : MonoBehaviour
    {
        public Transform door;
        public Transform seat;     // piso, no meio; +z aponta pra porta

        /// <summary>Volume que o cabelo contorna (HairSpring), no espaco da caixa. A frente (-z) encosta na mochila.</summary>
        public static readonly Bounds Volume = new(new Vector3(0f, 0.26f, -0.037f), new Vector3(0.514f, 0.52f, 0.558f));

        Transform socket;
        Izzy izzy;
        float doorAngle;
        bool doorOpen;
        Coroutine flying;

        public bool OnBack => transform.parent == socket;

        void Awake()
        {
            socket = transform.parent; izzy = GetComponentInParent<Izzy>();
            if (socket != null && socket.parent != null) gap = Vector3.Dot(socket.position - socket.parent.position, Flat(socket.forward));
        }

        // Desligada no meio do caminho (quebrou, foi guardada): volta inteira pro lugar.
        void OnDisable()
        {
            flying = null;
            doorOpen = false; doorAngle = 0f;
            if (door != null) door.localRotation = Quaternion.identity;
        }
        void OnEnable() { if (socket != null && !OnBack) Dock(); }

        public Vector3 Entry => seat.position + Flat(seat.forward) * 0.72f;
        /// <summary>Altura das patas: chao fora da caixa, piso dentro, rampa curta na soleira.</summary>
        public float FloorAt(Vector3 p)
        {
            float outside = Vector3.Dot(p - seat.position, Flat(seat.forward));
            return Mathf.Lerp(seat.position.y, transform.position.y, Mathf.InverseLerp(0.12f, 0.5f, outside));
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

        public void Door(bool open) { if (doorOpen != open) Interactions.Sound("trinco", 0.35f); doorOpen = open; }

        public IEnumerator ToGround(Vector3 at, Quaternion rot, float seconds)
        {
            Stop();
            transform.SetParent(null, true);
            yield return Fly(() => (at, rot), seconds);
        }

        /// <summary>Volta pras costas por conta propria: a acao pode ser cancelada no meio.</summary>
        public void ToBack(float seconds)
        {
            if (OnBack || !isActiveAndEnabled) return;
            Stop();
            Door(false);
            transform.SetParent(null, true);
            flying = StartCoroutine(Home(seconds));
        }
        IEnumerator Home(float seconds) { yield return Fly(() => (socket.position, socket.rotation), seconds); Dock(); flying = null; }
        void Stop() { if (flying != null) StopCoroutine(flying); flying = null; }

        void Dock() { transform.SetParent(socket, false); transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); }

        // Arco pelo lado direito da Izzy, sem passar por dentro dela.
        IEnumerator Fly(System.Func<(Vector3 pos, Quaternion rot)> goal, float seconds)
        {
            var p0 = transform.position; var r0 = transform.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds; u = u * u * (3f - 2f * u);
                var (p1, r1) = goal();
                var side = izzy.transform.position + izzy.transform.right * 0.75f + Vector3.up * Mathf.Lerp(p0.y, p1.y, 0.5f) + Vector3.up * (0.1f - izzy.transform.position.y);
                transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(p0, side, u), Vector3.Lerp(side, p1, u), u), Quaternion.Slerp(r0, r1, u));
                yield return null;
            }
            var (p, r) = goal();
            transform.SetPositionAndRotation(p, r);
        }

        // As costas giram muito quando ela ajoelha; a caixa acompanha so um pouco, pendurada pelas alcas, senao o gato viraria junto.
        const float MaxTilt = 10f;
        float gap;       // do osso do peito ate a caixa, em pe: ajoelhada ou inclinada ela continua encostada
        float carried;   // quanto do giro dos ombros ela ja acompanhou (graus)
        static readonly Vector3 Straps = new(0f, 0.30f, -0.21f);

        void LateUpdate()
        {
            if (OnBack)
            {
                // Vai com os ombros nas viradas, mas o peso dela filtra o vaivem de cada passo.
                float twist = Vector3.SignedAngle(-izzy.transform.forward, Flat(socket.forward), Vector3.up);
                carried = Mathf.Lerp(carried, twist * 0.5f, 1f - Mathf.Exp(-3f * Time.deltaTime));
                var level = Quaternion.AngleAxis(carried, Vector3.up) * Quaternion.LookRotation(-izzy.transform.forward);
                var back = Quaternion.AngleAxis(carried - twist, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(level, back * socket.rotation, MaxTilt);
                var chest = socket.parent.position;
                transform.position = chest + back * (socket.TransformPoint(Straps) - chest) - transform.rotation * Straps;
                var away = level * Vector3.forward;
                float off = Vector3.Dot(transform.position - chest, away);
                transform.position += away * (Mathf.Clamp(off, gap - 0.03f, gap) - off);
            }
            doorAngle = Mathf.MoveTowards(doorAngle, doorOpen ? 105f : 0f, 260f * Time.deltaTime);
            if (door != null) door.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            // Viaja preso ao piso da caixa. Segue em vez de virar filho: assim nenhum sistema que varre os filhos da Izzy leva o gato junto.
            var cat = CatPartner.InCarrier;
            if (cat != null) cat.transform.SetPositionAndRotation(seat.position, seat.rotation);
        }
    }
}
