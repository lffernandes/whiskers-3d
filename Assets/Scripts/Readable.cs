using UnityEngine;
using UnityEngine.InputSystem;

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
            var kb = Keyboard.current;
            if (screen != null && screen.Visible)
            {
                bool e = kb != null && kb.eKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
                if (e || kb != null && kb.escapeKey.wasPressedThisFrame) Open(false);
                return;
            }
            if (!izzy.Frozen && izzy.InteractPressed && Near) Open(true);
        }

        void Open(bool on)
        {
            if (screen == null)
            {
                screen = Ui.NewScreen("chat_bubble", title);
                Ui.Text(text, "body", screen.body).style.whiteSpace = UnityEngine.UIElements.WhiteSpace.Normal;
                Ui.Key("E", screen.foot);
                Ui.Text("fechar", "caption grow", screen.foot);
                Ui.Btn("close", "Fechar", () => Open(false), "", screen.foot);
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
