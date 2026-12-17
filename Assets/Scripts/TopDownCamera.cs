using UnityEngine;

namespace Whiskers
{
    // Camera alta seguindo a Izzy, angulo do fluxo de referencia (rewind02): quase de cima.
    public class TopDownCamera : MonoBehaviour
    {
        public Transform target;
        public float pitch = 65f;
        public float distance = 22f;
        public float smooth = 6f;

        void LateUpdate()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, 0f, 0f);
            var goal = target.position - rot * Vector3.forward * distance;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, goal, smooth * Time.deltaTime), rot);
        }
    }
}
