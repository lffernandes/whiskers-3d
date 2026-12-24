using UnityEngine;

namespace Whiskers
{
    // Casca de uma construcao, com ou sem interior: diz se ela esta entre a camera e a Izzy.
    // A TopDownCamera abre entao a casa (com interior) ou deixa a construcao translucida (sem interior).
    public class HouseShell : MonoBehaviour
    {
        [Tooltip("Paredes e telhado, em coordenadas locais. Toldo e placa ficam de fora: na porta eles nao a tapam.")]
        public Bounds shell;
        Interior interior;
        /// <summary>Nulo: nao da para entrar, e a construcao fica translucida inteira, como arvore.</summary>
        public Interior Interior => interior;

        /// <summary>As pecas da construcao em si. Cerca, calcada, caixote e planta do lote ficam de fora.</summary>
        public Renderer[] Body() => System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r =>
        {
            if (r is not MeshRenderer || r.sharedMaterial == null || r.sharedMaterial.IsKeywordEnabled("_VERTEX_COLOR")) return false;
            var c = transform.InverseTransformPoint(r.bounds.center);
            var b = shell;
            b.Expand(c.y > 1f ? new Vector3(1.4f, 4f, 1.4f) : new Vector3(0.2f, 1f, 0.2f));   // no alto entram toldo, placa e chamine
            return b.Contains(c);
        });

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
