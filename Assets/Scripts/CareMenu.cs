using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Tela de cuidado (GDD §8.1 passo 3 Tratar, §15.1 "Cuidado do gato", §16.4 mini-games de cuidado).
    // Aberta pela porta de casa com um gato no colo. Cada cuidado = segurar o botao ate encher (bom pra toque).
    // shortcut: segurar so com mouse/toque (GUI.RepeatButton), sem gamepad; trocar quando a UI sair do OnGUI.
    public class CareMenu : MonoBehaviour
    {
        public float holdSeconds = 2f;

        public bool IsOpen => cat != null;

        Izzy izzy;
        StreetCat cat;
        float progress;
        string doing;

        void Awake() => izzy = GetComponent<Izzy>();

        public void Open(StreetCat c)
        {
            cat = c;
            progress = 0f;
            doing = null;
            izzy.Frozen = true;
        }

        public void Close()
        {
            cat = null;
            izzy.Frozen = false;
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        // Aplica o cuidado direto (usado ao completar o segurar; tambem serve pra teste automatico).
        public void Apply(string action)
        {
            if (action == "banho") cat.Clean();
            else if (action == "curativo") cat.Heal();
            Debug.Log($"[Care] {cat.catName}: {action} -> {cat.HealthLabel}");
            if (cat.Healthy) Close();
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            float w = 420f, h = 260f;
            var panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            GUI.color = new Color(0.24f, 0.21f, 0.25f);
            GUI.DrawTexture(new Rect(panel.x - 6f, panel.y - 6f, w + 12f, h + 12f), Texture2D.whiteTexture);
            GUI.color = new Color(0.98f, 0.96f, 0.92f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var dark = new GUIStyle(GUI.skin.label) { normal = { textColor = new Color(0.2f, 0.18f, 0.22f) }, wordWrap = true };
            GUI.Label(new Rect(panel.x + 16f, panel.y + 12f, w - 32f, 26f), $"<b>Cuidar da {cat.catName}</b>  ({cat.HealthLabel})", new GUIStyle(dark) { richText = true, fontSize = 16 });
            GUI.Label(new Rect(panel.x + 16f, panel.y + 40f, w - 32f, 22f), "Segure o botao ate encher.", dark);

            float y = panel.y + 74f;
            if (cat.dirty) y = HoldButton(new Rect(panel.x + 16f, y, w - 32f, 56f), "Dar banho", "banho");
            if (!IsOpen) return; // ultimo cuidado completou e fechou a tela
            if (cat.hurt) y = HoldButton(new Rect(panel.x + 16f, y, w - 32f, 56f), "Fazer curativo", "curativo");
            if (!IsOpen) return;

            if (GUI.Button(new Rect(panel.x + w - 116f, panel.y + h - 44f, 100f, 32f), "Fechar")) Close();
        }

        float HoldButton(Rect r, string label, string action)
        {
            // RepeatButton fica true enquanto pressionado; soltar no meio zera (paciencia, tom cozy).
            bool held = GUI.RepeatButton(r, label);
            if (Event.current.type == EventType.Repaint)
            {
                if (held && (doing == null || doing == action))
                {
                    doing = action;
                    progress += Time.unscaledDeltaTime / holdSeconds;
                    if (progress >= 1f) { progress = 0f; doing = null; Apply(action); }
                }
                else if (!held && doing == action) { doing = null; progress = 0f; }
            }
            if (doing == action)
            {
                GUI.color = new Color(0.45f, 0.8f, 0.4f, 0.6f);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 8f, r.width * progress, 8f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            return r.yMax + 10f;
        }
    }
}
