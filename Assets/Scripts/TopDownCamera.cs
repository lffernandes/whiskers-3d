using UnityEngine;

namespace Whiskers
{
    // Camera em tres quartos seguindo a Izzy (referencia de genero: Cozy Grove): baixa e perto o bastante
    // pra ver a frente das casas, das arvores e o rosto da Izzy e dos gatos, sem perder o mapa ao redor.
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
        public float smooth = 6f;

        void LateUpdate()
        {
            if (target == null) return;
            var at = target.position;
            at.y = horizonZone.center.y;
            k = Mathf.MoveTowards(k, horizonZone.Contains(at) ? 1f : 0f, Time.deltaTime * 0.8f);
            float e = Mathf.SmoothStep(0f, 1f, k);
            var rot = Quaternion.Euler(Mathf.Lerp(pitch, horizonPitch, e), Mathf.LerpAngle(0f, horizonYaw, e), 0f);
            var goal = target.position + Vector3.up * lookHeight - rot * Vector3.forward * Mathf.Lerp(distance, horizonDistance, e);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, goal, smooth * Time.deltaTime), Quaternion.Slerp(transform.rotation, rot, smooth * Time.deltaTime));
        }
    }
}
