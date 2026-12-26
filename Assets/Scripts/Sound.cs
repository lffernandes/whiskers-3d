using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Whiskers
{
    // Dono unico do som: musica, ambiente, efeitos, interface e vozes dos gatos (docs/audio.md).
    // Nasce antes da primeira cena e sobrevive as trocas, por isso a musica nao recomeca. Os grupos do Mixer so guardam o volume
    // do jogador; fades e abaixamentos (conversa, frase musical, pausa) ficam aqui, em cada fonte.
    // Variacoes: "nome_1", "nome_2"... em Resources/Sfx tocam por "nome", sorteadas sem repetir a ultima.
    [DefaultExecutionOrder(900)]   // ouve o quadro ja resolvido
    public class Sound : MonoBehaviour
    {
        public enum Group { Musica, Ambiente, Efeitos, Interface, Voz }

        static Sound me;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => me = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Som");
            DontDestroyOnLoad(go);
            me = go.AddComponent<Sound>();
        }

        AudioMixer mixer;
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[5];
        readonly Dictionary<string, List<AudioClip>> sets = new();
        readonly Dictionary<string, int> lastPick = new();
        readonly Dictionary<(string, int), float> lastAt = new();
        readonly AudioSource[] pool = new AudioSource[20];
        int next;
        AudioSource ui, phrase;

        void Awake()
        {
            gameObject.AddComponent<AudioListener>();
            SceneManager.sceneLoaded += OnScene;
            mixer = Resources.Load<AudioMixer>("Mixer");
            for (int i = 0; i < groups.Length; i++) groups[i] = mixer.FindMatchingGroups(((Group)i).ToString())[0];
            foreach (var c in Resources.LoadAll<AudioClip>("Sfx"))
            {
                var key = KeyOf(c.name);
                if (!sets.TryGetValue(key, out var l)) sets[key] = l = new List<AudioClip>();
                l.Add(c);
            }
            for (int i = 0; i < pool.Length; i++) pool[i] = Source("Efeito", Group.Efeitos);
            ui = Source("Interface", Group.Interface); ui.ignoreListenerPause = true;
            phrase = Source("Frase", Group.Musica); phrase.ignoreListenerPause = true;
            Mix();
        }

        void OnDestroy() { SceneManager.sceneLoaded -= OnScene; AudioListener.pause = false; }

        /// <summary>"patinha_3" pertence a "patinha".</summary>
        public static string KeyOf(string clip)
        {
            int i = clip.LastIndexOf('_');
            return i > 0 && int.TryParse(clip[(i + 1)..], out _) ? clip[..i] : clip;
        }

        AudioSource Source(string name, Group g)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false; s.dopplerLevel = 0f; s.outputAudioMixerGroup = groups[(int)g];
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1.5f; s.maxDistance = 14f; s.spread = 60f;
            return s;
        }

        // Quem ouve e a Izzy, virada como a camera: a 22 m de altura todo som posicional sumiria.
        void OnScene(Scene scene, LoadSceneMode mode)
        {
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) if (l.gameObject != gameObject) l.enabled = false;
            izzy = FindAnyObjectByType<Izzy>();
            rooms = FindObjectsByType<Interior>();
            var p = GameObject.Find("Praca dos Gatos");
            plaza = p != null ? p.transform.position : null;
            coast = scene.name == Worlds.City ? new Vector3(46f, 30f, 0f) : scene.name == SaveGame.Game ? new Vector3(25.5f, 42f, 1f) : new Vector3(40f, 40f, 0f);
            foreach (var b in birds) b.at = Time.time + Random.Range(b.min * 0.3f, b.max);
            scenery = scene.name;
            place = null;
        }

        // ================= efeitos =================
        /// <summary>Toca um efeito, com variacao sorteada. O mesmo nome no mesmo dono dentro de "gap" segundos conta uma vez so.</summary>
        public static AudioSource Play(string name, float volume = 1f, Component at = null, float pitch = 1f, float gap = 0.06f, Group group = Group.Efeitos)
            => me != null && me.sets.TryGetValue(name, out var set) ? me.Shot(name, set, volume, at, pitch, gap, group) : null;

        /// <summary>Passo da Izzy (Footsteps traz os clipes do piso).</summary>
        public static AudioSource Play(string name, List<AudioClip> set, float volume, float pitch) => me != null && set.Count > 0 ? me.Shot(name, set, volume, null, pitch, 0.1f, Group.Efeitos) : null;

        AudioSource Shot(string name, List<AudioClip> set, float volume, Component at, float pitch, float gap, Group group)
        {
            var key = (name, at != null ? at.GetInstanceID() : 0);
            if (lastAt.TryGetValue(key, out var t) && Time.unscaledTime - t < gap) return null;
            lastAt[key] = Time.unscaledTime;
            AudioSource s = null;
            for (int i = 0; i < pool.Length && s == null; i++) { next = (next + 1) % pool.Length; if (!pool[next].isPlaying) s = pool[next]; }
            if (s == null) return null;   // vinte sons de uma vez: mais um nao faria falta
            s.clip = Pick(name, set);
            s.volume = volume; s.pitch = pitch * Random.Range(0.96f, 1.04f);
            s.outputAudioMixerGroup = groups[(int)group];
            s.spatialBlend = at != null ? 1f : 0f;
            s.transform.position = at != null ? at.transform.position : transform.position;
            s.Play();
            return s;
        }

        AudioClip Pick(string name, List<AudioClip> set)
        {
            int last = lastPick.TryGetValue(name, out var l) ? l : -1;
            int k = Another(set.Count, last, Random.value);
            lastPick[name] = k;
            return set[k];
        }

        /// <summary>Sorteio que nunca repete o ultimo (r de 0 a 1).</summary>
        public static int Another(int count, int last, float r)
        {
            if (count < 2 || last < 0) return Mathf.Min((int)(r * count), count - 1);
            int k = Mathf.Min((int)(r * (count - 1)), count - 2);
            return k >= last ? k + 1 : k;
        }

        /// <summary>Som continuo: chame todo quadro com o volume desejado; ele entra, segue o dono e sai suave. Some sozinho em zero.</summary>
        public static void Loop(ref AudioSource s, string name, float goal, float seconds, Component at = null, Group group = Group.Ambiente, float pitch = 1f)
        {
            if (me == null) return;
            if (s == null)
            {
                if (goal <= 0f || !me.sets.TryGetValue(name, out var set)) return;
                s = me.Source(name, group);
                s.clip = me.Pick(name, set); s.loop = true; s.volume = 0f; s.pitch = pitch;
                s.spatialBlend = at != null ? 1f : 0f;
                s.ignoreListenerPause = group == Group.Ambiente;
                s.time = Random.value * s.clip.length * 0.9f;   // dois iguais nunca andam juntos
                s.Play();
            }
            if (at != null) s.transform.position = at.transform.position;
            s.volume = Mathf.MoveTowards(s.volume, goal, Step / Mathf.Max(seconds, 0.01f));
            if (s.volume <= 0f && goal <= 0f) { Destroy(s.gameObject); s = null; }
        }

        static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // quadro longo de carregamento nao vira salto de volume

        // ================= interface =================
        // Um aperto pode focar, confirmar, fechar uma tela e abrir outra no mesmo quadro: so o mais importante soa.
        static readonly string[] Rank = { "ui_foco", "ui_ok", "ui_aba", "ui_fecha", "ui_abre", "ui_volta", "ui_item", "ui_nao", "ui_loja", "ui_diario", "ui_mochila", "ui_moedas" };
        string asked;
        float quietFocus;

        public static void Ui(string name)
        {
            if (me == null || Loading.Busy) return;
            if (System.Array.IndexOf(Rank, name) >= System.Array.IndexOf(Rank, me.asked)) me.asked = name;
        }

        /// <summary>Aviso do topo da tela. Dois juntos soam como um.</summary>
        public static void Notice() { if (me != null) Play("ui_aviso", 0.35f, gap: 1.2f, group: Group.Interface); }

        void PlayUi()
        {
            if (asked == null) return;
            var name = asked; asked = null;
            bool focus = name == "ui_foco";
            if (focus && Time.unscaledTime < quietFocus) return;   // o foco que a tela nova poe sozinha nao foi o jogador
            quietFocus = Time.unscaledTime + (focus ? 0.05f : 0.2f);
            if (sets.TryGetValue(name, out var set)) ui.PlayOneShot(Pick(name, set), focus ? 0.45f : 0.8f);
        }

        // ================= frases musicais =================
        /// <summary>Frase curta do tema por cima da musica, que abaixa enquanto ela toca. "every": descanso minimo desta frase.</summary>
        public static void Motif(string name, float every = 0f)
        {
            if (me == null || me.phrase.isPlaying) return;
            var key = (name, 0);
            if (me.lastAt.TryGetValue(key, out var t) && Time.unscaledTime - t < every) return;
            var clip = Resources.Load<AudioClip>("Musica/" + name);
            if (clip == null) return;
            me.lastAt[key] = Time.unscaledTime;
            me.phrase.clip = clip; me.phrase.volume = 0.85f; me.phrase.Play();
        }

        // ================= musica =================
        // Uma musica por momento. A que sai guarda onde parou: voltar pra praca continua a musica da praca, nao recomeca.
        sealed class Song { public AudioSource source; public float weight; public int left; }
        readonly Dictionary<string, Song> songs = new();
        const float MusicVolume = 0.5f;
        float duck = 1f, ambientDuck = 1f;

        /// <summary>Musica que deveria estar tocando agora.</summary>
        public static string Now { get; private set; }

        void Music()
        {
            if (!Loading.Busy) Now = izzy == null ? "tema" : place;   // no carregamento segue a de onde ela saiu
            if (Now != null && !songs.ContainsKey(Now))
            {
                var s = Source(Now, Group.Musica);
                s.clip = Resources.Load<AudioClip>("Musica/" + Now); s.loop = true; s.ignoreListenerPause = true; s.volume = 0f;
                songs[Now] = new Song { source = s };
            }
            foreach (var (name, song) in songs)
            {
                var s = song.source;
                song.weight = Mathf.MoveTowards(song.weight, name == Now ? 1f : 0f, Step / 2.5f);
                if (song.weight <= 0f) { if (s.isPlaying) { song.left = s.timeSamples; s.Stop(); } continue; }
                if (!s.isPlaying && s.clip != null && s.clip.loadState != AudioDataLoadState.Loading) { s.timeSamples = song.left; s.Play(); }
                s.volume = Mathf.Sin(song.weight * Mathf.PI / 2f) * MusicVolume * duck;
            }
        }

        // ================= lugar e ambiente =================
        Izzy izzy; Interior[] rooms = new Interior[0];
        Vector3? plaza;
        string place, candidate, scenery;
        float since;
        static bool Night => GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite;
        bool Inside { get { foreach (var r in rooms) if (r != null && r.IzzyInside) return true; return false; } }

        // 0 no miolo, 1 na beira da agua. coast: raios em x e z e o centro em z, os mesmos do GreyboxBuilder.Shape de cada cena.
        Vector3 coast = new(25.5f, 42f, 1f);
        public static float Shore(Vector3 p, Vector3 coast) => Mathf.InverseLerp(0.5f, 0.95f, new Vector2(p.x / coast.x, (p.z - coast.z) / coast.y).magnitude);

        /// <summary>Musica do lugar: dentro de casa, floresta, cidade; na ilha, noite, praca e o resto.</summary>
        public static string Place(string scene, bool inside, bool night, float plaza) =>
            inside ? "casa" : scene == Worlds.City ? "cidade" : scene == "Floresta" ? "floresta" : night ? "noite" : plaza < 8.5f ? "praca" : "ilha";

        void Where()
        {
            if (izzy == null) return;
            var p = izzy.transform.position;
            string here = Place(scenery, Inside, Night, plaza is { } c ? Vector3.Distance(p, c) - (place == "praca" ? 2.5f : 0f) : 99f);
            if (here != candidate) { candidate = here; since = Time.unscaledTime; }
            if (place == null || Time.unscaledTime - since > 1.2f) place = candidate;   // atravessar a porta e voltar nao troca a musica
        }

        AudioSource day, night, sea, garden, fountain, indoors, purr;
        bool blowing;

        // Sons soltos, com silencio entre eles. "when": 0 dia, 1 noite, 2 dia perto do mar, 3 dia onde mora gente.
        sealed class Stray { public string name; public float min, max, volume, at; public int when; }
        static readonly Stray[] birds =
        {
            new() { name = "passaro_a", min = 9f, max = 26f, volume = 0.5f }, new() { name = "passaro_b", min = 14f, max = 38f, volume = 0.45f },
            new() { name = "gaivota", min = 20f, max = 55f, volume = 0.4f, when = 2 },
            new() { name = "longe_bicicleta", min = 60f, max = 150f, volume = 0.3f, when = 3 }, new() { name = "longe_cao", min = 70f, max = 170f, volume = 0.3f, when = 3 },
            new() { name = "longe_portao", min = 80f, max = 190f, volume = 0.3f, when = 3 },
        };

        void Ambience()
        {
            bool city = izzy != null && !Loading.Busy;
            float outside = !city ? 0f : Inside ? 0.2f : 1f, a = ambientDuck;
            var p = izzy != null ? izzy.transform.position : Vector3.zero;
            float shore = Shore(p, coast);
            bool wild = scenery == "Floresta";
            Loop(ref day, "amb_rua", Night || wild ? 0f : 0.5f * outside * a, 3f);
            // as folhas respiram com o mesmo vento que mexe a grama e as copas
            Loop(ref garden, "amb_quintal", Mathf.Min(0.8f, (Night ? 0.15f : wild ? 0.42f : 0.3f) * (1f + 0.9f * Wind.Gust)) * outside * (1f - 0.7f * shore) * a, 1.2f);
            if (city && Wind.Gust > 0.35f && !blowing) Play("folhas", 0.4f * outside * a, null, 1f, 3f, Group.Ambiente);
            blowing = Wind.Gust > 0.35f;
            Loop(ref night, "amb_noite", Night ? 0.45f * outside * a : 0f, 3f);
            Loop(ref sea, "amb_mar", Mathf.Lerp(0.06f, 0.6f, shore) * outside * a, 3f);
            Loop(ref indoors, "amb_casa", city && Inside ? 0.4f * a : 0f, 1.5f);
            float near = plaza is { } c && city ? Mathf.InverseLerp(11f, 2f, Vector3.Distance(p, c)) : 0f;
            Loop(ref fountain, "amb_fonte", 0.5f * near * near * outside * a, 1f);
            // tela inicial: os gatos dormindo no quadro
            Loop(ref purr, "ronrom_a", !city && !Loading.Busy && Whiskers.Ui.Awake ? 0.22f : 0f, 1f);
            if (!city) return;
            foreach (var b in birds)
            {
                if (Time.time < b.at) continue;
                b.at = Time.time + Random.Range(b.min, b.max);
                if ((b.when == 1) != Night || b.when == 2 && shore < 0.35f || b.when == 3 && wild || Dialogue.IsOpen) continue;
                var s = Play(b.name, b.volume * outside, null, 1f, 0f, Group.Ambiente);
                if (s != null) s.panStereo = Random.Range(-0.7f, 0.7f);
            }
        }

        // ================= quadro a quadro =================
        void Update()
        {
            AudioListener.pause = Menus.Paused;   // musica, ambiente e interface ignoram: passos e gatos param no meio e continuam
            bool talk = Dialogue.IsOpen, caring = izzy != null && izzy.Acting;   // mexendo com um gato, a musica da licenca
            Slide(ref duck, phrase.isPlaying ? 0.3f : talk ? 0.45f : caring ? 0.6f : Menus.Paused ? 0.5f : 1f);
            Slide(ref ambientDuck, talk ? 0.55f : Menus.Paused ? 0.4f : 1f);
            Where();
            Music();
            Ambience();
            Mix();
        }

        static void Slide(ref float v, float goal) => v = Mathf.MoveTowards(v, goal, Step / (goal < v ? 0.35f : 1.5f));

        void LateUpdate()
        {
            PlayUi();
            var cam = Camera.main;
            if (cam == null) return;
            transform.SetPositionAndRotation(izzy != null ? izzy.transform.position + Vector3.up : cam.transform.position, Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f));
        }

        // Volumes do jogador. Durante a troca de cena o mundo se cala e so a musica atravessa o papel.
        float world = 0f, awake = 1f;
        void Mix()
        {
            var p = Prefs.Now;
            world = Mathf.MoveTowards(world, Loading.Busy ? 0f : 1f, Step / 0.3f);
            awake = Mathf.MoveTowards(awake, izzy != null || Whiskers.Ui.Awake ? 1f : 0f, Step / 0.5f);
            Set("Geral", p.volume / 100f * awake);
            Set("Musica", p.music / 100f);
            Set("Ambiente", p.ambience / 100f * world);
            Set("Efeitos", p.effects / 100f * world);
            Set("Interface", p.ui / 100f);
            Set("Voz", p.voice / 100f * world);
        }
        void Set(string name, float v) => mixer.SetFloat(name, Decibels(v));

        public static float Decibels(float v) => v <= 0.0001f ? -80f : 20f * Mathf.Log10(v);
    }
}
