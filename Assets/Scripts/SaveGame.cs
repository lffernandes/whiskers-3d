using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Whiskers
{
    [Serializable]
    public class SaveData
    {
        [Serializable] public struct Amount { public string id; public int n; }
        [Serializable] public struct Cat { public string id, name; public StreetCat.State state; public float trust; public bool dirty, hurt, sick; public Dirt dirt; public Injury injury; public Vector3 pos; public bool resident; public string shelter, tutor; }   // hurt: so leitura de save antigo; dirty sem dirt: sujeira de antes dos niveis
        [Serializable] public struct Request { public string cat; public Whiskbook.RequestState state; }
        [Serializable] public struct Post { public string author, text; public int photo; }
        [Serializable] public struct Reply { public string cat, text; public bool recognized; public float wait; }
        [Serializable] public struct Photo { public int file, score; public string subject, cat; public bool healthy; }

        [Serializable] public struct Plant { public string bed; public int spot; public string crop; public int grown, eaten; public bool watered, thirsty; }
        [Serializable] public struct Bowl { public string id, item; public int left; }   // pronta pra colher = grown chegou nas noites da especie (CropBook)
        [Serializable] public struct Look { public string id, option; }

        public int version;
        public int day;
        public GameTime.Period period;
        public string outing;    // cena da saida ativa (vazio = na ilha): continuar o jogo encerra a saida em casa, na mesma hora
        public int dawnDay, dawnPhotos, dawnHome;   // contas do comeco do dia (GameTime)
        public bool returned;    // acabou de encerrar uma saida: a ilha conta que o periodo passou
        public int money;
        public string quick;
        public bool boxTaught;
        public bool boxEquipped = true;   // save antigo nao tem o campo: a caixa sempre esteve com ela
        public string boxedHouseCat;      // gato de casa dentro da caixa (o de rua esta em cats)
        public float battery;
        public bool lanternOut;           // lanterna na mao (save antigo: na mochila)
        public int homeLevel, photosTaken, feedSeen;
        public List<Amount> items = new(), wear = new(), stored = new();   // stored: no bau da casa
        public List<Look> decor = new();
        public List<Plant> plants = new();   // canteiros da praca e de casa (Garden)
        public List<Bowl> bowls = new();     // comida nos potes da praca
        public int fairTold;                 // sabado em que o celular ja avisou da feira
        public int gardenDay;                // ultimo dia em que as plantas cresceram
        public List<Cat> cats = new();
        public List<Request> requests = new();
        public List<Post> feed = new();
        public List<Reply> replies = new();
        public List<Photo> album = new();
        public List<string> met = new();
        public string tracked;          // gato do pedido acompanhado (vazio = nenhum)
        public bool trackOff;           // o jogador preferiu nao acompanhar nada
        public List<string> places = new();   // pontos do mapa que ela ja viu
        public List<Journal.Line> talks = new();
    }

    // Save unico e automatico: grava ao dormir, ao viajar, ao abrir cada lugar, ao sair e ao minimizar no celular.
    // Cada sistema sabe gravar e ler a sua parte (Write/Read). Entrar no jogo e sempre dentro de casa, na ilha: guardar a
    // posicao dela poderia prende-la numa parede quando o mapa mudar. Quem saiu do jogo no meio de uma saida nao gasta o periodo.
    public class SaveGame : MonoBehaviour
    {
        const int Version = 1;   // subir quando um save antigo deixar de servir
        const string FileName = "save.json", Backup = FileName + ".bak";

        Izzy izzy;
        bool pending, erase;
        SaveData home;   // o que veio do arquivo: fora da ilha, a casa e os gatos seguem como estavam
        bool left;       // ja gravou e esta indo pra outra cena: gravar daqui desfaria a viagem
        string Here => izzy.gameObject.scene.name;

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
        static void Unhook() { SceneManager.sceneLoaded -= Reloaded; choice = Choice.Direct; Problem = null; }

        // O que o jogador escolheu na tela inicial. Direct = Play direto na cidade, no editor.
        enum Choice { Direct, Continue, New }
        static Choice choice;
        /// <summary>A cidade abriu, mas o jogo escolhido nao: o Loading volta pra tela inicial e conta por que.</summary>
        public static string Problem;

        public static void Enter(bool fresh)
        {
            if (Loading.Busy) return;   // confirmacao repetida
            choice = fresh ? Choice.New : Choice.Continue;
            Ferry.Coming = false;
            Debug.Log($"[Save] {choice}: abrindo {Game}");
            Loading.Go(Game);
        }
        public static void Again() => Enter(choice == Choice.New);

        static void StartScene()
        {
            Problem = null;
            var izzy = FindAnyObjectByType<Izzy>();
            if (izzy == null || GameTime.Instance == null) return;   // cena sem jogo
            var save = new GameObject("SaveGame").AddComponent<SaveGame>();
            save.izzy = izzy;
            PhotoMode.ResetAlbum();
            try { save.Assemble(); }
            catch (Exception e)   // qualquer sistema que nao monte: melhor o menu com um aviso do que a cidade pela metade
            {
                Debug.LogException(e);
                Problem = "Algo não abriu direito. O jogo salvo não foi alterado.";
            }
            if (Problem == null) return;
            izzy.Frozen = true;
            Destroy(save.gameObject);   // sem ele nada e gravado por cima
        }

        void Assemble()
        {
            izzy.gameObject.AddComponent<Journal>();
            izzy.gameObject.AddComponent<Dialogue>();
            izzy.gameObject.AddComponent<BagScreen>();
            izzy.gameObject.AddComponent<Tracker>();
            izzy.gameObject.AddComponent<PawTrail>();
            izzy.gameObject.AddComponent<MapScreen>();
            izzy.gameObject.AddComponent<Hud>();
            if (choice == Choice.New)
            {
                if (Peek() == null) SetAside();   // o que nao abre fica guardado
                erase = pending = true;           // ja grava o jogo novo: so entao o antigo some
            }
            else if (!Load())
            {
                if (choice == Choice.Continue) { Problem = "O jogo salvo está danificado ou é de outra versão. O arquivo continua guardado."; return; }
                SetAside();
            }
            izzy.gameObject.AddComponent<Menus>().Begin(this);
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
            else if (erase) { erase = false; Disk.Delete(Backup); }   // a copia ainda era do jogo antigo
        }

        // No menu principal nao ha nada novo pra gravar (e sem jogo salvo, criaria um).
        void OnApplicationQuit() { if (Menus.Playing) Save(); }
        void OnApplicationPause(bool paused) { if (paused && Menus.Playing) Save(); }

        public const string Game = "Greybox_Rua", Title = "Titulo";

        /// <summary>O jogo salvo, se der pra continuar dele. So le.</summary>
        public static SaveData Peek() => Parse(FileName) ?? Parse(Backup);

        /// <summary>Existe um jogo salvo, mas nem ele nem a copia abrem (danificado ou de outra versao).</summary>
        public static bool Unreadable => Peek() == null && (Disk.Exists(FileName) || Disk.Exists(Backup));

        // Save ilegivel muda de nome: nenhum jogo novo pode apagar a unica copia.
        static void SetAside()
        {
            foreach (var f in new[] { FileName, Backup }) if (Disk.Exists(f)) SetAside(f);
        }
        static void SetAside(string f) => Disk.Rename(f, $"{f}.ilegivel-{DateTime.Now:yyyyMMdd-HHmmss}");

        /// <summary>Volta a tela inicial (o jogo ja foi salvo).</summary>
        public void Leave()
        {
            pending = false;
            Loading.Go(Title);
        }

        /// <summary>Viaja: grava ja com o destino (e com o periodo, se encerra a saida) e so entao troca de cena. Falso = nao gravou, nada mudou.</summary>
        public bool Leave(string scene)
        {
            if (left || Loading.Busy || !Save(scene)) return false;
            left = true; pending = false;
            choice = Choice.Continue;
            Loading.Go(scene);
            return true;
        }

        public bool Save() => left || Save(Here);

        bool Save(string to)
        {
            PhotoMode.Flush();   // nenhuma foto citada no arquivo pode faltar
            var d = new SaveData { version = Version };
            GameTime.Instance.Write(d);
            izzy.GetComponent<Inventory>().Write(d);
            izzy.GetComponent<Lantern>().Write(d);
            izzy.GetComponent<Whiskbook>().Write(d);
            izzy.GetComponent<Journal>().Write(d);
            izzy.GetComponent<Tracker>().Write(d);
            PhotoMode.Write(d);
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Write(d);
            if (Decor.Instance != null) Decor.Instance.Write(d);
            if (Garden.Instance != null) Garden.Instance.Write(d);
            if (Plaza.Instance != null) Plaza.Instance.Write(d);
            if (Fair.Instance != null) Fair.Instance.Write(d);
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) c.Write(d);
            var inside = CatPartner.InCarrier;
            d.boxedHouseCat = inside != null && inside.House != null ? inside.name : null;
            Stamp(d, Here, to, home);
            return Disk.Write(FileName, JsonUtility.ToJson(d), Backup);
        }

        /// <summary>Marca no arquivo onde ela fica. So encerrar a saida (de fora pra ilha) passa o periodo, e no mesmo arquivo que diz
        /// que ela voltou: nao da pra gastar dois nem voltar sem gastar.</summary>
        public static void Stamp(SaveData d, string from, string to, SaveData home)
        {
            d.outing = to == Game ? null : to;
            if (from == Game) return;
            if (to == Game) { (d.day, d.period) = GameTime.After(d.day, d.period); d.returned = true; }
            if (home == null) return;   // Play direto na cena, sem jogo salvo
            d.decor = home.decor; d.plants = home.plants; d.bowls = home.bowls; d.fairTold = home.fairTold; d.gardenDay = home.gardenDay; d.boxedHouseCat = home.boxedHouseCat;
            foreach (var c in home.cats) if (!d.cats.Exists(o => string.IsNullOrEmpty(c.id) ? o.name == c.name : o.id == c.id)) d.cats.Add(c);   // quem ficou na ilha
        }

        bool Load()
        {
            var d = Parse(FileName);
            if (d == null && (d = Parse(Backup)) != null && Disk.Exists(FileName))
            {
                SetAside(FileName);
                Ui.Layer("toasts"); Ui.HoldToasts = true;   // espera o papel sair
                Ui.Toast("inventory_2", "O último jogo salvo não abriu. Continuei da cópia anterior.");
            }
            if (d == null) return false;
            home = d;
            if (d.returned)
            {
                Ui.Layer("toasts"); Ui.HoldToasts = true;   // espera o papel sair
                Ui.Toast(d.period == GameTime.Period.Noite ? "dark_mode" : d.period == GameTime.Period.Tarde ? "wb_twilight" : "light_mode", $"A saída terminou. Agora é {GameTime.Name(d.period).ToLower()}.");
            }
            else if (Here == Game && !string.IsNullOrEmpty(d.outing))
            {
                Ui.Layer("toasts"); Ui.HoldToasts = true;
                Ui.Toast("home", $"A saída foi interrompida. A Izzy está em casa e ainda é {GameTime.Name(d.period).ToLower()}.");
            }
            GameTime.Instance.Read(d);
            izzy.GetComponent<Inventory>().Read(d);
            izzy.GetComponent<Lantern>().Read(d);
            PhotoMode.Read(d);   // antes do celular, que mostra as mesmas fotos
            izzy.GetComponent<Whiskbook>().Read(d);
            izzy.GetComponent<Journal>().Read(d);
            izzy.GetComponent<Tracker>().Read(d);
            if (HomeUpgrades.Instance != null) HomeUpgrades.Instance.Read(d);
            if (Decor.Instance != null) Decor.Instance.Read(d);
            if (Garden.Instance != null) Garden.Instance.Read(d);
            if (Plaza.Instance != null) Plaza.Instance.Read(d);
            if (Fair.Instance != null) Fair.Instance.Read(d);
            foreach (var c in FindObjectsByType<StreetCat>(FindObjectsInactive.Include)) c.Read(d);
            if (!string.IsNullOrEmpty(d.boxedHouseCat) && CatPartner.InCarrier == null)
                foreach (var h in FindObjectsByType<HouseCat>()) if (h.name == d.boxedHouseCat) { h.Boxed = true; break; }
            if (CatPartner.InCarrier == null) izzy.GetComponent<Inventory>().BoxOut();   // fechou no meio da ultima entrega da caixa: ela quebra agora
            Debug.Log($"[Save] Carregado: dia {d.day}, {d.period}");
            return true;
        }

        static SaveData Parse(string file)
        {
            var text = Disk.Read(file);
            if (text == null) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(text);
                if (d != null && d.version == Version) return d;
                Debug.LogWarning($"[Save] {file}: versão {d?.version} não serve (esperada {Version}).");
            }
            catch (ArgumentException e) { Debug.LogWarning($"[Save] {file}: {e.Message}"); }
            return null;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Whiskers/Novo jogo (apaga o save)")]
        static void NewGame() { Disk.Delete(FileName); Disk.Delete(Backup); Debug.Log("[Save] Apagado."); }
        [UnityEditor.MenuItem("Whiskers/Novo jogo (apaga o save)", true)]
        static bool CanNewGame() => !Application.isPlaying;   // no Play, sair gravaria tudo de novo
#endif
    }
}
