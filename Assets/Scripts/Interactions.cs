using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Conduz as acoes da Izzy com os gatos: carinho, comida, brinquedo, cura e caixa. Uma por vez.
    // Cada acao e uma sequencia (IEnumerator) que este componente avanca quadro a quadro; pode ser largada em qualquer
    // ponto, e Finish devolve tudo ao lugar: item reservado, objeto na mao, caixa nas costas, gato livre, Izzy andando.
    // Os momentos (pega, solta, contato, consumo) vem de eventos dos clipes (IzzyAnimSetup.Actions); se um evento nao
    // chega, o prazo dele segue a acao. O que ja foi gasto no evento nunca volta atras nem gasta de novo.
    [DefaultExecutionOrder(50)]
    public class Interactions : MonoBehaviour
    {
        public enum Phase { Livre, Iniciando, EmAndamento, Concluida, Cancelada, Falhou }

        public Phase State { get; private set; }
        public CatPartner Cat { get; private set; }
        public bool Running => stack.Count > 0;
        /// <summary>O que ela esta fazendo, pro HUD (nulo = nada que precise dizer).</summary>
        public string Doing { get; private set; }

        [Tooltip("Distancia maxima pra comecar uma interacao (m).")]
        public float range = 2.4f;
        [Tooltip("Confianca minima pra aceitar carinho. Metade do que pede a caixa.")]
        public float petTrust = 35f;

        sealed class Stop : Exception { public Stop(string m) : base(m) { } }

        readonly Stack<IEnumerator> stack = new();
        readonly HashSet<string> fired = new();
        Izzy izzy; Inventory inv; IzzyHands hands; IzzyFace face; Animator anim; Carrier box;
        string reserved;         // item separado pra esta acao e ainda nao gasto
        Action settle;           // o que falta pro resultado ficar coerente se parar depois do gasto
        GameObject extra;        // objeto solto da acao (estojo, pena)
        bool handed;             // o gato segue sozinho daqui
        bool canWalkAway;        // andar cancela
        float pushing;
        string cause;            // so pro log
        Vector3 last;

        void Awake() { izzy = GetComponent<Izzy>(); inv = GetComponent<Inventory>(); }

        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            hands = anim.gameObject.AddComponent<IzzyHands>();
            face = anim.gameObject.AddComponent<IzzyFace>();
            anim.gameObject.AddComponent<IzzyBody>();
            anim.gameObject.AddComponent<AnimRelay>().Fired += e => fired.Add(e);
            box = inv.carrierModel != null ? inv.carrierModel.GetComponent<Carrier>() : null;
        }

        // ================= o que da pra fazer =================
        public sealed class Option
        {
            public string id, icon, label, detail, reason;   // reason != null: aparece desligada, com o motivo
            public List<Option> sub;
            public Func<bool> run;
        }

        static readonly List<Option> none = new();

        /// <summary>Opcoes validas agora pra este gato (null = so a caixa ocupada).</summary>
        public List<Option> Options(CatPartner cat)
        {
            var list = new List<Option>();
            var inside = CatPartner.InCarrier;
            string lives = inside != null && inside.Street != null && inside.Street.resident && !Plaza.Near(transform.position) ? $"{inside.Name} mora na praça até a adoção. Solte lá" : null;
            if (cat == null || cat.Boxed)
            {
                if (inside == null) return none;
                list.Add(new Option { id = "caixa", icon = "inventory_2", label = $"Tirar {inside.Name} da caixa", detail = "Sai do seu lado, no chão", reason = lives, run = TakeOut });
                list.Add(new Option { id = "carinho", icon = "favorite", label = "Fazer carinho", reason = "Tire da caixa primeiro" });
                if (Hurt(inside) > Injury.Nenhum) list.Add(new Option { id = "cuidar", icon = "healing", label = "Cuidar de ferimento", reason = "Tire da caixa primeiro" });
                return list;
            }
            string scared = cat.Scared ? $"{cat.Name} se assustou. Espere um pouco, sem correr" : null;
            string shy = cat.Trusts(petTrust) ? null : "Ainda não confia em você. Agache por perto ou ofereça comida";

            list.Add(new Option { id = "carinho", icon = "favorite", label = "Fazer carinho", detail = cat.Trusts(70f) ? "Ele adora" : "Devagar, ainda está te conhecendo", reason = scared ?? shy, run = () => Pet(cat) });

            var food = new List<Option>();
            var toys = new List<Option>();
            foreach (var it in Items.All)
            {
                if (inv.Owned(it.id) == 0) continue;
                string busy = inv.Count(it.id) == 0 ? "Em uso" : null;
                if (it.food) food.Add(new Option { id = it.id, icon = it.icon, label = it.name, detail = $"x{inv.Count(it.id)}", reason = busy, run = () => Feed(cat, it) });
                if (it.toy != null)
                    toys.Add(new Option { id = it.id, icon = it.icon, label = it.name, detail = it.toy.kind == PlayKind.Buscar ? "jogar, ele traz" : it.toy.kind == PlayKind.Bater ? "jogar, ele brinca lá" : "você mexe a pena",
                                          reason = busy ?? (inv.Tired(cat) ? "Cansou de brincar" : null), run = () => Play(cat, it) });
            }
            if (food.Count > 0) list.Add(new Option { id = "comida", icon = "rice_bowl", label = "Dar comida", detail = "Escolha o alimento", reason = scared, sub = food });
            if (toys.Count > 0) list.Add(new Option { id = "brincar", icon = "bolinha", label = "Brincar", detail = "Escolha o brinquedo", reason = scared, sub = toys });

            var level = Hurt(cat);
            if (level > Injury.Nenhum)
            {
                var cure = CureFor(level, inv);
                list.Add(new Option { id = "cuidar", icon = "healing", label = "Cuidar de ferimento", detail = cure != null ? $"Usa 1 {cure.name.ToLower()} (tem {inv.Count(cure.id)})" : null,
                    reason = cure == null ? (level > Injury.Leve ? $"Este ferimento precisa de uma {Items.CureName(level)}" : "Falta uma cura leve. Compre no pet shop")
                           : scared ?? (cat.Trusts(70f) ? null : "Só deixa tratar quem já ganhou a confiança"), run = () => Treat(cat, cure) });
            }

            if (inside != null) list.Add(new Option { id = "caixa", icon = "inventory_2", label = $"Tirar {inside.Name} da caixa", detail = "A caixa leva um gato por vez", reason = lives, run = TakeOut });
            else if (inv.Owned("caixa") == 0) list.Add(new Option { id = "caixa", icon = "inventory_2", label = "Caixa de transporte", reason = inv.Stored("caixa") > 0 ? "A caixa está no baú, em casa" : "Você não tem caixa. Compre no pet shop" });
            else if (!inv.BoxEquipped) list.Add(new Option { id = "caixa", icon = "inventory_2", label = "Equipar caixa", detail = "Põe a caixa nas costas", run = () => { inv.EquipBox(true); return true; } });
            else list.Add(new Option { id = "caixa", icon = "inventory_2", label = "Colocar na caixa", detail = $"{inv.UsesLeft("caixa")} usos restantes", reason = scared ?? (cat.Trusts(70f) ? null : "Ainda não confia o bastante pra entrar"), run = () => PutIn(cat) });
            return list;
        }

        static Injury Hurt(CatPartner c) => c.Street != null ? c.Street.injury : Injury.Nenhum;

        /// <summary>Cura mais fraca da mochila que resolve este ferimento (null = nenhuma serve).</summary>
        public static Item CureFor(Injury level, Inventory inv)
        {
            Item best = null;
            if (level == Injury.Nenhum) return null;
            foreach (var it in Items.All)
                if (it.heals >= level && inv.Count(it.id) > 0 && (best == null || it.heals < best.heals)) best = it;
            return best;
        }

        /// <summary>Gato mais perto da Izzy com quem da pra comecar algo.</summary>
        public CatPartner Nearest()
        {
            CatPartner best = null;
            float bd = range;
            foreach (var c in FindObjectsByType<CatPartner>())
            {
                if (!c.Free) continue;
                var d = c.transform.position - transform.position;
                if (Mathf.Abs(d.y) > 0.6f) continue;
                d.y = 0f;
                if (d.magnitude < bd) { bd = d.magnitude; best = c; }
            }
            return best;
        }

        /// <summary>Item rapido (R): mesma acao da roda. Devolve o motivo se nao der.</summary>
        public string Quick(Item item)
        {
            var cat = Nearest();
            if (cat == null) return $"Nenhum gato perto pra usar {item.name}.";
            foreach (var o in Options(cat))
                if (o.sub != null && o.sub.Find(s => s.id == item.id) is { } pick)
                {
                    string why = o.reason ?? pick.reason;
                    if (why == null) pick.run();
                    return why;
                }
            return $"{item.name} não serve pra isso.";
        }

        // ================= acoes =================
        public bool Pet(CatPartner cat) => Begin(cat, null, PetFlow(), $"Fazendo carinho em {cat.Name}");
        public bool Feed(CatPartner cat, Item food) => Begin(cat, food.id, FeedFlow(food), $"Dando {food.name.ToLower()} para {cat.Name}");
        public bool Play(CatPartner cat, Item toy) => Begin(cat, toy.id, toy.toy.kind == PlayKind.Puxar ? PullFlow(toy) : ThrowFlow(toy), $"Brincando com {cat.Name}");
        public bool Treat(CatPartner cat, Item cure) => Begin(cat, cure.id, TreatFlow(cure), $"Cuidando de {cat.Name}");
        public bool PutIn(CatPartner cat) => inv.BoxEquipped && CatPartner.InCarrier == null && Begin(cat, null, PutInFlow(), $"Colocando {cat.Name} na caixa");
        public bool TakeOut() => CatPartner.InCarrier != null && Begin(null, null, TakeOutFlow(), $"Tirando {CatPartner.InCarrier.Name} da caixa");
        public bool Sit(Bench bench) => Begin(null, null, SitFlow(bench));
        public bool Sleep(Home bed) => Begin(null, null, SleepFlow(bed));
        /// <summary>Banho ou curativo no canto dos gatos, com o gato da caixa.</summary>
        public bool HomeCare(CatCorner corner, CatCorner.Care care)
        {
            var cat = CatPartner.InCarrier;
            if (cat == null || cat.Street == null || care == CatCorner.Care.Nada) return false;
            return Begin(null, care == CatCorner.Care.Curativo ? CatCorner.Cure : null, HomeCareFlow(corner, care), care == CatCorner.Care.Banho ? $"Dando banho em {cat.Name}" : $"Cuidando de {cat.Name}");
        }
        /// <summary>O reencontro na porta do tutor (dados ja gravados pelo Tutor.Deliver).</summary>
        public bool Deliver(Tutor tutor, StreetCat street) => Begin(null, null, DeliverFlow(tutor, street));
        /// <summary>Canteiro (PlantSpot): a semente so sai da mochila quando a mao chega na terra.</summary>
        public bool Plant(PlantSpot spot, Crop crop) => (spot.Plot.Empty || spot.Spent) && Begin(null, crop.seed, PlantFlow(spot, crop), $"Plantando {crop.name.ToLower()}");
        public bool Water(GardenBed bed) => bed.Dry && Begin(null, null, WaterFlow(bed), "Regando o canteiro");
        public bool Harvest(PlantSpot spot) => spot.Ripe && spot.User == null && Begin(null, null, HarvestFlow(spot), $"Colhendo {Items.Get(spot.Crop.product).name.ToLower()}");
        /// <summary>Comida da mochila no pote da praca.</summary>
        public bool FillBowl(FoodBowl bowl, Item food) => bowl.Empty && Begin(null, food.id, FillFlow(bowl, food), $"Pondo {food.name.ToLower()} no pote");
        /// <summary>Gato sem tutor sai da caixa e passa a morar na praca.</summary>
        public bool TakeIn(StreetCat cat, Shelter shelter) => cat.SoughtBy == null && StreetCat.Carried() == cat && Begin(null, null, TakeInFlow(cat, shelter), $"Acolhendo {cat.catName}");
        /// <summary>Adocao na feira. Vale e e gravada ja; a cena so mostra.</summary>
        public bool Adopt(Adopter tutor, StreetCat cat)
        {
            if (tutor.Now != Adopter.Match.Pode || Running || izzy.Acting) return false;
            cat.PromiseAdoption(tutor.tutorName);
            SaveNow();
            return Begin(null, null, AdoptFlow(tutor, cat));
        }
        static void SaveNow() => FindAnyObjectByType<SaveGame>()?.Save();
        public bool PickUp(ToyItem toy) => Begin(null, null, PickUpFlow(toy));

        public bool Take(LanternPickup lantern) => Begin(null, null, TakeFlow(lantern), "Pegando a lanterna");

        IEnumerator PetFlow()
        {
            Cat.FaceIzzy(true);
            yield return Approach(Cat.transform.position, 0.54f);
            yield return Present(-65f);   // de lado, cabeca pra mao direita dela
            var street = Cat.Street;
            bool wary = !Cat.Trusts(70f);
            Act("Carinho");
            hands.LookAt(() => Cat.Body.Crown);
            hands.Shape(Grip.Tocar);
            face.Show(wary ? Mood.Concentrada : Mood.Acolhedora);
            if (wary)   // cheira a mao antes; as vezes ainda nao e hora
            {
                Cat.Pose(7);
                Sound.Play("fareja", 0.7f, Cat);
                hands.ReachFor(() => Cat.Body.Muzzle + Cat.transform.forward * 0.13f);   // na frente do focinho, sem encostar
                yield return Wait(1.3f);
                if (UnityEngine.Random.value < 0.35f * (1f - street.Trust / 70f) * 2f)
                {
                    hands.ReachFor(null);
                    Cat.FaceIzzy(false);
                    Cat.Pose(3);
                    face.Show(Mood.Triste, 2.5f);
                    var back = Cat.transform.position - Flat(transform.position - Cat.transform.position) * 0.4f;
                    for (float t = 0f; t < 0.8f; t += Time.deltaTime) { if (CatBody.Free(back)) Cat.transform.position = Vector3.MoveTowards(Cat.transform.position, back, 0.55f * Time.deltaTime); yield return null; }
                    Cat.Say("*recua um pouco*");
                    Cat.Voice("resmungo", 0.4f);
                    throw new Stop($"{Cat.Name} ainda está com receio. Tente de novo com calma.");
                }
                Act("Carinho");
            }
            float stroke = -1f;
            // chega por cima e so entao encosta: em linha reta a mao cortaria a cabeca
            hands.Touch(() => { var (at, n) = Cat.PetPoint(stroke < 0f ? 0f : 0.5f - 0.5f * Mathf.Cos((Time.time - stroke) * 2.6f)); return (stroke < 0f ? at + n * 0.08f : at, n); });
            yield return On("contato", 1.6f);
            State = Phase.EmAndamento;
            stroke = Time.time;
            face.Show(Mood.Feliz);
            Cat.Pose(6);
            Cat.Voice("trinado");   // o ronrom vem do gato enquanto dura a pose (CatVoice)
            Cat.Hearts(3);
            for (float t = 0f, rub = 0f; t < 4f && !fired.Contains("solta"); t += Time.deltaTime)
            {
                if (t >= rub) { rub += 1.2f; Sound.Play("pelo", 0.75f, Cat, gap: 0.5f); }   // um deslizar por passada da mao
                yield return null;
            }
            Cat.Purr(4f);
            float touched = Time.time - stroke;
            hands.ReachFor(null);
            // Mesmo ritmo de ficar calma perto dele: ganho por segundo de contato, so no fim e so se ele ficou.
            if (street != null) street.Offer(street.trustGainWalk * touched, "*ronrona*"); else Cat.Say("*ronrona*");
            yield return On("carinho_fim", 0.8f);
        }

        IEnumerator FeedFlow(Item food)
        {
            Cat.FaceIzzy(true);
            yield return Approach(Cat.transform.position, 1.3f);
            Act("Oferecer");
            hands.LookAt(() => Cat.Body.Crown);
            var dir = Flat(Cat.transform.position - transform.position);
            var spot = transform.position + dir * 0.52f;
            yield return On("pega", 0.8f);
            var bowl = hands.Hold(Props.Spawn("Pote"), Grip.Aberta, 0.03f);
            face.Show(Mood.Acolhedora);
            Props.Spawn(food.prop, bowl.transform).transform.localPosition = Vector3.zero;
            Sound.Play(food.id == "sache" ? "sache" : "racao", 0.8f);
            hands.ReachFor(() => spot + Vector3.up * 0.07f);
            yield return On("oferece", 1.6f);
            bowl = hands.Release();
            Spend();
            State = Phase.EmAndamento;
            StartCoroutine(SetDown(bowl, spot));
            hands.ReachFor(null);
            handed = true;
            Cat.StartMeal(bowl, food);
            face.Show(Mood.Curiosa);
            for (float t = 0f; t < 6f && Cat.Engaged && !Cat.Ate; t += Time.deltaTime) yield return null;
            face.Show(Mood.Feliz, 2f);
            yield return Wait(0.6f);
        }

        // Pote desce os ultimos centimetros da mao ate o chao.
        static IEnumerator SetDown(GameObject g, Vector3 to)
        {
            to.y = GroundAt(to, to.y);
            for (float t = 0f; t < 1f && g != null; t += Time.deltaTime * 3.5f) { g.transform.SetPositionAndRotation(Vector3.Lerp(g.transform.position, to, t), Quaternion.identity); yield return null; }
            if (g == null) yield break;
            g.transform.position = to;
            Sound.Play("pote", 0.8f, g.transform);
        }

        IEnumerator ThrowFlow(Item item)
        {
            Cat.FaceIzzy(true);
            hands.Hold(Props.Spawn(item.prop), Grip.Brinquedo, item.toy.radius);
            face.Show(Mood.Concentrada);
            hands.ReachFor(() => transform.TransformPoint(0.22f, 1.0f, 0.32f));
            hands.LookAt(() => aim.Point);
            Sound.Play("pega", 0.6f);
            izzy.ActFace = Flat(Cat.transform.position - transform.position);
            yield return Aiming(item.toy, true);
            var target = aim.Point;
            aim.Hide();
            for (float t = 0f; t < 0.6f && Vector3.Angle(transform.forward, izzy.ActFace) > 8f; t += Time.deltaTime) yield return null;
            Act("Arremesso");
            hands.ReachFor(null);
            yield return On("arremessa", 1.0f);
            var held = hands.Release(Grip.Lancar);
            face.Show(Mood.Feliz, 3f);
            State = Phase.EmAndamento;
            reserved = null;   // daqui em diante quem devolve e o proprio brinquedo
            var toy = ToyItem.Throw(held, item, inv, Aim.Launch(held.transform.position, target + Vector3.up * item.toy.radius, item.toy.throwSpeed));
            Sound.Play("arremesso", 0.7f);
            hands.LookAt(() => toy != null ? toy.transform.position : target);
            handed = true;
            Cat.StartChase(toy, inv);
            yield return On("arremesso_fim", 1.0f);
            if (toy != null) hands.PointAt(toy.transform.position, 1.1f);   // "ali, vai!": o resto segue sem ela
        }

        IEnumerator PullFlow(Item item)
        {
            Cat.FaceIzzy(true);
            hands.Hold(Props.Spawn(item.prop), Grip.Agarrar, 0.012f);
            face.Show(Mood.Feliz);
            extra = Props.Spawn("Pena");
            var lure = extra.transform;
            var tip = new Func<Vector3>(() => hands.Held != null ? hands.Held.transform.TransformPoint(0f, 0.012f, 0.50f) : hands.Palm);
            var line = extra.AddComponent<LineRenderer>();
            Aim.Style(line, 0.006f, new Color(0.98f, 0.95f, 0.9f));
            line.positionCount = 7;
            lure.position = transform.position + transform.forward * 0.9f + Vector3.up * 0.2f;
            hands.ReachFor(() => transform.TransformPoint(0.16f, 0.98f, 0.42f));
            hands.pointAt = () => lure.position + Vector3.up * 1.15f;
            hands.LookAt(() => lure.position);
            aim.Begin(transform, Vector3.Lerp(transform.position, Cat.transform.position, 0.6f), item.toy.reach, 0.55f);
            canWalkAway = false;
            var chase = Cat.ChaseLure(lure, item.toy);
            State = Phase.EmAndamento;
            var vel = Vector3.zero;
            bool paid = false;
            float open = Time.time;
            try
            {
                for (float t = 0f; t < item.toy.seconds; t += Time.deltaTime)
                {
                    aim.Tick(null);
                    if (Time.time - open > 0.4f && Aim.Confirm) break;
                    izzy.ActFace = Flat(aim.Point - transform.position);
                    var want = aim.Point + Vector3.up * (0.13f + 0.05f * Mathf.Sin(Time.time * 7f));
                    vel += (want - lure.position) * 60f * Time.deltaTime;
                    vel *= Mathf.Exp(-9f * Time.deltaTime);
                    lure.position += vel * Time.deltaTime;
                    lure.rotation = Quaternion.Euler(vel.z * 14f, Time.time * 40f, -vel.x * 14f);
                    var a = tip();
                    for (int i = 0; i < 7; i++) { float u = i / 6f; line.SetPosition(i, Vector3.Lerp(a, lure.position, u) - Vector3.up * (0.12f * Mathf.Sin(u * Mathf.PI))); }
                    chase.MoveNext();
                    aim.PromptAbove("phishing", "Parar de brincar");
                    if (Cat.Taps > 0 && !paid) { paid = true; inv.Played(Cat, item); Cat.Hearts(2); }   // so ganha quando ele brincou de verdade
                    yield return null;
                }
            }
            finally { (chase as IDisposable)?.Dispose(); aim.Hide(); }
            Cat.Pose(1);
            if (!paid) Cat.Say("*perdeu o interesse*");
            hands.ReachFor(null);
            yield return Wait(0.4f);
        }

        IEnumerator TreatFlow(Item cure)
        {
            Cat.FaceIzzy(true);
            yield return Approach(Cat.transform.position, 0.56f);
            Cat.Pose(1);
            yield return Present(38f);   // sentado, meio de lado: a pata ferida fica pra ela
            var toMe = Flat(transform.position - Cat.transform.position);
            Act("Tratar");
            face.Show(Mood.Concentrada);
            hands.LookAt(() => Cat.HurtPaw.position);
            yield return On("abre", 1.0f);
            extra = Props.Spawn("Estojo");
            var side = transform.position + transform.right * 0.42f + transform.forward * 0.28f;
            side.y = GroundAt(side, transform.position.y);
            extra.transform.SetPositionAndRotation(side, Quaternion.LookRotation(-transform.right + transform.forward * 0.6f));
            Sound.Play("estojo", 0.8f);
            hands.Hold(Props.Spawn(cure.prop), Grip.Pinca, 0.015f);
            hands.ReachFor(() => extra != null ? extra.transform.position + Vector3.up * 0.15f : hands.Palm);
            yield return On("aplica", 1.8f);
            Spend();
            State = Phase.EmAndamento;
            var street = Cat.Street;
            settle = () => street.Heal(cure.heals);   // gastou: o curativo vale mesmo se parar no meio
            var paw = Cat.HurtPaw;
            hands.ReachFor(() => paw.position - Vector3.up * 0.03f + toMe * 0.03f + new Vector3(Mathf.Sin(Time.time * 7f), Mathf.Cos(Time.time * 5f), 0f) * 0.018f);
            Sound.Play("gaze", 0.9f);
            yield return Wait(1.1f);
            yield return On("faixa", 3f);
            Cat.Bandage();
            Cat.Voice("trinado");
            Sound.Play("fita", 0.8f);
            yield return On("tratar_fim", 2f);
            Settle();
            Cat.Hearts(2);
            face.Show(Mood.Feliz, 2f);
            hands.ReachFor(null);
            yield return Wait(0.5f);
        }

        IEnumerator PutInFlow()
        {
            Cat.FaceIzzy(true);
            yield return Approach(Cat.transform.position, 1.6f);
            var dir = Flat(Cat.transform.position - transform.position);
            yield return BoxDown(dir);
            Cat.FaceIzzy(false);
            box.Door(true);
            hands.LookAt(() => Cat.Body.Crown);
            yield return Wait(0.35f);
            yield return Cat.WalkInto(box);
            if (!inv.BoxIn(Cat)) throw new Stop(null);   // ja avisou o motivo
            State = Phase.EmAndamento;
            Cat.EnterBox();
            Cat.Voice();
            Cat.Say($"*{Cat.Name} confiou em você!*", 2.5f);
            box.Door(false);
            yield return Wait(0.45f);
            yield return BoxUp();
            if (Cat.Street is { resident: false, SoughtBy: null } s && Plaza.Instance != null) Ui.Toast("home", $"Ninguém procura {s.catName}. Pode morar num abrigo da Praça dos Gatos até a feira de adoção.");
        }

        IEnumerator TakeOutFlow()
        {
            if (!ExitSpot(out var dir, out var exit)) throw new Stop("Aqui não tem espaço livre pro gato sair. Vá pra um lugar mais aberto.");
            izzy.ActFace = dir;
            for (float t = 0f; t < 0.9f && Vector3.Angle(transform.forward, dir) > 5f; t += Time.deltaTime) yield return null;
            yield return BoxDown(dir);
            canWalkAway = false;
            var cat = CatPartner.InCarrier;
            box.Door(true);
            hands.LookAt(() => cat.Body.Crown);
            yield return Wait(0.4f);
            State = Phase.EmAndamento;
            cat.ExitBox();
            settle = () => inv.BoxOut();
            Cat = cat;
            cat.Engage();
            yield return cat.StepOut(box, exit);
            cat.FaceIzzy(true);
            cat.Say("*se espreguiça*");
            Sound.Play("espreguica", 0.7f, cat, group: Sound.Group.Voz);
            cat.Pose(4);
            box.Door(false);
            yield return BoxUp();
            Settle();
        }

        IEnumerator BoxDown(Vector3 dir)
        {
            var at = transform.position + dir * 0.70f;
            at.y = GroundAt(at, transform.position.y);
            Act("Caixa");
            yield return On("tira", 0.8f);
            Grab();
            Sound.Play("caixa_pega", 0.8f);
            yield return box.ToGround(at, Quaternion.LookRotation(dir), 0.75f);
            Sound.Play("caixa_chao", 0.9f);
            LetGo();
        }

        IEnumerator BoxUp()
        {
            Act("CaixaCostas");
            Grab();
            yield return On("levanta", 0.7f);
            box.ToBack(0.8f);
            Sound.Play("caixa_pega", 0.8f);
            yield return Wait(0.3f);
            LetGo();
            yield return On("costas", 1f);
        }

        // Uma mao de cada lado da caixa.
        void Grab()
        {
            hands.Shape(Grip.Agarrar, Grip.Agarrar);
            hands.ReachBoth(() => BoxSide(1f), () => BoxSide(-1f));
        }
        Vector3 BoxSide(float side)
        {
            var c = box.transform.TransformPoint(0f, 0.24f, 0f);
            var across = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            return c + across * (side * 0.20f) - transform.forward * 0.10f;
        }
        void LetGo() { hands.ReachBoth(null, null); hands.Shape(Grip.Relaxada, Grip.Relaxada); }

        // De costas pro banco, senta; andar levanta (o Esc tambem).
        IEnumerator SitFlow(Bench bench)
        {
            var seat = bench.transform;
            float side = Mathf.Clamp(Vector3.Dot(transform.position - seat.position, seat.right), -0.45f, 0.45f);
            Vector3 Ahead(float d) { var p = seat.position + seat.right * side + seat.forward * d; p.y = transform.position.y; return p; }
            Solid(bench, false);   // senao ela sobe no assento como se fosse degrau
            try
            {
                yield return StepTo(Ahead(SeatAhead));
                if (FlatDist(Ahead(SeatAhead)) > 0.3f) throw new Stop("Tem algo no caminho até o banco.");
                izzy.ActFace = seat.forward;
                for (float t = 0f; t < 1f && Vector3.Angle(transform.forward, seat.forward) > 4f; t += Time.deltaTime) yield return null;
                canWalkAway = false;
                Act("Sentar");
                Sound.Play("sentar", 0.35f);
                face.Show(Mood.Acolhedora);
                yield return On("sentou", 2.5f);
                State = Phase.EmAndamento;
                face.Free();
                if (Fair.Ahead && Plaza.Near(seat.position)) yield return WaitForFair();
                while (izzy.RawMove < 0.3f) yield return null;
                Act("Levantar");
                yield return On("levantou", 2.5f);
                anim.CrossFadeInFixedTime("Parada", 0.25f, 0);
                yield return StepTo(Ahead(0.62f));
            }
            finally { Solid(bench, true); }
        }
        // Sabado, no banco da praca: pergunta, escurece, anoitece e a feira esta aberta. So passa o tempo depois do sim.
        IEnumerator WaitForFair()
        {
            bool? wait = null;
            izzy.Frozen = true;
            Ui.Confirm("favorite", "Esperar a feira?", "A feira de adoção começa à noite, aqui na praça. A Izzy fica no banco até lá, e o resto do dia passa.", "Esperar a feira", "Só sentar", () => wait = true, () => wait = false);
            try { while (wait == null) yield return null; }
            finally { izzy.Frozen = false; }
            if (wait != true) yield break;
            var curtain = FindAnyObjectByType<Home>();
            try
            {
                if (curtain != null) curtain.Caption("Algumas horas depois...");
                for (float t = 0f; t < 1f; t += Time.deltaTime * 1.2f) { if (curtain != null) curtain.Dark(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                if (curtain != null) curtain.Dark(1f);
                GameTime.Instance.Evening();   // grava o jogo (PeriodChanged)
                yield return Wait(1.4f);
                for (float t = 0f; t < 1f; t += Time.deltaTime * 0.9f) { if (curtain != null) curtain.Dark(1f - Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            }
            finally { if (curtain != null) curtain.Dark(0f); }
            face.Show(Mood.Feliz, 3f);
            Ui.Toast("favorite", "A feira de adoção começou!");
        }

        // A caixa desce na frente da casinha, a grade abre e o gato vai direto da caixa pra cama dele.
        // Depois que a grade abre ja vale: largou no meio, ele esta na praca do mesmo jeito.
        IEnumerator TakeInFlow(StreetCat street, Shelter shelter)
        {
            var cat = street.GetComponent<CatPartner>();
            var f = shelter.transform.forward;
            bool back = street.resident;
            var stand = shelter.transform.position + f * 2.0f; stand.y = transform.position.y;
            yield return StepTo(stand);
            if (FlatDist(stand) > 1f) throw new Stop("Tem algo na frente do abrigo.");
            var to = Flat(shelter.transform.position - transform.position);   // gato no caminho: ela para ao lado e aponta a caixa pra porta
            izzy.ActFace = to;
            for (float t = 0f; t < 1f && Vector3.Angle(transform.forward, to) > 5f; t += Time.deltaTime) yield return null;
            yield return BoxDown(to);
            canWalkAway = false;
            box.Door(true);
            hands.LookAt(() => cat.Body.Crown);
            face.Show(Mood.Acolhedora);
            yield return Wait(0.4f);
            var home = street.TakeIn(shelter.id);
            bool here = home == shelter;
            settle = () =>
            {
                street.Settled();
                inv.BoxOut();
                if (here && cat.House != null) cat.House.Welcome(shelter);
                SaveNow();
            };
            State = Phase.EmAndamento;
            cat.ExitBox();
            Cat = cat;
            cat.Engage();
            yield return cat.StepOut(box, shelter.door.position);
            if (here)
            {
                yield return cat.Glide(shelter.bed.position, 0.45f, 0.05f, 4f);
                cat.Voice("trinado");
                cat.Hearts(3);
            }
            box.Door(false);
            hands.LookAt(null);
            Settle();
            cat.Disengage();   // daqui em diante a vida e dele
            Cat = null;
            face.Show(Mood.Feliz, 3f);
            if (!back) Ui.Toast("home", here ? $"{street.catName} agora mora na praça. A feira de adoção é {Fair.When(GameTime.Instance.Day, GameTime.Instance.Current)}." : $"Os abrigos estão cheios. {street.catName} fica na praça e dorme nas camas de todos.");
            yield return BoxUp();
        }

        IEnumerator FillFlow(FoodBowl bowl, Item food)
        {
            yield return Approach(bowl.transform.position, 0.62f);
            Act("Oferecer");
            hands.LookAt(() => bowl.transform.position);
            yield return On("pega", 0.8f);
            hands.Hold(Props.Spawn(food.prop), Grip.Aberta, 0.03f);
            Sound.Play(food.id == "sache" ? "sache" : "racao", 0.8f);
            hands.ReachFor(() => bowl.transform.position + Vector3.up * 0.16f);
            yield return On("oferece", 1.6f);
            Destroy(hands.Release());
            if (!bowl.Fill(food)) throw new Stop("O pote já tem comida.");
            Spend();   // no mesmo quadro: ou esta no pote, ou na mochila
            State = Phase.EmAndamento;
            Sound.Play("pote", 0.7f, bowl);
            hands.ReachFor(null);
            face.Show(Mood.Feliz, 2f);
            yield return Wait(0.6f);
        }

        // O gato do pedido vem ate o tutor dele, os dois se conhecem e a Izzy acena.
        IEnumerator AdoptFlow(Adopter tutor, StreetCat street)
        {
            var cat = street.GetComponent<CatPartner>();
            var home = tutor.transform;
            canWalkAway = false;
            string name = street.catName, by = tutor.tutorName;
            var at = home.position + home.forward * 0.75f;
            settle = () =>
            {
                street.Adopted();
                cat.transform.position = new Vector3(at.x, cat.transform.position.y, at.z);
                FindAnyObjectByType<Whiskbook>()?.AddPost(Fair.Host, $"{name} ganhou uma casa hoje! Vai morar com {by}.");
                SaveNow();
            };
            State = Phase.EmAndamento;
            hands.LookAt(() => cat.Body.Crown);
            face.Show(Mood.Acolhedora);
            if (street.TryGetComponent<HouseCat>(out var life)) yield return life.Come(at, 1.3f);
            if (cat.Free && Vector3.Distance(cat.transform.position, at) < 1.5f)
            {
                yield return cat.Glide(at, 0.6f, 0.05f, 3f);
                for (float t = 0f; t < 1.2f && cat.Body.Face(home.position - cat.transform.position) > 4f; t += Time.deltaTime) yield return null;
                cat.Pose(6);
                cat.Purr(6f);
                cat.Hearts(3);
                Sound.Motif("entrega");
                face.Show(Mood.Feliz, 4f);
                hands.LookAt(null);
                hands.Wave(home, 0f, 1.7f);
                yield return Wait(2.6f);
                cat.Pose(1);
            }
            Settle();
        }

        IEnumerator StepTo(Vector3 p)
        {
            izzy.ActGoal = p;
            for (float t = 0f; t < 2.2f && FlatDist(p) > 0.04f; t += Time.deltaTime) yield return null;
            izzy.ActGoal = null;
        }

        // Senta na beira da cama, a luz apaga, chega o proximo periodo, ela levanta. No escuro ninguem ve o corpo dela atravessar o tempo.
        IEnumerator SleepFlow(Home bed)
        {
            var side = bed.transform;
            var cc = GetComponent<CharacterController>();
            if (bed.bed != null) Physics.IgnoreCollision(cc, bed.bed, true);
            canWalkAway = false;
            var view = Camera.main != null ? Camera.main.GetComponent<TopDownCamera>() : null;
            try
            {
                yield return StepTo(side.position);
                if (FlatDist(side.position) > 0.35f) throw new Stop("Tem algo no caminho até a cama.");
                izzy.ActFace = side.forward;
                for (float t = 0f; t < 1f && Vector3.Angle(transform.forward, side.forward) > 4f; t += Time.deltaTime) yield return null;
                Home.Asleep = true;
                if (box != null && box.isActiveAndEnabled) yield return BoxDown(side.forward);   // ninguem deita com a caixa nas costas
                if (view != null) view.sceneDistance = 9f;
                Act("Sentar");
                face.Show(Mood.Acolhedora);
                yield return On("sentou", 2.5f);
                yield return Lie(bed);
                for (float t = 0f; t < 1f; t += Time.deltaTime * 1.1f) { bed.Dark(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                State = Phase.EmAndamento;
                bed.WakeUp();
                yield return Wait(0.4f);
                Rise();
                yield return Wait(1.7f);
                face.Show(Mood.Feliz, 3f);
                for (float t = 0f; t < 1f; t += Time.deltaTime * 0.8f) { bed.Dark(1f - Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                Act("Levantar");
                yield return On("levantou", 2.5f);
                anim.CrossFadeInFixedTime("Parada", 0.25f, 0);
                yield return StepTo(side.position + side.forward * 0.4f);
            }
            finally
            {
                bed.Dark(0f);
                Rise();
                if (box != null) box.ToBack(0.3f);
                bed.Lamp(1f);
                if (view != null) view.sceneDistance = 0f;
                Home.Asleep = false;
                if (bed.bed != null) Physics.IgnoreCollision(cc, bed.bed, false);
            }
        }

        // Da beira da cama pro travesseiro: o corpo deita inteiro (so o modelo; a capsula fica no chao) e o abajur apaga.
        Vector3 bodyAt; Quaternion bodyTurn;
        IEnumerator Lie(Home bed)
        {
            var m = anim.transform;
            m.GetLocalPositionAndRotation(out bodyAt, out bodyTurn);
            m.GetPositionAndRotation(out var from, out var turn);
            var up = (bed.pillow - bed.feet).normalized;
            var flat = Quaternion.LookRotation(Vector3.up, up) * (Quaternion.Inverse(transform.rotation) * turn);   // de barriga pra cima; o modelo tem o seu proprio giro
            izzy.Lying = true;
            m.GetComponent<IzzyBody>().enabled = false;   // os pes sairam do chao
            anim.CrossFadeInFixedTime("Parada", 0.9f, 0);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float u = Ease.InOut(t / 1.5f);
                m.SetPositionAndRotation(Vector3.Lerp(from, bed.feet, u) + Vector3.up * (0.22f * Mathf.Sin(u * Mathf.PI)), Quaternion.Slerp(turn, flat, u));
                if (t > 0.7f) face.Sleeping = true;
                yield return null;
            }
            m.SetPositionAndRotation(bed.feet, flat);
            yield return Wait(0.3f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { bed.Lamp(1f - t / 0.5f); yield return null; }
            bed.Lamp(0f);
        }

        // No escuro ela volta a estar sentada na beira.
        void Rise()
        {
            if (!izzy.Lying) return;
            izzy.Lying = false;
            if (box != null) box.ToBack(0f);
            anim.transform.SetLocalPositionAndRotation(bodyAt, bodyTurn);
            anim.Play("Sentada", 0, 0f);
            anim.GetComponent<IzzyBody>().enabled = true;
            face.Sleeping = false;
            foreach (var h in GetComponentsInChildren<HairSpring>()) h.ResetPose();
        }

        // O gato pula da caixa pra bacia (ou pro tapete), e cuidado e volta. Largou no meio: ele volta pra caixa e nada foi gasto.
        IEnumerator HomeCareFlow(CatCorner corner, CatCorner.Care care)
        {
            var cat = CatPartner.InCarrier;
            var street = cat.Street;
            bool bath = care == CatCorner.Care.Banho;
            var place = bath ? corner.tub : corner.floor;
            yield return StepTo(corner.transform.position);
            izzy.ActFace = Flat(place.position - transform.position);
            for (float t = 0f; t < 1f && Vector3.Angle(transform.forward, izzy.ActFace) > 5f; t += Time.deltaTime) yield return null;
            canWalkAway = false;
            cat.ExitBox();
            Cat = cat;
            cat.Engage();
            try
            {
                yield return HopAround(cat, place.position);
                if (bath) yield return Wash(corner, street);
                else yield return TreatFlow(Items.Get(CatCorner.Cure));
                hands.LookAt(null);   // ele vai pular pras costas dela: seguindo com os olhos, a cabeca girava pra tras
                yield return Wait(0.5f);
                cat.FaceIzzy(false);
                yield return HopAround(cat, box.seat.position);
            }
            finally { if (!cat.Boxed) cat.EnterBox(); }
        }

        // Das costas dela pro chao e de volta: em linha reta o gato atravessava a cabeca dela.
        IEnumerator HopAround(CatPartner cat, Vector3 to)
        {
            foreach (float s in new[] { 1f, -1f })
            {
                var side = transform.position + transform.right * (0.7f * s) - transform.forward * 0.15f;
                side.y = GroundAt(side, transform.position.y);
                if (!CatBody.Free(side)) continue;
                yield return cat.Hop(side);
                break;
            }
            yield return cat.Hop(to);
        }

        IEnumerator Wash(CatCorner corner, StreetCat street)
        {
            Cat.Body.airborne = true;   // a altura e a da bacia, nao a do chao
            Cat.Pose(1);
            Cat.FaceIzzy(true);
            hands.LookAt(() => Cat.Body.Crown);
            face.Show(Mood.Acolhedora);
            Act("Carinho");
            hands.Shape(Grip.Tocar);
            hands.ReachFor(() => Cat.Body.Crown + new Vector3(Mathf.Sin(Time.time * 6f), 0.2f, Mathf.Cos(Time.time * 5f)) * 0.06f);
            State = Phase.EmAndamento;
            Cat.Voice("resmungo", 0.5f);   // banho ninguem ama
            var rest = Array.ConvertAll(corner.foam, f => f.localScale);
            try
            {
                for (float t = 0f, drop = 0f; t < 3.2f; t += Time.deltaTime)
                {
                    if (t >= drop) { drop += 0.8f; Cat.Hearts(2, "water_drop", "icon--sky"); Sound.Play("agua", 0.8f, Cat, gap: 3f); }
                    if (t > 2.2f && street.dirty) { street.Clean(); Cat.Hearts(3, "auto_awesome", "icon--honey"); }
                    float puff = 1f + 0.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3.2f));
                    for (int i = 0; i < rest.Length; i++) corner.foam[i].localScale = rest[i] * (puff + 0.12f * Mathf.Sin(Time.time * 5f + i * 2f));
                    yield return null;
                }
            }
            finally { for (int i = 0; i < rest.Length; i++) if (corner.foam[i] != null) corner.foam[i].localScale = rest[i]; }
            hands.ReachFor(null);
            Cat.Hearts(2);
            face.Show(Mood.Feliz, 2f);
        }

        void Solid(Bench bench, bool on) { if (bench != null) foreach (var c in bench.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(GetComponent<CharacterController>(), c, !on); }
        const float SeatAhead = 0.18f;   // onde ela para antes de sentar: o quadril do clipe recua isto (IzzyGaits.Seat)

        /// <summary>Cena conduzida: HUD, etiquetas e avisos esperam.</summary>
        public static bool Scene { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetScene() => Scene = false;
        float sceneAt;
        const float SceneDistance = 6.5f;
        UnityEngine.UIElements.VisualElement skip;

        // A caixa desce, ela para, reconhece e corre; o tutor leva as maos ao peito e se abaixa; a Izzy acena por ultimo.
        // Largou no meio (botao, troca de lugar): o settle poe tudo como a cena deixaria.
        IEnumerator DeliverFlow(Tutor tutor, StreetCat street)
        {
            var cat = street.GetComponent<CatPartner>();
            var home = tutor.transform;
            canWalkAway = false;
            settle = () =>
            {
                if (cat.Boxed) { cat.ExitBox(); cat.transform.position = home.position + home.forward * 0.62f; }
                street.HandOver();
                inv.BoxOut();
                tutor.Welcomed();
            };
            Scene = true; sceneAt = Time.time;
            skip ??= Skip();
            var view = Camera.main != null ? Camera.main.GetComponent<TopDownCamera>() : null;
            try
            {
                // de lado: nem na frente da camera nem no caminho da gata
                Vector3 Stand(float a) => home.position + Quaternion.Euler(0f, a, 0f) * home.forward * 2.15f;
                float near = Vector3.SignedAngle(home.forward, Flat(transform.position - home.position), Vector3.up) < 0f ? -48f : 48f;
                var spot = CatBody.Free(Stand(near)) ? Stand(near) : Stand(-near);
                if (view != null) { view.sceneWith = home; view.sceneDistance = SceneDistance; }
                hands.LookAt(() => home.position + Vector3.up * 1.3f);
                yield return StepTo(spot);
                var dir = Flat(home.position + home.forward * 1.45f - transform.position);
                izzy.ActFace = dir;
                for (float t = 0f; t < 0.6f && Vector3.Angle(transform.forward, dir) > 6f; t += Time.deltaTime) yield return null;
                yield return BoxDown(dir);
                State = Phase.EmAndamento;
                box.Door(true);
                hands.LookAt(() => cat.Body.Crown);
                yield return Wait(0.3f);
                cat.ExitBox();
                Cat = cat;
                cat.Engage();
                var exit = transform.position + dir * 1.5f; exit.y = GroundAt(exit, transform.position.y);
                yield return cat.StepOut(box, exit);
                cat.Pose(0);
                for (float t = 0f; t < 0.4f; t += Time.deltaTime) { cat.Body.LookAt(home.position + Vector3.up * 1.3f); yield return null; }
                cat.Say($"*{cat.Name} reconheceu {(tutor.tutorName.StartsWith("Dona") ? "a tutora" : "o tutor")}!*", 2.2f);
                cat.Pose(-1);
                Sound.Motif("entrega");
                bool arms = false;
                for (float t = 0f; t < 2.5f; t += Time.deltaTime)
                {
                    float left = Vector3.Distance(cat.transform.position, home.position);
                    if (!arms && left < 1.15f) { arms = true; tutor.HandsToChest(true); }
                    if (cat.Body.Walk(home.position, 2.6f, 0.66f) || left < 0.85f) break;
                    yield return null;
                }
                tutor.HandsToChest(true);
                yield return Wait(0.3f);
                tutor.Kneel(cat);
                cat.Purr(9f);
                face.Show(Mood.Feliz);
                cat.Hearts(3);
                for (float t = 0f; t < 2.4f; t += Time.deltaTime)
                {
                    cat.Body.Face(home.position - cat.transform.position);
                    cat.Pose(t > 0.35f ? 6 : 1);
                    if (t > 0.9f && !waved) { waved = true; box.Door(false); hands.LookAt(null); hands.Wave(home, 0f, 1.7f); }
                    yield return null;
                }
            }
            finally
            {
                Scene = waved = false;
                Ui.Fade(skip, false);
                if (view != null) { view.sceneWith = null; view.sceneDistance = 0f; }
                tutor.Rise();
            }
        }
        bool waved;

        static UnityEngine.UIElements.VisualElement Skip()
        {
            var e = Ui.El("doing away", Ui.Layer("screens"));
            e.pickingMode = UnityEngine.UIElements.PickingMode.Ignore;
            Ui.Hint("Interact", "Pular", e);
            return e;
        }

        IEnumerator PickUpFlow(ToyItem toy)
        {
            izzy.ActFace = Flat(toy.transform.position - transform.position);
            yield return Approach(toy.transform.position, 0.7f);
            Act("Pegar");
            var at = toy.transform.position;
            hands.LookAt(() => at);
            hands.ReachFor(() => at);
            hands.Shape(Grip.Aberta);
            yield return On("recolhe", 1f);
            hands.Shape(Grip.Agarrar);
            if (toy != null)
            {
                Sound.Play("guarda", 0.8f);
                Ui.Toast(toy.item.icon, $"{toy.item.name} de volta na mochila.");
                toy.Return();
            }
            hands.ReachFor(null);
            yield return On("pegar_fim", 0.8f);
        }

        // So sai da mesa quando a mao chega nela: largar antes nao muda nada.
        IEnumerator TakeFlow(LanternPickup lantern)
        {
            var at = lantern.transform.position;
            izzy.ActFace = Flat(at - transform.position);
            yield return Approach(at, 0.62f);
            Act("Pegar");
            hands.LookAt(() => at);
            hands.Shape(Grip.Aberta);
            hands.ReachFor(() => at);
            yield return On("recolhe", 1f);
            if (!lantern.Give(inv)) throw new Stop("A Izzy já tem uma lanterna.");
            State = Phase.EmAndamento;
            hands.Hold(Props.Spawn("Lanterna"), Grip.Agarrar, 0.0185f);
            hands.LookAt(() => hands.Palm);
            hands.ReachFor(() => transform.TransformPoint(0.17f, 0.62f, 0.38f));
            Sound.Play("pega", 0.7f);
            Ui.Toast("flashlight", Controls.Fill("Lanterna na mochila. {Lantern} acende e apaga; segure para guardar."));
            face.Show(Mood.Feliz, 2f);
            yield return On("pegar_fim", 0.8f);
            yield return Wait(0.6f);
            Sound.Play("guarda", 0.6f);
            FindAnyObjectByType<SaveGame>()?.Save();
        }

        // ---------- canteiros ----------
        IEnumerator PlantFlow(PlantSpot spot, Crop crop)
        {
            var soil = spot.transform.position;
            yield return Beside(spot.Bed, soil);
            face.Show(Mood.Concentrada);
            Act("Pegar");
            hands.LookAt(() => soil);
            hands.Shape(Grip.Pinca);
            hands.ReachFor(() => soil + Vector3.up * 0.07f);
            yield return On("recolhe", 1f);
            if (!spot.Plot.Sow(crop)) throw new Stop("Esta vaga já tem planta.");
            Spend();   // no mesmo quadro: ou plantou e gastou, ou nada
            State = Phase.EmAndamento;
            spot.Show(true);
            Sound.Play("racao", 0.35f, spot);
            hands.Shape(Grip.Aberta);
            hands.ReachFor(() => soil + new Vector3(Mathf.Sin(Time.time * 5f) * 0.05f, 0.06f + 0.025f * Mathf.Sin(Time.time * 11f), 0f));   // alisa a terra por cima
            yield return Wait(0.8f);
            hands.ReachFor(null);
            face.Show(Mood.Feliz, 2f);
            Ui.Toast("water_drop", $"{crop.name}: semente plantada. Regue hoje para ela crescer esta noite.");
        }

        IEnumerator HarvestFlow(PlantSpot spot)
        {
            var at = spot.transform.position;
            spot.User = this;
            try
            {
            yield return Beside(spot.Bed, at);
            Act("Pegar");
            hands.LookAt(() => at + Vector3.up * 0.1f);
            hands.Shape(Grip.Aberta);
            hands.ReachFor(() => at + Vector3.up * 0.1f);
            yield return On("recolhe", 1f);
            var crop = spot.Crop;
            if (!spot.Harvest(inv)) throw new Stop(null);
            spot.User = null;
            State = Phase.EmAndamento;
            var got = Items.Get(crop.product);
            var bunch = Instantiate(crop.stages[^1]); bunch.transform.localScale *= 0.62f;
            hands.Hold(bunch, Grip.Pinca, 0.015f);
            Sound.Play("pega", 0.6f, spot);
            Ui.Toast(got.icon, $"{got.name} na mochila: +{crop.yield}.");
            face.Show(Mood.Feliz, 2f);
            hands.LookAt(() => hands.Palm);
            hands.ReachFor(() => transform.TransformPoint(0.14f, 0.95f, 0.36f));
            yield return On("pegar_fim", 0.8f);
            yield return Wait(0.5f);
            Sound.Play("guarda", 0.6f);
            }
            finally { if (spot.User == this) spot.User = null; }
        }

        // Pega o regador do tampo, rega cada vaga com sede e devolve. Largou no meio: vale o que ja molhou e o regador volta pro lugar.
        IEnumerator WaterFlow(GardenBed bed)
        {
            var rest = bed.can.position;
            var nearCan = Vector3.Lerp(bed.spots[1].transform.position, rest, 0.62f);
            yield return Beside(bed.transform, nearCan);
            var side = Flat(Vector3.Dot(transform.position - bed.transform.position, bed.transform.forward) < 0f ? -bed.transform.forward : bed.transform.forward);
            canWalkAway = false;
            try
            {
                Act("Pegar");
                hands.LookAt(() => rest);
                hands.Shape(Grip.Aberta);
                hands.ReachFor(() => rest);
                yield return On("recolhe", 1f);
                bed.can.gameObject.SetActive(false);
                var can = hands.Hold(Props.Spawn("Regador"), Grip.Agarrar, 0.012f).transform;
                var rose = can.GetComponentsInChildren<Transform>()[^1];
                foreach (var t in can.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Bico")) rose = t;
                Sound.Play("pega", 0.6f, bed);
                hands.ReachFor(() => transform.TransformPoint(0.2f, 0.86f, 0.3f));
                yield return On("pegar_fim", 0.8f);
                anim.CrossFadeInFixedTime("Parada", 0.35f, 0);
                yield return Wait(0.25f);
                State = Phase.EmAndamento;
                var order = new List<PlantSpot>(bed.spots);
                order.Sort((a, b) => FlatDist(a.transform.position).CompareTo(FlatDist(b.transform.position)));
                foreach (var spot in order)
                {
                    if (!spot.Thirsty) continue;
                    var soil = spot.transform.position;
                    var stand = soil + side * 0.72f; stand.y = transform.position.y;
                    hands.LookAt(() => soil);   // antes de andar: olhando o vaso que ficou pra tras a cabeca tombava
                    if (FlatDist(stand) > 0.22f) yield return StepTo(stand);
                    izzy.ActFace = -side;
                    hands.ReachFor(() => soil + side * 0.40f + Vector3.up * 0.60f);
                    yield return Wait(0.3f);
                    var down = Flat(soil - transform.position);
                    float tip = 0f, drip = 0f;
                    hands.pointAt = () => hands.GripPoint + Quaternion.AngleAxis(48f * tip, Vector3.Cross(Vector3.up, down)) * down;
                    for (; tip < 1f; tip += Time.deltaTime * 3.2f) yield return null;
                    tip = 1f;
                    Sound.Play("agua", 0.45f, bed, gap: 1.5f);
                    for (float t = 0f; t < 1.15f; t += Time.deltaTime)
                    {
                        for (drip += Time.deltaTime * 75f; drip >= 1f; drip--) bed.Drop(rose, soil);
                        spot.Wet(Mathf.Clamp01(t / 0.95f));
                        yield return null;
                    }
                    spot.Plot.Water(spot.Crop);
                    spot.Show(false);
                    for (; tip > 0f; tip -= Time.deltaTime * 4f) yield return null;
                    hands.pointAt = null;
                }
                hands.LookAt(() => rest);
                hands.ReachFor(() => transform.TransformPoint(0.2f, 0.86f, 0.3f));
                var back = nearCan + side * 0.68f; back.y = transform.position.y;
                yield return StepTo(back);
                izzy.ActFace = -side;
                Act("Pegar");
                hands.ReachFor(() => rest);
                yield return On("recolhe", 1f);
                Destroy(hands.Release());
                bed.can.gameObject.SetActive(true);
                Sound.Play("pote", 0.4f, bed);
                hands.ReachFor(null);
                face.Show(Mood.Feliz, 2f);
                yield return On("pegar_fim", 0.8f);
            }
            finally
            {
                bed.can.gameObject.SetActive(true);
                foreach (var s in bed.spots) s.Show(false);   // cancelou no meio de uma vaga: a terra volta a dizer a verdade
            }
        }

        // De pe ao lado do canteiro, no lado em que ela ja esta, virada pra este ponto.
        IEnumerator Beside(Transform bed, Vector3 at)
        {
            var n = Flat(Vector3.Dot(transform.position - bed.position, bed.forward) < 0f ? -bed.forward : bed.forward);
            var goal = at + n * 0.68f; goal.y = transform.position.y;
            yield return StepTo(goal);
            if (FlatDist(goal) > 0.3f) throw new Stop("Tem algo na frente do canteiro. Tente pelo outro lado.");
            izzy.ActFace = -n;
            for (float t = 0f; t < 0.8f && Vector3.Angle(transform.forward, -n) > 6f; t += Time.deltaTime) yield return null;
        }

        // ================= passos comuns =================
        IEnumerator Approach(Vector3 center, float dist)
        {
            var away = transform.position - center; away.y = 0f;
            var dir = away.sqrMagnitude < 0.01f ? -transform.forward : away.normalized;
            // entre a camera e o gato ela esconderia o gesto: chega pelo lado mais perto que estiver livre
            var eye = Camera.main != null ? Flat(-Camera.main.transform.forward) : Vector3.back;
            foreach (var d in Sides(dir, eye)) if (CatBody.Free(center + d * dist)) { dir = d; break; }
            var goal = Mathf.Abs(away.magnitude - dist) < 0.1f && Vector3.Angle(away, dir) < 5f ? transform.position : center + dir * dist;
            izzy.ActFace = -dir;
            izzy.ActGoal = goal;
            float best = float.MaxValue, stuck = 0f;
            for (float t = 0f; t < 2.2f && stuck < 0.35f; t += Time.deltaTime)
            {
                float left = FlatDist(goal);
                if (left < best - 0.02f) { best = left; stuck = 0f; } else if (left > 0.035f) stuck += Time.deltaTime;   // bateu em algo: nao fica marcando passo
                if (FlatDist(goal) < 0.035f && Vector3.Angle(transform.forward, -dir) < 7f) break;
                yield return null;
            }
            izzy.ActGoal = null;
            if (FlatDist(goal) > 0.35f) throw new Stop("Tem algo no caminho. Tente por outro lado.");
        }

        /// <summary>Lados por onde chegar, o melhor primeiro. dir: do gato pra ela; eye: do gato pra camera. Fora da frente da camera, fica onde esta.</summary>
        public static Vector3[] Sides(Vector3 dir, Vector3 eye)
        {
            float off = Vector3.SignedAngle(eye, dir, Vector3.up);
            if (Mathf.Abs(off) >= HideAngle) return new[] { dir };
            float s = off < 0f ? -1f : 1f;
            return new[] { Quaternion.Euler(0f, SideAngle * s, 0f) * eye, Quaternion.Euler(0f, -SideAngle * s, 0f) * eye, dir };
        }
        const float HideAngle = 55f, SideAngle = 75f;

        // O gato se vira, no lugar, pra ficar neste angulo em relacao a Izzy.
        IEnumerator Present(float yaw)
        {
            Cat.FaceIzzy(false);
            var dir = Quaternion.Euler(0f, yaw, 0f) * Flat(transform.position - Cat.transform.position);
            for (float t = 0f; t < 1f && Cat.Body.Face(dir, 170f) > 3f; t += Time.deltaTime) yield return null;
        }

        IEnumerator Aiming(Toy toy, bool arc)
        {
            aim.Begin(transform, Cat.transform.position + Flat(Cat.transform.position - transform.position) * 1.2f, toy.reach, 1.1f);
            canWalkAway = false;   // WASD e o analogico movem a mira
            for (float t = 0f; ; t += Time.deltaTime)
            {
                aim.Tick(arc ? () => hands.Palm + Vector3.up * 0.35f : null, toy);
                izzy.ActFace = Flat(aim.Point - transform.position);
                aim.Prompt(aim.Valid ? "flag" : "close", aim.Valid ? "Jogar aqui" : "Aqui não dá", aim.Valid);
                if (t > 0.25f && aim.Valid && Aim.Confirm) yield break;
                yield return null;
            }
        }

        readonly Aim aim = new();

        IEnumerator On(string e, float max)
        {
            for (float t = 0f; t < max; t += Time.deltaTime) { if (fired.Contains(e)) yield break; yield return null; }
            Debug.LogWarning($"[Interacao] evento '{e}' nao veio em {max:F1} s: segui pelo tempo.");
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        void Act(string state) { fired.Clear(); anim.CrossFadeInFixedTime(state, state == "Arremesso" ? 0.12f : 0.4f, 0, 0f); }

        void Spend() { inv.Consume(reserved); reserved = null; }
        void Settle() { var s = settle; settle = null; s?.Invoke(); }

        // Lado livre pra apoiar a caixa e o gato sair: tenta a frente e vai abrindo.
        bool ExitSpot(out Vector3 dir, out Vector3 exit)
        {
            for (int i = 0; i < 12; i++)
            {
                dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f, 0f) * transform.forward;
                exit = transform.position + dir * 1.55f;
                exit.y = GroundAt(exit, -99f);
                if (Mathf.Abs(exit.y - transform.position.y) < 0.2f && CatBody.Free(transform.position + dir * 0.75f, 0.12f) && CatBody.Free(exit) && CatBody.Free(Vector3.Lerp(transform.position, exit, 0.75f))) return true;
            }
            dir = exit = default;
            return false;
        }

        internal static float GroundAt(Vector3 p, float fallback) =>
            Physics.Raycast(new Vector3(p.x, p.y < -50f ? 3f : p.y + 0.6f, p.z), Vector3.down, out var h, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.collider is not CharacterController ? h.point.y : fallback;

        float FlatDist(Vector3 p) { p -= transform.position; p.y = 0f; return p.magnitude; }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }

        // ================= conducao =================
        bool Begin(CatPartner cat, string item, IEnumerator flow, string what = null)
        {
            if (Running || izzy.Acting) return false;
            if (item != null && !inv.Reserve(item)) return false;
            if (cat != null && !cat.Engage()) { if (item != null) inv.Unreserve(item); return false; }
            Doing = what;
            reserved = item;
            Cat = cat;
            handed = false;
            canWalkAway = true;
            pushing = 0f;
            settle = null;
            last = transform.position;
            if (cat != null) cat.Voice(cat.Trusts(70f) ? "trinado" : null, 0.6f);   // responde a quem chegou perto
            izzy.Acting = true;
            izzy.ActGoal = null;
            izzy.ActFace = transform.forward;
            State = Phase.Iniciando;
            stack.Push(flow);
            return true;
        }

        void Update()
        {
            if (!Running) return;
            string why = null;
            cause = "gato";
            if (Interrupted(ref why)) { Finish(Phase.Cancelada, why); return; }
            last = transform.position;
            try
            {
                while (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                    return;
                }
                Finish(Phase.Concluida, null);
            }
            catch (Stop s) { Finish(Phase.Falhou, s.Message); }
            catch (Exception e) { Debug.LogException(e, this); Finish(Phase.Falhou, null); }   // nunca deixa a Izzy presa
        }

        bool Interrupted(ref string why)
        {
            if (Scene && Time.time - sceneAt > 0.6f) { Ui.Fade(skip, true); if (Controls.Confirm) { cause = "pulou"; return true; } }
            if (Vector3.Distance(transform.position, last) > 1.5f) { cause = "teleporte"; return true; }   // foi levada pra casa
            if (!ReferenceEquals(Cat, null) && (Cat == null || !Cat.isActiveAndEnabled)) { why = "O gato foi embora."; return true; }
            if (Cat != null && !handed && !Cat.Boxed && FlatDist(Cat.transform.position) > 4.5f) { why = $"{Cat.Name} se afastou."; return true; }
            if (Controls.Cancel.WasPressedThisFrame() || (aim.Active && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)) { cause = "botao"; return true; }
            pushing = canWalkAway && izzy.RawMove > 0.5f ? pushing + Time.deltaTime : 0f;   // sair andando tambem cancela
            cause = "andou";
            return pushing > 0.18f;
        }

        /// <summary>Larga a acao atual e devolve tudo ao lugar.</summary>
        public void Cancel() { if (Running) Finish(Phase.Cancelada, null); }

        void Finish(Phase how, string message)
        {
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();   // roda os finally de quem ficou no meio
            State = how;
            Doing = null;
            aim.Hide();
            hands.Clear(how == Phase.Concluida);
            if (how == Phase.Falhou) face.Show(Mood.Preocupada, 1.8f); else if (how == Phase.Cancelada) face.Free();
            else face.Show(Mood.Acolhedora, 1.5f);
            if (extra != null) Destroy(extra);
            extra = null;
            Settle();
            if (reserved != null) inv.Unreserve(reserved);
            reserved = null;
            if (box != null) box.ToBack(0.5f);
            if (Cat != null && !handed) Cat.Disengage();
            Cat = null;
            izzy.ActGoal = null;
            izzy.Acting = false;
            if (anim != null) anim.CrossFadeInFixedTime("Parada", 0.5f, 0);
            if (!string.IsNullOrEmpty(message)) Ui.Toast("pets", message);
            Debug.Log($"[Interacao] {how} {(how == Phase.Cancelada ? cause : "")} {message}");
        }

        void OnDisable() { if (Running) Finish(Phase.Cancelada, null); }
    }
}
