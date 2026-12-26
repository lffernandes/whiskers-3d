using UnityEngine;

namespace Whiskers
{
    // Itens do jogo (GDD §9.2 Trilha 2, §15.1 inventario; prototipo pede ~10 itens essenciais).
    public enum ItemKind { Consumivel, Ferramenta, Chave }

    // Ferimento em ordem de gravidade: um item cura ate o nivel dele. Nivel novo entra no fim (o save guarda o numero).
    public enum Injury { Nenhum, Leve, Medio }

    // Buscar: traz de volta. Bater: brinca onde caiu. Puxar: a Izzy segura e mexe.
    public enum PlayKind { Buscar, Bater, Puxar }

    public sealed class Toy
    {
        public PlayKind kind;
        public float radius = 0.05f;        // m, contra o cenario
        public float reach = 6f;            // ate onde a Izzy joga (ou a pena alcanca)
        public float throwSpeed = 6.5f;     // m/s no plano
        public float chaseSpeed = 2.2f;     // m/s do gato atras dele
        public float seconds = 4f;          // tempo brincando depois de pegar (Puxar: duracao da brincadeira)
    }

    public sealed class Item
    {
        public string id, name, description, icon;
        public ItemKind kind;
        public int price;          // 0 = nao se compra
        public float trust;        // > 0: usar perto de um gato aumenta a confianca dele
        public int uses;           // > 0: vida util; cada uso gasta 1 e no fim o item quebra
        public bool food;          // da pra oferecer a um gato
        public Injury heals;       // trata ferimento ate este nivel
        public Toy toy;            // da pra brincar
        public bool seed;          // planta-se num canteiro (CropBook diz qual planta e)
        public string prop;        // Resources/Props: objeto que aparece na mao da Izzy

        public string KindLabel => kind == ItemKind.Consumivel ? "Consumível" : kind == ItemKind.Ferramenta ? "Ferramenta" : "Item-chave";
    }

    // shortcut: tabela no codigo; virar ScriptableObject quando houver muitos itens ou designer editando.
    public static class Items
    {
        public static readonly Item[] All =
        {
            new Item { id = "racao", name = "Ração", icon = "rice_bowl", kind = ItemKind.Consumivel, price = 8, trust = 25f, food = true, prop = "Comida_racao",
                       description = "Um punhado de ração. Gato de rua confia mais em quem chega com comida." },
            new Item { id = "sache", name = "Sachê", icon = "set_meal", kind = ItemKind.Consumivel, price = 14, trust = 45f, food = true, prop = "Comida_sache",
                       description = "Sachê cheiroso. Quase nenhum gato resiste." },
            // Colheita dos canteiros (PlantSpot): sem preco, so se planta.
            new Item { id = "graminha_trigo", name = "Graminha de trigo", icon = "graminha_trigo", kind = ItemKind.Consumivel, trust = 15f, food = true, prop = "Comida_graminha",
                       description = "Trigo germinado, colhido no canteiro. Um petisco fresco para gato mordiscar." },
            new Item { id = "graminha_aveia", name = "Graminha de aveia", icon = "graminha_aveia", kind = ItemKind.Consumivel, trust = 15f, food = true, prop = "Comida_graminha",
                       description = "Aveia germinada, fininha e macia. Um petisco fresco para gato mordiscar." },
            new Item { id = "graminha_milho", name = "Graminha de milho", icon = "graminha_milho", kind = ItemKind.Consumivel, trust = 15f, food = true, prop = "Comida_graminha",
                       description = "Milho germinado, de folha larga e doce. Um petisco fresco para gato mordiscar." },
            new Item { id = "catnip", name = "Catnip", icon = "catnip", kind = ItemKind.Consumivel, trust = 20f, food = true, prop = "Comida_catnip",
                       description = "Erva-do-gato fresca, colhida no canteiro. Os gatos comem um pouco e rolam de alegria." },
            new Item { id = "semente_trigo", name = "Semente de trigo", icon = "semente_trigo", kind = ItemKind.Consumivel, price = 3, seed = true,
                       description = "Vira graminha de trigo. Plante num canteiro dos gatos, na praça ou em casa, e regue todo dia." },
            new Item { id = "semente_aveia", name = "Semente de aveia", icon = "semente_aveia", kind = ItemKind.Consumivel, price = 3, seed = true,
                       description = "Vira graminha de aveia. Plante num canteiro dos gatos, na praça ou em casa, e regue todo dia." },
            new Item { id = "semente_milho", name = "Semente de milho", icon = "semente_milho", kind = ItemKind.Consumivel, price = 3, seed = true,
                       description = "Vira graminha de milho. Plante num canteiro dos gatos, na praça ou em casa, e regue todo dia." },
            new Item { id = "semente_catnip", name = "Semente de catnip", icon = "semente_catnip", kind = ItemKind.Consumivel, price = 5, seed = true,
                       description = "Vira catnip, a erva-do-gato. Demora mais que as graminhas. Plante num canteiro dos gatos e regue todo dia." },
            new Item { id = "varinha", name = "Varinha de pena", icon = "phishing", kind = ItemKind.Ferramenta, price = 25, trust = 15f, prop = "Varinha",
                       toy = new Toy { kind = PlayKind.Puxar, reach = 2.2f, chaseSpeed = 1.7f, seconds = 14f },
                       description = "Você mexe a pena e o gato corre atrás. Cada gato brinca de novo depois de um tempinho." },
            new Item { id = "bolinha", name = "Bolinha de lã", icon = "bolinha", kind = ItemKind.Ferramenta, price = 18, trust = 15f, prop = "Bolinha",
                       toy = new Toy { kind = PlayKind.Buscar, radius = 0.055f, reach = 6.5f, seconds = 3.5f },
                       description = "Jogue longe: o gato corre, pega e traz de volta." },
            new Item { id = "ratinho", name = "Ratinho de feltro", icon = "ratinho", kind = ItemKind.Ferramenta, price = 20, trust = 15f, prop = "Ratinho",
                       toy = new Toy { kind = PlayKind.Bater, radius = 0.04f, reach = 5f, throwSpeed = 5.5f, seconds = 5f },
                       description = "O gato persegue e brinca com ele onde cair. Depois é só recolher." },
            new Item { id = "caixa", name = "Caixa de transporte", icon = "inventory_2", kind = ItemKind.Ferramenta, price = 35, uses = 6,
                       description = "Vai nas costas da Izzy. Sem ela não dá pra levar gato. Cada vez que um gato entra gasta 1 uso; no último, ela quebra quando o gato sair." },
            new Item { id = "curativo", name = "Cura leve", icon = "healing", kind = ItemKind.Consumivel, price = 12, heals = Injury.Leve, prop = "Gaze",
                       description = "Gaze e faixa pra ferimento leve. Trate no canto dos gatos, em casa, ou ali mesmo na rua. Ferimento médio é com o veterinário, na cidade." },
            // Ainda sem loja (price 0): a regra ja vale quando ela aparecer na mochila.
            new Item { id = "cura_media", name = "Cura média", icon = "medical_services", kind = ItemKind.Consumivel, heals = Injury.Medio, prop = "Gaze",
                       description = "Trata ferimento médio, e leve também." },
            new Item { id = "lanterna", name = "Lanterna", icon = "flashlight", kind = ItemKind.Chave,
                       description = "Ilumina para onde a Izzy olha. {Lantern} acende e apaga; segure para guardar. A bateria recarrega quando ela dorme à noite." },
        };

        // Secoes da mochila e da loja, na ordem em que aparecem.
        public enum Category { Comida, Sementes, Brinquedos, Cuidados, Equipamento }
        public static Category CategoryOf(Item i) => i.food ? Category.Comida : i.seed ? Category.Sementes : i.toy != null ? Category.Brinquedos : i.heals > Injury.Nenhum ? Category.Cuidados : Category.Equipamento;
        public static string NameOf(Category c) => c.ToString();

        public static Item Get(string id) => System.Array.Find(All, i => i.id == id);

        /// <summary>Nome da cura que um ferimento pede ("cura média").</summary>
        public static string CureName(Injury level) => level == Injury.Leve ? "cura leve" : "cura média";
    }
}
