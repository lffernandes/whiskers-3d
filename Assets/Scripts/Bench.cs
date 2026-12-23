using UnityEngine;

namespace Whiskers
{
    // Banco da praca: E senta, andar levanta. A frente do banco e o +z; a acao em si e do Interactions (SitFlow).
    [DefaultExecutionOrder(-5)]   // encostada nele, ganha o E da placa ao lado; gato por perto ganha do banco
    public class Bench : MonoBehaviour
    {
        public float radius = 0.95f;

        Izzy izzy;
        Ui.Prompt prompt;

        void Start() => izzy = FindAnyObjectByType<Izzy>();

        bool Near { get { if (izzy == null || InteractionWheel.Target != null) return false; var d = izzy.transform.position - transform.position; d.y = 0f; return d.magnitude <= radius && Vector3.Dot(d, transform.forward) > -0.2f; } }

        void Update()
        {
            if (Near && !izzy.Busy && izzy.UseInteract()) izzy.GetComponent<Interactions>().Sit(this);
        }

        void LateUpdate()
        {
            prompt ??= new Ui.Prompt();
            if (Near && !izzy.Frozen) prompt.Set(transform.position + Vector3.up * 1.1f, "home", "Sentar"); else prompt.Hide();
        }

        void OnDisable() => prompt?.Hide();
    }
}
