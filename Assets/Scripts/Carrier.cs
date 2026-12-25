using System.Collections;
using UnityEngine;

namespace Whiskers
{
    // Caixa de transporte: e a mochila dela. Vestida, vai presa no CarrierSocket (osso das costas) no lugar da mochila de couro,
    // e mexe junto com o tronco; durante a acao fica apoiada no chao.
    // Quem diz se ela existe e esta equipada e o Inventory; quem esta dentro e o CatPartner.InCarrier.
    [DefaultExecutionOrder(950)]   // depois do Animator e do CatBody, antes das molas do pelo
    public class Carrier : MonoBehaviour
    {
        public Transform door;
        public Transform seat;     // piso, no meio; +z aponta pra porta

        /// <summary>Volume em que o cabelo pousa (HairSpring), no espaco da caixa. A frente (-z) encosta nas costas.</summary>
        public static readonly Bounds Volume = new(new Vector3(0f, 0.215f, 0.018f), new Vector3(0.46f, 0.43f, 0.524f));

        Transform socket, bag;   // bag: osso da mochila de couro (e do chaveiro), que some enquanto a caixa esta vestida
        Izzy izzy;
        float doorAngle;
        bool doorOpen;
        Coroutine flying;

        public bool OnBack => transform.parent == socket;

        void Awake()
        {
            socket = transform.parent; izzy = GetComponentInParent<Izzy>();
            foreach (var t in izzy.GetComponentsInChildren<Transform>(true)) if (t.name == "Mochila") bag = t;
        }

        // Desligada no meio do caminho (quebrou, foi guardada): volta inteira pro lugar.
        void OnDisable()
        {
            flying = null;
            if (bag != null) bag.localScale = Vector3.one;
            doorOpen = false; doorAngle = 0f;
            if (door != null) door.localRotation = Quaternion.identity;
        }
        void OnEnable()
        {
            if (bag != null) bag.localScale = Vector3.one * 1e-4f;
            if (socket != null && !OnBack) Dock();
        }

        public Vector3 Entry => seat.position + Flat(seat.forward) * 0.72f;
        /// <summary>Altura das patas: chao fora da caixa, piso dentro, rampa curta na soleira.</summary>
        public float FloorAt(Vector3 p)
        {
            float outside = Vector3.Dot(p - seat.position, Flat(seat.forward));
            return Mathf.Lerp(seat.position.y, transform.position.y, Mathf.InverseLerp(0.17f, 0.55f, outside));
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

        public void Door(bool open) { if (doorOpen != open) Sound.Play(open ? "grade_abre" : "grade_fecha", 0.45f, this); doorOpen = open; }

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

        /// <summary>Giro da caixa em volta da Izzy (graus, 0 = na frente dela, 90 = direita): vai sempre pela direita, com a porta pra fora.
        /// Pelo caminho mais curto (Slerp) meia volta podia sair pela esquerda enquanto a caixa passava pela direita.</summary>
        public static float Around(float from, float to, float u) => Mathf.Lerp(Mathf.Repeat(from + 90f, 360f) - 90f, Mathf.Repeat(to + 90f, 360f) - 90f, u);
        static float YawOf(Quaternion q) { var f = q * Vector3.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }

        // Arco pelo lado direito da Izzy, sem passar por dentro dela.
        IEnumerator Fly(System.Func<(Vector3 pos, Quaternion rot)> goal, float seconds)
        {
            var p0 = transform.position; var r0 = transform.rotation;
            float y0 = YawOf(Quaternion.Inverse(izzy.transform.rotation) * r0);
            var tilt0 = Quaternion.Euler(0f, -y0, 0f) * Quaternion.Inverse(izzy.transform.rotation) * r0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds; u = Ease.InOut(u);
                var (p1, r1) = goal();
                var turn = izzy.transform.rotation;
                float y1 = YawOf(Quaternion.Inverse(turn) * r1);
                var tilt1 = Quaternion.Euler(0f, -y1, 0f) * Quaternion.Inverse(turn) * r1;
                var side = izzy.transform.position + izzy.transform.right * 0.75f + Vector3.up * Mathf.Lerp(p0.y, p1.y, 0.5f) + Vector3.up * (0.1f - izzy.transform.position.y);
                transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(p0, side, u), Vector3.Lerp(side, p1, u), u), turn * Quaternion.Euler(0f, Around(y0, y1, u), 0f) * Quaternion.Slerp(tilt0, tilt1, u));
                yield return null;
            }
            var (p, r) = goal();
            transform.SetPositionAndRotation(p, r);
        }

        void LateUpdate()
        {
            doorAngle = Mathf.MoveTowards(doorAngle, doorOpen ? 105f : 0f, 260f * Time.deltaTime);
            if (door != null) door.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            // Viaja preso ao piso da caixa. Segue em vez de virar filho: assim nenhum sistema que varre os filhos da Izzy leva o gato junto.
            var cat = CatPartner.InCarrier;
            if (cat != null) cat.transform.SetPositionAndRotation(seat.position, seat.rotation);
        }
    }
}
