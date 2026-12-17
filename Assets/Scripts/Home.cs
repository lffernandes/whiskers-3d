using UnityEngine;

namespace Whiskers
{
    // Porta da casa da Izzy: E pra dormir e avancar pro proximo dia (GDD §8.2 regra 1, §15.1 Dormir).
    // De manha ainda e' cedo; fim da noite na rua leva a Izzy pra casa sozinha (fail-soft §10.2).
    public class Home : MonoBehaviour
    {
        public float radius = 2f;

        Izzy izzy;

        void Start() => izzy = FindAnyObjectByType<Izzy>();

        bool Near => izzy != null && Vector3.Distance(Flat(izzy.transform.position), Flat(transform.position)) <= radius;

        // Gato no colo precisando de cuidado tem prioridade sobre dormir (GDD §8.1 passo 3, em casa).
        StreetCat CatNeedingCare()
        {
            foreach (var c in FindObjectsByType<StreetCat>())
                if (c.CurrentState == StreetCat.State.Captured && !c.Healthy) return c;
            return null;
        }

        void Update()
        {
            if (izzy == null || izzy.Frozen || !izzy.InteractPressed || !Near) return;
            var needy = CatNeedingCare();
            var care = izzy.GetComponent<CareMenu>();
            if (needy != null && care != null) { care.Open(needy); return; }
            if (GameTime.Instance.Current == GameTime.Period.Manha) { Say("Ainda e cedo pra dormir."); return; }
            Sleep(false);
        }

        public void Sleep(bool exhausted)
        {
            if (exhausted)
            {
                // Volta pra porta; gato que estava seguindo vem junto.
                var cc = izzy.GetComponent<CharacterController>();
                cc.enabled = false;
                izzy.transform.position = transform.position + transform.forward * 1.2f;
                cc.enabled = true;
                foreach (var c in FindObjectsByType<StreetCat>())
                    if (c.CurrentState == StreetCat.State.Captured) c.transform.position = izzy.transform.position + Vector3.right;
            }
            GameTime.Instance.SkipToMorning();
            Say(exhausted ? $"A Izzy ficou cansada e voltou pra casa. Dia {GameTime.Instance.Day}, manha."
                          : $"Boa noite! Dia {GameTime.Instance.Day}, manha.");
        }

        void Say(string text)
        {
            var phone = izzy.GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(text);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void OnGUI()
        {
            if (!Near || izzy.Frozen || GameTime.Instance == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            var s = cam.WorldToScreenPoint(transform.position + Vector3.up * 2f);
            if (s.z < 0f) return;
            var needy = CatNeedingCare();
            string label = needy != null ? $"[E] Cuidar da {needy.catName}" : GameTime.Instance.Current == GameTime.Period.Manha ? "Casa" : "[E] Dormir";
            GUI.Label(new Rect(s.x - 90f, Screen.height - s.y - 11f, 180f, 22f), label, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
        }
    }
}
