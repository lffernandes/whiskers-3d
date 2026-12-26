using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Whiskers
{
    // Regras do inventario e do dinheiro da Izzy; a tela e o BagScreen.
    // Inventario e dinheiro da Izzy (GDD §15.1 Tab = inventario, R = item rapido; §9.3 dinheiro do tutor).
    // Item rapido: comida e brinquedos, perto de um gato, comecam a mesma acao da roda (Interactions).
    // Item em uso numa acao fica reservado: continua sendo dela (Owned), mas nao da pra usar de novo (Count).
    public class Inventory : MonoBehaviour
    {
        public int Money { get; set; } = 60; // cobre banho (15) + consulta (30) da Mel e sobra pra comida
        public string Quick { get; set; } = "racao";
        public float toyCooldown = 12f;

        readonly Dictionary<string, int> counts = new() { ["racao"] = 2, ["curativo"] = 1, ["lanterna"] = 1, ["caixa"] = 1 };
        // Vida util restante dos itens que gastam (Item.uses). A caixa do comeco vem pela metade.
        readonly Dictionary<string, int> wear = new() { ["caixa"] = 3 };
        public GameObject carrierModel; // caixa nas costas da Izzy (Carrier), visivel quando equipada
        readonly Dictionary<string, int> inUse = new();   // nao vai pro save: carregar devolve tudo pra mochila
        readonly Dictionary<CatPartner, float> lastToy = new();
        Izzy izzy;

        void Awake() => izzy = GetComponent<Izzy>();

        /// <summary>Quantos ela tem, contando o que esta em uso.</summary>
        public int Owned(string id) => counts.TryGetValue(id, out var n) ? n : 0;
        /// <summary>Quantos da pra usar agora.</summary>
        public int Count(string id) => Owned(id) - (inUse.TryGetValue(id, out var n) ? n : 0);

        /// <summary>Separa uma unidade pra uma acao. Termina em Consume (gastou) ou Unreserve (devolveu).</summary>
        public bool Reserve(string id)
        {
            if (Count(id) < 1) return false;
            inUse[id] = (inUse.TryGetValue(id, out var n) ? n : 0) + 1;
            return true;
        }
        public void Unreserve(string id) { if (inUse.TryGetValue(id, out var n) && n > 0) inUse[id] = n - 1; }
        public bool Consume(string id)
        {
            if (!inUse.TryGetValue(id, out var n) || n < 1) return false;   // ja gasto ou devolvido
            Unreserve(id);
            return Take(id);
        }

        // ---------- bau da casa: sem limite, como a mochila ----------
        readonly Dictionary<string, int> stored = new();
        public int Stored(string id) => stored.TryGetValue(id, out var n) ? n : 0;

        /// <summary>Mochila pro bau. Devolve por que nao deu (null = guardou).</summary>
        public string Store(string id, int n = 1)
        {
            if (Items.Get(id) is not { } it || n < 1) return "Nada para guardar.";
            if (it.kind == ItemKind.Chave) return "A Izzy precisa levar isso com ela.";
            if (id == "caixa" && CatPartner.InCarrier != null) return $"{CatPartner.InCarrier.Name} está dentro da caixa.";
            if (!Take(id, n)) return "Está em uso agora.";
            if (id == "caixa") equipped = false;
            stored[id] = Stored(id) + n;
            return null;
        }

        /// <summary>Bau pra mochila. Devolve por que nao deu (null = pegou).</summary>
        public string Retrieve(string id, int n = 1)
        {
            if (n < 1 || Stored(id) < n) return "Não tem isso no baú.";
            stored[id] -= n;
            if (stored[id] == 0) stored.Remove(id);
            Add(id, n);
            return null;
        }

        /// <summary>Tem em algum lugar: na mochila ou no bau.</summary>
        public bool Has(string id) => Owned(id) + Stored(id) > 0;

        public void Add(string id, int n = 1) => counts[id] = Owned(id) + n;

        public bool Take(string id, int n = 1)
        {
            if (Count(id) < n) return false;
            counts[id] -= n;
            if (counts[id] == 0) counts.Remove(id);
            return true;
        }

        public bool Buy(Item item)
        {
            if (item.price <= 0 || Money < item.price) return false;
            if (item.kind == ItemKind.Ferramenta && Has(item.id)) return false; // ferramenta: uma por vez, contando a do bau (o desgaste e um so)
            Money -= item.price;
            Add(item.id);
            if (item.uses > 0) wear[item.id] = item.uses;
            return true;
        }

        public int UsesLeft(string id) => wear.TryGetValue(id, out var n) ? n : 0;

        // ---------- caixa de transporte (pedido do autor 17/12: desgasta por uso, Izzy precisa comprar) ----------
        int Max => Items.Get("caixa").uses;
        bool taught, equipped = true;
        /// <summary>Nas costas da Izzy.</summary>
        public bool BoxEquipped => equipped && Owned("caixa") > 0;
        /// <summary>Poe nas costas ou guarda. Com gato dentro nao guarda.</summary>
        public bool EquipBox(bool on)
        {
            if (Owned("caixa") == 0 || (!on && CatPartner.InCarrier != null)) return false;
            equipped = on;
            return true;
        }

        // Gato entra na caixa: gasta 1 uso. Falso = nao tem caixa (ou ja tem gato dentro).
        public bool BoxIn(CatPartner cat)
        {
            if (Count("caixa") == 0) { if (Stored("caixa") > 0) Notify("A caixa de transporte está no baú, em casa.", "inventory_2"); else Notify("Sem caixa de transporte, a Izzy não leva gato. Compre uma no pet shop.", "inventory_2"); return false; }
            if (CatPartner.InCarrier != null) { Notify("A caixa já tem um gato dentro.", "inventory_2"); return false; }
            int left = --wear["caixa"];
            if (left == 0) Notify($"Último uso da caixa! Ela quebra quando {cat.Name} sair. Compre outra no pet shop (R$ {Items.Get("caixa").price}).", "inventory_2");
            else if (!taught) Notify($"{cat.Name} foi pra caixa: {left}/{Max} usos. Aperte {{Interact}} longe de portas para tirar; pôr de volta gasta outro uso.", "inventory_2");
            taught = true;
            return true;
        }

        // Gato saiu (entrega ou soltar): caixa sem uso restante quebra.
        public void BoxOut()
        {
            if (Count("caixa") == 0 || UsesLeft("caixa") > 0) return;
            Take("caixa");
            wear.Remove("caixa");
            equipped = false;   // a proxima vem guardada
            Notify("A caixa de transporte quebrou. Compre outra no pet shop antes de pegar o próximo gato.", "inventory_2");
        }

        public void Write(SaveData d)
        {
            d.money = Money; d.quick = Quick; d.boxTaught = taught; d.boxEquipped = equipped;
            foreach (var (id, n) in counts) d.items.Add(new SaveData.Amount { id = id, n = n });
            foreach (var (id, n) in stored) d.stored.Add(new SaveData.Amount { id = id, n = n });
            foreach (var (id, n) in wear) d.wear.Add(new SaveData.Amount { id = id, n = n });
        }

        public void Read(SaveData d)
        {
            Money = d.money; Quick = d.quick; taught = d.boxTaught; equipped = d.boxEquipped; loaded = true;
            inUse.Clear();
            counts.Clear();
            wear.Clear();
            stored.Clear();
            foreach (var a in d.stored) stored[a.id] = a.n;
            foreach (var a in d.items) counts[a.id] = a.n;
            foreach (var a in d.wear) wear[a.id] = a.n;
        }

        // Itens que funcionam como item rapido, na ordem da tabela, que a Izzy tem.
        IEnumerable<Item> QuickItems => Items.All.Where(i => i.trust > 0f && Count(i.id) > 0);

        void Update()
        {
            if (izzy.Busy) return;   // uma tela ou uma acao esta com ela
            if (Count(Quick) == 0) Quick = QuickItems.FirstOrDefault()?.id ?? Quick;
            if (Controls.QuickPrevious.WasPressedThisFrame()) Cycle(-1);
            if (Controls.QuickNext.WasPressedThisFrame()) Cycle(1);
            if (Controls.QuickItem.WasPressedThisFrame()) UseQuick();
        }

        bool loaded;   // jogo que continua (ou viagem) nao repete a licao
        void Start()
        {
            // Primeira licao: a caixa ja vem gasta (GDD: ensinar jogando, sem tela de tutorial).
            if (!taught && !loaded) Notify($"Sua caixa de transporte está pela metade: {UsesLeft("caixa")}/{Max} usos. Cada gato que entra nela gasta 1.", "inventory_2");
        }

        void LateUpdate() { if (carrierModel != null && carrierModel.activeSelf != BoxEquipped) carrierModel.SetActive(BoxEquipped); }

        void Cycle(int dir)
        {
            var list = QuickItems.Select(i => i.id).ToList();
            if (list.Count == 0) return;
            int i = list.IndexOf(Quick);
            Quick = list[((i < 0 ? 0 : i + dir) % list.Count + list.Count) % list.Count];
        }

        public void UseQuick()
        {
            var item = Items.Get(Quick);
            if (item == null || Count(item.id) == 0) { Notify("Sem item rápido. Abra a mochila com {Inventory}."); return; }
            string why = GetComponent<Interactions>().Quick(item);
            if (why != null) { Sound.Ui("ui_nao"); Notify(why); }
        }

        /// <summary>Este gato brincou ha pouco e quer um tempo.</summary>
        public bool Tired(CatPartner cat) => lastToy.TryGetValue(cat, out var t) && Time.time - t < toyCooldown;
        /// <summary>Brincou de verdade: ganha a confianca do brinquedo e comeca o descanso.</summary>
        public void Played(CatPartner cat, Item toy)
        {
            if (Tired(cat)) return;
            lastToy[cat] = Time.time;
            cat.Offer(toy.trust, toy.toy.kind == PlayKind.Puxar ? "*brinca com a pena!*" : "*pegou!*");
        }

        void Notify(string text, string icon = "backpack")
        {
            var phone = GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(Controls.Fill(text), icon);
        }
    }
}
