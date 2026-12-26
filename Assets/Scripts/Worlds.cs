using UnityEngine;

namespace Whiskers
{
    // Destinos do barco. Um mundo novo entra aqui quando a cena dele existir; bloqueado nao conta nome nem conteudo.
    public static class Worlds
    {
        public sealed class World
        {
            public string name, about, scene;
            public string art;                  // tela de carregamento: desenho (Resources/Viagem) e composicao (USS loading--art)
            public string[] tips = new string[0];   // so regra que ja existe no jogo
            public System.Func<bool> unlocked = () => false;
            public bool outing;   // fora da ilha: ir pra la comeca (ou continua) uma saida, so de manha ou a tarde; voltar pra ilha encerra e passa o periodo
            public bool Open => scene != null && unlocked();
        }

        public const string City = "Cidade";

        public static readonly World[] All =
        {
            new() { name = "Ninho do Farol", about = "A ilha da Izzy: a rua, o píer e a Praça dos Gatos.", scene = SaveGame.Game, unlocked = () => true, art = "ilha", tips = new[]
            {
                "O notebook da sala muda as cores e texturas da casa. Cada gato devolvido libera novas opções.",
                "O canto dos gatos resolve sujeira leve com um banho e arranhão com uma cura leve.",
                "Sujeira pesada pede banho no pet shop. Gato doente precisa do veterinário, que fica na cidade.",
                "A cama passa um período por vez: de manhã a Izzy descansa até a tarde, e à noite dorme até a manhã seguinte.",
                "À noite o barco não sai, mas alguns gatos da ilha só aparecem nessa hora.",
                "O baú da casa guarda os itens que você não quer levar na mochila.",
            } },
            // shortcut: abertas e cruas pra testar a navegacao; no GDD a floresta abre com itens de trilha, que ainda nao existem
            new() { name = "Floresta", about = "Para explorar. Ainda crua: só a trilha.", scene = "Floresta", unlocked = () => true, outing = true, art = "floresta", tips = new[]
            {
                "Chegar agachada conquista a confiança do gato bem mais rápido do que andar em pé.",
                "Correr perto de um gato de rua derruba a confiança dele.",
                "O sachê conquista mais confiança do que a ração.",
                "Cada gato que entra na caixa de transporte gasta um uso dela. Confira antes de sair.",
                "O tempo não passa enquanto a Izzy explora. Só voltar para a ilha muda o período.",
                "Da floresta dá para ir de barco até a cidade na mesma saída.",
            } },
            new() { name = "Cidade", about = "Onde moram os tutores. Tem a rua da Dona Cida e o veterinário.", scene = City, unlocked = () => true, outing = true, art = "cidade", tips = new[]
            {
                "Cada tutor espera um gato certo: leve na caixa exatamente o gato do pedido.",
                "Para entregar um gato, fale com o tutor levando o gato na caixa. Não precisa de foto.",
                "As entregas acontecem de manhã e à tarde. À noite os tutores estão dormindo.",
                "Os pedidos de quem procura um gato aparecem no celular da Izzy.",
                "A caixa de transporte leva um gato por vez.",
                "O veterinário fica na rua principal e cuida de doença e de ferimento que não dá para tratar em casa.",
                "Da cidade dá para ir de barco até a floresta sem mudar o período.",
            } },
        };

        public static World Of(string scene) => System.Array.Find(All, w => w.scene == scene);
        /// <summary>Onde a Izzy esta (null = cena que nao e destino).</summary>
        public static World Here => Of(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

        static readonly System.Collections.Generic.Dictionary<World, System.Collections.Generic.List<string>> unseen = new();
        /// <summary>Uma dica do lugar. So repete depois de mostrar todas, e nunca a mesma duas vezes seguidas.</summary>
        public static string Tip(World w)
        {
            if (w.tips.Length == 0) return "";
            string last = null;
            if (!unseen.TryGetValue(w, out var left)) unseen[w] = left = new(w.tips);
            else if (left.Count == 1) last = left[0];
            var tip = left[Random.Range(0, left.Count)];
            left.Remove(tip);
            if (left.Count == 0) { left.AddRange(w.tips); if (last != null && w.tips.Length > 1) left.Remove(last); }
            return tip;
        }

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
