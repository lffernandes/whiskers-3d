using UnityEngine;

namespace Whiskers
{
    // Objeto que so existe em certos periodos (gato noturno, tutora que dorme). GameTime chama Refresh.
    public class PeriodAvailability : MonoBehaviour
    {
        public bool manha = true, tarde = true, noite = true;

        public bool AvailableIn(GameTime.Period p) => p == GameTime.Period.Manha ? manha : p == GameTime.Period.Tarde ? tarde : noite;

        public void Refresh(GameTime.Period p)
        {
            // Gato que ja esta com a Izzy (ou entregue) nao some nem reaparece pelo relogio.
            var cat = GetComponent<StreetCat>();
            if (cat != null && cat.CurrentState >= StreetCat.State.Captured) return;
            gameObject.SetActive(AvailableIn(p));
        }
    }
}
