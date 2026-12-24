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
            public bool Open => scene != null && unlocked();
        }

        public static readonly World[] All =
        {
            new() { name = "Ninho do Farol", about = "A ilha da Izzy: a rua, o píer e a Praça dos Gatos.", scene = SaveGame.Game, unlocked = () => true },
            new(),   // GDD: floresta, liberada por itens de trilha que ainda nao existem
        };

        /// <summary>Por que nao da pra viajar (null = da).</summary>
        public static string Blocked(World w, string here, bool busy) =>
            busy ? "Já estamos a caminho." : !w.Open ? "Este lugar ainda não foi descoberto." : w.scene == here ? "A Izzy já está aqui." : null;

        /// <summary>Grava e troca de cena. Sem gravar, nao sai.</summary>
        public static bool Travel(World w)
        {
            if (Blocked(w, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Loading.Busy) != null) return false;
            var save = Object.FindAnyObjectByType<SaveGame>();
            if (save != null && !save.Save()) { Ui.Toast("inventory_2", "Não consegui salvar o jogo, então a viagem não começou."); return false; }
            Loading.Go(w.scene);
            return true;
        }
    }
}
