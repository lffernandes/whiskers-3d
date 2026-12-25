using UnityEngine;

namespace Whiskers
{
    // Voz e corpo de um gato: ronrom, miado, respiracao, patas. Cada um tem o seu timbre (GDD §19.1); o som sai do gato e some com a distancia.
    // Ninguem mia toda hora: ha um descanso geral entre vozes, e o miado a toa so sai perto da Izzy e nem sempre.
    [RequireComponent(typeof(CatAnimator))]
    public class CatVoice : MonoBehaviour
    {
        /// <summary>Miado, ronrom, tom e o quanto puxa conversa (0 a 1).</summary>
        public static (string meow, string purr, float pitch, float chat) Of(string cat) => cat switch
        {
            "Theo" => ("miado_curto", "ronrom_b", 0.94f, 0.15f),       // preguicoso
            "Gael" => ("miado_pedido", "ronrom_b", 1f, 0.7f),          // carente
            "Heitor" => ("miado_grave", "ronrom_a", 0.95f, 0.1f),      // ranzinza
            "Graveto" => ("miado_filhote", "ronrom_c", 1.04f, 0.75f),  // o terror da casa
            "Mel" => ("miado_curto", "ronrom_a", 1.06f, 0.35f),
            "Fumaça" => ("miado_pedido", "ronrom_c", 1.05f, 0.4f),
            "Bolacha" => ("miado_grave", "ronrom_b", 1.03f, 0.3f),
            "Tigrinho" => ("miado_filhote", "ronrom_c", 0.97f, 0.5f),
            _ => ("miado_curto", "ronrom_a", 1f, 0.35f),
        };

        CatAnimator poser;
        Izzy izzy;
        AudioSource purr, breath;
        (string meow, string purr, float pitch, float chat) who;
        float walked;
        Vector3 last;
        static float quietUntil, idleAgain;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => quietUntil = idleAgain = 0f;

        float Far => izzy != null ? Vector3.Distance(izzy.transform.position, transform.position) : 99f;

        void Start()
        {
            poser = GetComponent<CatAnimator>();
            izzy = FindAnyObjectByType<Izzy>();
            who = Of(GetComponent<CatPartner>().Name);
            last = transform.position;
        }

        /// <summary>Uma vocalizacao por vez no bairro (answer: reacao a Izzy, sai mesmo assim): "trinado", "bufo", "resmungo" ou, sem nome, o miado dele.</summary>
        public void Say(string sound = null, float volume = 0.6f, bool answer = false)
        {
            if (!answer && Time.time < quietUntil || Far > 12f) return;
            quietUntil = Time.time + 1.8f;
            Sound.Play(sound ?? who.meow, volume, this, who.pitch, 0.5f, Sound.Group.Voz);
        }

        /// <summary>Miado a toa (clipe Meow): a boca abre de qualquer jeito, a voz so as vezes.</summary>
        public void Idle()
        {
            if (Time.time < idleAgain || Far > 7f || Random.value > who.chat) return;
            idleAgain = Time.time + Random.Range(14f, 26f);
            Say(null, 0.4f);
        }

        void Update()
        {
            int pose = poser.Pose;
            Sound.Loop(ref purr, who.purr, pose == 6 || Time.time < purrUntil ? 0.7f : 0f, 0.9f, this, Sound.Group.Voz, who.pitch);
            Sound.Loop(ref breath, "respira", pose == 2 && Far < 2.4f ? 0.16f : 0f, 1.5f, this, Sound.Group.Voz, who.pitch);
            var d = transform.position - last; d.y = 0f; last = transform.position;
            if (poser.poseOverride == 10 || d.magnitude > 0.5f || Far > 6f) return;   // na caixa quem anda e a Izzy
            walked += d.magnitude;
            if (walked < 0.21f) return;
            walked = 0f;
            Sound.Play(Footsteps.Under(transform.position) == Footsteps.Surface.Grama ? "patas_grama" : "patas", 0.14f, this);
        }

        float purrUntil;
        public void PurrFor(float seconds) => purrUntil = Time.time + seconds;
        void OnDisable() { if (purr != null) Destroy(purr.gameObject); if (breath != null) Destroy(breath.gameObject); }
    }
}
