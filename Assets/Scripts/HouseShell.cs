using UnityEngine;

namespace Whiskers
{
    // Casca de uma construcao, com ou sem interior: diz se ela esta entre a camera e a Izzy.
    // A TopDownCamera abre entao o recorte em tudo que esta debaixo desta raiz.
    public class HouseShell : MonoBehaviour
    {
        [Tooltip("Paredes e telhado, em coordenadas locais. Toldo e placa ficam de fora: na porta eles nao a tapam.")]
        public Bounds shell;
        Interior interior;

        void Awake() => interior = GetComponent<Interior>();

        public bool Hides(Vector3 eye, Vector3 feet)
        {
            if (interior != null && interior.IzzyInside) return false;   // dentro, quem abre a casa e o Interior
            var a = transform.InverseTransformPoint(eye);
            foreach (float up in new[] { 0.35f, 0.95f, 1.55f })   // perna, peito, cabeca
            {
                var b = transform.InverseTransformPoint(feet + Vector3.up * up);
                if (shell.IntersectRay(new Ray(a, b - a), out float d) && d < Vector3.Distance(a, b)) return true;
            }
            return false;
        }
    }
}
