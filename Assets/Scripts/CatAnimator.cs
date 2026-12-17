using UnityEngine;

namespace Whiskers
{
    // Liga o comportamento do StreetCat as animacoes do gato cozy: velocidade real do movimento
    // e uma pose quando parado (sentar, depois deitar; alerta agachado com pouca confianca).
    public class CatAnimator : MonoBehaviour
    {
        public float sitAfter = 3f;
        public float lieAfter = 14f;
        [Tooltip("Abaixo desta Confianca, com a Izzy perto, o gato fica agachado em alerta.")]
        public float alertBelowTrust = 30f;

        StreetCat cat;
        Animator anim;
        Vector3 lastPos;
        float speed, stillFor;

        void Start()
        {
            cat = GetComponent<StreetCat>();
            anim = GetComponentInChildren<Animator>();
            lastPos = transform.position;
        }

        void Update()
        {
            if (anim == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            speed = Mathf.Lerp(speed, d.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            bool moving = speed > 0.08f;
            stillFor = moving ? 0f : stillFor + dt;

            int pose = 0;
            if (!moving)
            {
                if (cat != null && cat.CurrentState == StreetCat.State.Alert && cat.Trust < alertBelowTrust) pose = 3;
                else if (stillFor > lieAfter && (cat == null || cat.CurrentState == StreetCat.State.Idle)) pose = 2;
                else if (stillFor > sitAfter) pose = 1;
            }
            anim.SetFloat("Speed", speed, 0.1f, dt);
            anim.SetInteger("Pose", pose);
        }
    }
}
