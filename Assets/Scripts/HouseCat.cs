using UnityEngine;

namespace Whiskers
{
    // Gato da casa da Izzy (Theo, Gael, Heitor, Graveto): passeia pelo quintal, para, senta e deita.
    // Nao e' resgatavel (sem StreetCat); o CatAnimator so le a velocidade.
    public class HouseCat : MonoBehaviour
    {
        public Bounds yard;              // area do quintal (mundo)
        public float speed = 0.7f;
        public Vector2 restSeconds = new(3f, 12f);

        Vector3 goal;
        float restUntil;

        void Start() => Pick();

        void Pick()
        {
            goal = new Vector3(Random.Range(yard.min.x, yard.max.x), transform.position.y, Random.Range(yard.min.z, yard.max.z));
            restUntil = Time.time + Random.Range(restSeconds.x, restSeconds.y);
        }

        void Update()
        {
            if (Time.time < restUntil) return;
            var to = goal - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.1f) { Pick(); return; }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 6f * Time.deltaTime);
            transform.position += to.normalized * Mathf.Min(speed * Time.deltaTime, to.magnitude);
        }
    }
}
