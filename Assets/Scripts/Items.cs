namespace Whiskers
{
    // Itens do jogo (GDD §9.2 Trilha 2, §15.1 inventario; prototipo pede ~10 itens essenciais).
    public enum ItemKind { Consumivel, Ferramenta, Chave }

    public sealed class Item
    {
        public string id, name, description, icon;
        public ItemKind kind;
        public int price;          // 0 = nao se compra
        public float trust;        // > 0: usar perto de um gato aumenta a confianca dele

        public string KindLabel => kind == ItemKind.Consumivel ? "Consumível" : kind == ItemKind.Ferramenta ? "Ferramenta" : "Item-chave";
    }

    // shortcut: tabela no codigo; virar ScriptableObject quando houver muitos itens ou designer editando.
    public static class Items
    {
        public static readonly Item[] All =
        {
            new Item { id = "racao", name = "Ração", icon = "rice_bowl", kind = ItemKind.Consumivel, price = 8, trust = 25f,
                       description = "Um punhado de ração. Gato de rua confia mais em quem chega com comida." },
            new Item { id = "sache", name = "Sachê", icon = "set_meal", kind = ItemKind.Consumivel, price = 14, trust = 45f,
                       description = "Sachê cheiroso. Quase nenhum gato resiste." },
            new Item { id = "varinha", name = "Varinha de pena", icon = "phishing", kind = ItemKind.Ferramenta, price = 25, trust = 15f,
                       description = "Brinquedo que não acaba. Cada gato brinca de novo depois de um tempinho." },
            new Item { id = "shampoo", name = "Shampoo", icon = "soap", kind = ItemKind.Consumivel, price = 10,
                       description = "Pra dar banho em gato sujo, em casa." },
            new Item { id = "curativo", name = "Curativo", icon = "healing", kind = ItemKind.Consumivel, price = 12,
                       description = "Pra tratar ferimento leve, em casa." },
            new Item { id = "lanterna", name = "Lanterna", icon = "flashlight", kind = ItemKind.Chave,
                       description = "Ilumina a rua à noite. [L] liga e desliga; a bateria recarrega quando a Izzy dorme." },
        };

        public static Item Get(string id) => System.Array.Find(All, i => i.id == id);
    }
}
