using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Whiskers
{
    [Serializable]
    public class SaveData
    {
        [Serializable] public struct Amount { public string id; public int n; }
        [Serializable] public struct Cat { public string name; public StreetCat.State state; public float trust; public bool dirty, hurt, sick; public Injury injury; public Vector3 pos; }   // hurt: so leitura de save antigo
        [Serializable] public struct Request { public string cat; public Whiskbook.RequestState state; }
        [Serializable] public struct Post { public string author, text; public int photo; }
        [Serializable] public struct Reply { public string cat, text; public bool recognized; public float wait; }
        [Serializable] public struct Photo { public int file, score; public string subject, cat; public bool healthy; }

        public int version;
        public int day;
        public GameTime.Period period;
        public float progress;   // fracao do periodo (0-1): mudar a duracao do dia nao estraga o save
        public int money;
        public string quick;
        public bool boxTaught;
        public bool boxEquipped = true;   // save antigo nao tem o campo: a caixa sempre esteve com ela
        public string boxedHouseCat;      // gato de casa dentro da caixa (o de rua esta em cats)
        public float battery;
        public int homeLevel, photosTaken, feedSeen;
        public List<Amount> items = new(), wear = new();
        public List<Cat> cats = new();
        public List<Request> requests = new();
        public List<Post> feed = new();
        public List<Reply> replies = new();
        public List<Photo> album = new();
        public List<string> met = new();
        public List<Journal.Line> talks = new();
    }

    // Save unico e automatico: grava a cada troca de periodo (dormir inclusive), ao sair e ao minimizar no celular.
    // Cada sistema sabe gravar e ler a sua parte (Write/Read). A Izzy sempre recomeca no ponto inicial da cena:
    // guardar a posicao dela poderia prende-la numa parede quando o mapa mudar.
    public class SaveGame : MonoBehaviour
    {
        const int Version = 1;   // subir quando um save antigo deixar de servir
        static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        static string Backup => FilePath + ".bak";

        Izzy izzy;
        bool pending;

        // Depois dos Awake e antes dos Start: os sistemas ja comecam com o estado carregado.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= Reloaded; SceneManager.sceneLoaded += Reloaded;   // voltar ao menu e novo jogo recarregam a cena
            StartScene();
        }
        static void Reloaded(Scene s, LoadSceneMode m) => StartScene();
        // Play sem recarga de dominio: o ouvinte da sessao anterior montaria tudo duas vezes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Unhook() => SceneManager.sceneLoaded -= Reloaded;

        static void StartScene()
        {
            var izzy = FindAnyObjectByType<Izzy>();
            if (izzy == null || GameTime.Instance == null) return;   // cena sem jogo
            var save = new GameObject("SaveGame").AddComponent<SaveGame>();
            save.izzy = izzy;
            izzy.gameObject.AddComponent<Journal>();
            izzy.gameObject.AddComponent<Dialogue>();
            izzy.gameObject.AddComponent<BagScreen>();
            izzy.gameObject.AddComponent<Hud>();
            save.Load();
            izzy.gameObject.AddComponent<Menus>().Begin(save);
        }

        void OnEnable() => GameTime.PeriodChanged += OnPeriod;
        void OnDisable() => GameTime.PeriodChanged -= OnPeriod;
        void OnPeriod(GameTime.Period p) => pending = true;

        // No fim do quadro: todos os sistemas ja reagiram a troca de periodo.
        void LateUpdate()
        {
            if (!pending) return;
            pending = false;
            if (!Save()) Ui.Toast("inventory_2", "Não consegui salvar o jogo. Veja se há espaço livre.");
        }

        // No menu principal nao ha nada novo pra gravar (e sem jogo salvo, criaria um).
        void OnApplicationQuit() { if (Menus.Playing) Save(); }
        void OnApplicationPause(bool paused) { if (paused && Menus.Playing) Save(); }

        public const string Game = "Greybox_Rua", Title = "Titulo";

        /// <summary>O jogo salvo, se der pra continuar dele. So le.</summary>
        public static SaveData Peek() => Parse(FilePath) ?? Parse(Backup);

        /// <summary>Novo jogo, ja confirmado pelo jogador.</summary>
        public static bool Erase()
        {
            try { File.Delete(FilePath); File.Delete(Backup); return true; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogError($"[Save] {e.Message}"); return false; }
        }

        /// <summary>Volta a tela inicial (o jogo ja foi salvo).</summary>
        public void Leave()
        {
            pending = false;
            PhotoMode.ResetAlbum();
            Loading.Go(Title);
        }

        public bool Save()
        {
            var d = new SaveData { version = Version };
            GameTime.Instance.Write(d);
            izzy.GetComponent<Inventory>().Write(d);
            izzy.GetComponent<Lantern>().Write(d);
            izzy.GetComponent<Whiskbook>().Write(d);
            izzy.GetComponent<Journal>().Write(d);
            PhotoMode.Write(d);
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Write(d);
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) c.Write(d);
            var inside = CatPartner.InCarrier;
            d.boxedHouseCat = inside != null && inside.House != null ? inside.name : null;
            try
            {
                // Grava ao lado e troca: queda no meio da escrita nao perde o save anterior.
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, Backup);
                else File.Move(tmp, FilePath);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogError($"[Save] {e.Message}"); return false; }
        }

        void Load()
        {
            var d = Parse(FilePath) ?? Parse(Backup);
            if (d == null)
            {
                // Save ilegivel fica guardado: o jogo novo nao pode apagar a unica copia.
                if (File.Exists(FilePath)) File.Move(FilePath, FilePath + $".ilegivel-{DateTime.Now:yyyyMMdd-HHmmss}");
                return;
            }
            GameTime.Instance.Read(d);
            izzy.GetComponent<Inventory>().Read(d);
            izzy.GetComponent<Lantern>().Read(d);
            PhotoMode.Read(d);   // antes do celular, que mostra as mesmas fotos
            izzy.GetComponent<Whiskbook>().Read(d);
            izzy.GetComponent<Journal>().Read(d);
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Read(d);
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) c.Read(d);
            if (!string.IsNullOrEmpty(d.boxedHouseCat) && CatPartner.InCarrier == null)
                foreach (var h in FindObjectsByType<HouseCat>()) if (h.name == d.boxedHouseCat) { h.Boxed = true; break; }
            Debug.Log($"[Save] Carregado: dia {d.day}, {d.period}");
        }

        static SaveData Parse(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (d != null && d.version == Version) return d;
                Debug.LogWarning($"[Save] {path}: versão {d?.version} não serve (esperada {Version}).");
            }
            catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { Debug.LogWarning($"[Save] {path}: {e.Message}"); }
            return null;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Whiskers/Novo jogo (apaga o save)")]
        static void NewGame() { File.Delete(FilePath); File.Delete(Backup); Debug.Log("[Save] Apagado."); }
        [UnityEditor.MenuItem("Whiskers/Novo jogo (apaga o save)", true)]
        static bool CanNewGame() => !Application.isPlaying;   // no Play, sair gravaria tudo de novo
#endif
    }
}
