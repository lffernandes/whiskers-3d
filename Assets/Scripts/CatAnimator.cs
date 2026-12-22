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
        [Tooltip("Pose pedida por quem controla o gato (HouseCat): -1 = automatico. 0 em pe, 1 sentado, 2 deitado, 3 agachado.")]
        public int poseOverride = -1;

        StreetCat cat;
        Animator anim;
        Vector3 lastPos;
        float speed, stillFor;
        float nextActionAt, actionResetAt;

        void Start()
        {
            cat = GetComponent<StreetCat>();
            anim = GetComponentInChildren<Animator>();
            lastPos = transform.position;
            nextActionAt = Time.time + Random.Range(6f, 12f);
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
            if (poseOverride >= 0) pose = poseOverride;
            if (Time.time >= actionResetAt && actionResetAt > 0f)
            {
                anim.SetInteger("Action", 0);
                actionResetAt = 0f;
            }
            if (!moving && stillFor > 3.5f && Time.time >= nextActionAt &&
                (cat == null || cat.CurrentState == StreetCat.State.Idle) && pose != 3)
            {
                PlayAction(Random.Range(1, 4)); // higiene, brincadeira de pata ou miado
                nextActionAt = Time.time + Random.Range(9f, 17f);
            }
            anim.SetFloat("Speed", speed, 0.1f, dt);
            anim.SetInteger("Pose", pose);
        }

        public void PlayAction(int action)
        {
            if (anim == null || action < 1 || action > 4) return;
            anim.SetInteger("Action", action);
            actionResetAt = Time.time + (action == 1 ? 2.55f : action == 2 ? 1.8f : action == 3 ? 1.55f : 1.65f);
        }
    }
}
