using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Algo que a Izzy pode "Ver" (estatua, gatos): chega perto, V, e a camera enquadra e gira em volta (ViewMode).
    public class Viewable : MonoBehaviour
    {
        public static readonly List<Viewable> All = new();

        public string title;
        public float radius = 2.6f;          // ate onde aparece o "[V] Ver"
        public float focusHeight = 0.35f;    // altura do ponto que a camera olha
        public float viewDistance = 2.4f;    // distancia da camera no enquadramento
        public float viewPitch = 24f;       // de cima o bastante pra passar por cima de casinha e canteiro

        public Vector3 Focus => transform.position + Vector3.up * focusHeight;
        public StreetCat Cat => GetComponent<StreetCat>();

        public string Title
        {
            get
            {
                var c = Cat;
                return c != null ? c.catName : string.IsNullOrEmpty(title) ? name : title;
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // Gato na caixa ou entregue nao aparece pra ver.
        public bool Available
        {
            get
            {
                if (CatPartner.InCarrier != null && CatPartner.InCarrier.gameObject == gameObject) return false;
                var c = Cat;
                return c == null || c.CurrentState is StreetCat.State.Idle or StreetCat.State.Alert or StreetCat.State.Sheltered;
            }
        }

        public static Viewable Nearest(Vector3 from)
        {
            Viewable best = null;
            float bd = float.MaxValue;
            foreach (var v in All)
            {
                if (!v.Available) continue;
                var d = v.transform.position - from; d.y = 0f;
                float m = d.magnitude;
                if (m <= v.radius && m < bd) { bd = m; best = v; }
            }
            return best;
        }
    }
}
