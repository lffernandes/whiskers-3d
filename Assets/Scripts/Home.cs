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

        // Gato no colo com ferimento leve tem prioridade sobre dormir (GDD §8.1 passo 3, em casa).
        // Sujo ou doente nao se trata em casa: pet shop / veterinario.
        StreetCat CatNeedingCare()
        {
            var c = StreetCat.Carried();
            return c != null && CareMenu.CanTreat(CareMenu.Place.Casa, c) ? c : null;
        }

        void Update()
        {
            if (izzy == null || izzy.Frozen || !izzy.InteractPressed || !Near) return;
            var needy = CatNeedingCare();
            var care = izzy.GetComponent<CareMenu>();
            if (needy != null && care != null) { care.Open(needy, CareMenu.Place.Casa); return; }
            if (GameTime.Instance.Current == GameTime.Period.Manha) { Say("Ainda é cedo pra dormir."); return; }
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
            var dia = $"{GameTime.WeekDay(GameTime.Instance.Day)}, dia {GameTime.Instance.Day}";
            Say(exhausted ? $"A Izzy ficou cansada e voltou pra casa. {dia}, manhã."
                          : $"Boa noite! {dia}, manhã.");
        }

        void Say(string text)
        {
            var phone = izzy.GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(text, "bedtime");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        Ui.Prompt prompt;

        void LateUpdate()
        {
            prompt ??= new Ui.Prompt();
            if (!Near || izzy.Frozen || GameTime.Instance == null) { prompt.Hide(); return; }
            var needy = CatNeedingCare();
            var at = transform.position + Vector3.up * 2.2f;
            if (needy != null) prompt.Set(at, "pets", $"Cuidar da {needy.catName}");
            else if (GameTime.Instance.Current == GameTime.Period.Manha) prompt.Set(at, "home", "Casa", false);
            else prompt.Set(at, "bedtime", "Dormir");
        }
    }
}
