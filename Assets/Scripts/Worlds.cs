using UnityEngine;

namespace Whiskers
{
    // Destinos do notebook. Um mundo novo entra aqui quando a cena dele existir; bloqueado nao conta nome nem conteudo.
    public static class Worlds
    {
        public sealed class World
        {
            public string name, about, scene;
            public System.Func<bool> unlocked = () => false;
            public bool outing;   // fora da ilha: ir pra la comeca (ou continua) uma saida, so de manha ou a tarde; voltar pra ilha encerra e passa o periodo
            public bool Open => scene != null && unlocked();
        }

        public const string City = "Cidade";

        public static readonly World[] All =
        {
            new() { name = "Ninho do Farol", about = "A ilha da Izzy: a rua, o píer e a Praça dos Gatos.", scene = SaveGame.Game, unlocked = () => true },
            // shortcut: abertas e cruas pra testar a navegacao; no GDD a floresta abre com itens de trilha, que ainda nao existem
            new() { name = "Floresta", about = "Para explorar. Ainda crua: só a trilha.", scene = "Floresta", unlocked = () => true, outing = true },
            new() { name = "Cidade", about = "Onde moram os tutores. Ainda crua: só a rua da Dona Cida.", scene = City, unlocked = () => true, outing = true },
        };

        /// <summary>Onde a Izzy esta (null = cena que nao e destino).</summary>
        public static World Here => System.Array.Find(All, w => w.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

        /// <summary>Por que nao da pra viajar (null = da).</summary>
        public static string Blocked(World w, string here, bool busy, bool night = false, bool houseCat = false) =>
            busy ? "Já estamos a caminho." : !w.Open ? "Este lugar ainda não foi descoberto." : w.scene == here ? "A Izzy já está aqui."
            : w.outing && night ? "À noite a Izzy fica na ilha. Disponível de manhã."
            : w.outing && houseCat ? "Os gatos da casa ficam na ilha. Tire o gato da caixa antes de sair." : null;

        public static string Blocked(World w) => Blocked(w, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Loading.Busy,
            GameTime.Instance != null && GameTime.Instance.Current == GameTime.Period.Noite, CatPartner.InCarrier != null && CatPartner.InCarrier.House != null);

        /// <summary>Grava e troca de cena. Sem gravar, nao sai.</summary>
        public static bool Travel(World w)
        {
            if (Blocked(w) != null) return false;
            var save = Object.FindAnyObjectByType<SaveGame>();
            if (!Application.CanStreamedLevelBeLoaded(w.scene)) { Ui.Toast("close", "Este lugar não abriu. A viagem não começou e nada mudou."); return false; }
            if (save != null && !save.Leave(w.scene)) { Ui.Toast("inventory_2", "Não consegui salvar o jogo, então a viagem não começou."); return false; }
            return true;
        }
    }
}
