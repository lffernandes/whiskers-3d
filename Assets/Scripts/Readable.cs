using UnityEngine;

namespace Whiskers
{
    // Placa que a Izzy le: chega perto, E abre o texto; E, Esc ou Fechar fecha.
    public class Readable : MonoBehaviour
    {
        public float radius = 2.2f;
        public string title = "Placa";
        [TextArea] public string text;

        Izzy izzy;
        Ui.Prompt prompt;
        Ui.Screen screen;

        void Start() => izzy = FindAnyObjectByType<Izzy>();

        bool Near => izzy != null && Vector3.Distance(Flat(izzy.transform.position), Flat(transform.position)) <= radius;

        void Update()
        {
            if (izzy == null) return;
            if (screen != null && screen.Visible) { if (Time.frameCount != openFrame && Controls.Confirm) Open(false); return; }
            if (!izzy.Frozen && Near && izzy.UseInteract()) Open(true);
        }

        int openFrame;
        void Open(bool on)
        {
            openFrame = Time.frameCount;
            if (screen == null)
            {
                screen = Ui.NewScreen("chat_bubble", title, () => Open(false));
                Ui.Text(text, "body", screen.body).style.whiteSpace = UnityEngine.UIElements.WhiteSpace.Normal;
            }
            screen.Show(on);
            izzy.Frozen = on;
        }

        void LateUpdate()
        {
            prompt ??= new Ui.Prompt();
            if (!Near || izzy.Frozen) { prompt.Hide(); return; }
            prompt.Set(transform.position + Vector3.up * 1.6f, "chat_bubble", "Ler");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
