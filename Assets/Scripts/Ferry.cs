using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Atracadouro de cada lugar: escolher o destino, embarcar pelo patamar fixo do pier, navegar, chegar e desembarcar.
    // Tudo no referencial do barco atracado: +z = proa, -x = terra. As regras de quem pode viajar sao do Worlds.
    // So o barco, as cordas e a agua se mexem: o pier e parado.
    // Daqui sai a unica viagem do jogo; quem chega de barco aparece sentado nele, nunca solto na cena.
    public class Ferry : Spot
    {
        public Transform boat, hull;         // boat anda no plano; hull (filho) sobe, desce e joga com a agua
        public Transform[] lines;            // cordas: a raiz fica amarrada no poste, a malha vai ate z = 1
        public Vector3[] cleats;             // cunhos do barco (referencial do hull), um por corda
        public Wake wake; public Renderer ring;   // rastro e espuma em volta do casco
        public ParticleSystem spray;
        /// <summary>O que muda de um lugar pro outro.</summary>
        [Serializable] public struct Dock
        {
            public Vector3 ground;               // onde ela pisa antes do patamar
            public Vector3 ashore;               // onde ela para ao desembarcar, virada pro caminho
            public Vector3[] depart, arrive;     // rota de saida e de chegada
            public Vector3 shotOut, shotIn;      // onde a camera fica na partida e na chegada
        }
        public Dock dock;

        // no barco (referencial do hull); o GreyboxBuilder.Barco monta as pecas nestes pontos
        public static readonly Vector3 Gunwale = new(-0.89f, 0.775f, 0.78f), Step = new(-0.64f, 0.57f, 0.78f), Deck = new(-0.32f, 0.345f, 0.78f), Stand = new(0f, 0.345f, 0.74f), Helm = new(0f, 1.0f, 1.12f);
        static readonly Vector3 Rail = new(-0.81f, 1.42f, 1.16f);    // balaustre em que ela se segura pra passar
        static readonly Vector3 Edge = new(-1.27f, 0.85f, 0.78f);    // beira do patamar fixo (referencial do cais)
        const float Walk = 1.35f, Out = 9f, In = 4.8f, FadeAt = 62f;   // FadeAt: so perto do horizonte a tela de viagem entra

        /// <summary>Viagem em cena: a Izzy e a camera sao do barco.</summary>
        public static bool Sailing { get; private set; }
        /// <summary>A proxima cena comeca com ela chegando de barco.</summary>
        public static bool Coming;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Sailing = Coming = false; }

        Vector3 berth; Quaternion dockTurn; float phase, tied = 1f;
        Animator anim; TopDownCamera view; Material foam;
        Vector3 was; float speed, force, yaw, nose, lean, drops;

        // ---------- escolher o destino ----------
        Ui.Screen screen;
        Label note;

        protected override (string, string)? Offer => Sailing ? null : ("location_on", "Viajar de barco");

        public override void Use()
        {
            if (screen == null)
            {
                screen = Ui.NewScreen("location_on", "Para onde vamos?", Close);
                note = Ui.Text("", "caption");
                screen.foot.Insert(0, note);
            }
            izzy.Frozen = true;
            Refresh();
            screen.Show(true);
        }

        void Close() { screen.Show(false); izzy.Frozen = false; }

        void Refresh()
        {
            string here = SceneManager.GetActiveScene().name;
            note.text = "Escolha um destino.";
            screen.body.Clear();
            Button first = null;
            foreach (var w in Worlds.All)
            {
                bool open = w.Open, at = open && w.scene == here, wait = open && !at && Worlds.Blocked(w) != null;   // o motivo ja aparece no cartao
                var b = Ui.Btn(null, null, () => Pick(w), "card shop-row world", screen.body);
                first ??= b;
                Ui.Icon(open ? "location_on" : "close", open ? "icon--terracotta" : "icon--lilac", b);
                var col = Ui.El("grow", b);
                Ui.Text(open ? w.name : "???", "strong", col);
                Ui.Text(wait ? Worlds.Blocked(w) : open ? w.about : "Ainda não descoberto", "caption", col);
                Ui.Chip(at ? "check" : open && !wait ? "flag" : "schedule", at ? "Você está aqui" : wait ? "Agora não" : open ? "Disponível" : "Bloqueado", at ? "chip--leaf" : open && !wait ? "chip--honey" : "chip--lilac", b);
                b.EnableInClassList("slot--selected", at);
            }
            first.schedule.Execute(() => first.Focus());
        }

        void Pick(Worlds.World w)
        {
            string why = Worlds.Blocked(w);
            if (why != null) { note.text = why; return; }
            string home = GameTime.When(GameTime.After(1, GameTime.Instance.Current).period);
            bool away = Worlds.Here is { outing: true };
            var (title, text, yes, no) = !w.outing
                ? ("Encerrar a saída?", $"A Izzy volta para a ilha e chega {home}, mesmo que tenha acabado de sair. O que ela fez aqui fica guardado.", "Voltar para a ilha", "Continuar aqui")
                : away ? ($"Ir para a {w.name}?", "É a mesma saída: o período não muda.", "Ir", "Agora não")
                : ($"Sair para a {w.name}?", $"O tempo não passa durante a saída. Só voltar para a ilha encerra: a Izzy chega {home}.", "Sair", "Agora não");
            Ui.Confirm(w.outing ? "location_on" : "home", title, text, yes, no, () => Board(w));
        }

        /// <summary>Embarca e parte. Falso = nao pode viajar agora, nada acontece.</summary>
        public bool Board(Worlds.World w)
        {
            if (Sailing || Worlds.Blocked(w) != null) return false;
            screen?.Show(false);
            StartCoroutine(Depart(w));
            return true;
        }

        // ---------- barco ----------
        /// <summary>Curva que passa por todos os pontos, medida em metros.</summary>
        public sealed class Track
        {
            readonly List<Vector3> p = new(); readonly List<float> along = new() { 0f };
            public float Length => along[^1];
            public Track(Vector3[] k)
            {
                for (int i = 0; i < k.Length - 1; i++)
                {
                    Vector3 b = k[i], c = k[i + 1], a = i > 0 ? k[i - 1] : 2f * b - c, d = i + 2 < k.Length ? k[i + 2] : 2f * c - b;
                    for (int j = i > 0 ? 1 : 0; j <= 16; j++)
                    {
                        float u = j / 16f;
                        p.Add(0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u));   // Catmull-Rom
                        if (p.Count > 1) along.Add(along[^1] + Vector3.Distance(p[^2], p[^1]));
                    }
                }
            }
            public Vector3 At(float s)
            {
                int i = 1;
                while (i < p.Count - 1 && along[i] < s) i++;
                return Vector3.LerpUnclamped(p[i - 1], p[i], (s - along[i - 1]) / (along[i] - along[i - 1]));
            }
            /// <summary>Proa: o rumo entre um pouco atras e um pouco a frente, sem quina.</summary>
            public Vector3 Heading(float s) => (At(Mathf.Min(s + 1.2f, Length)) - At(Mathf.Max(s - 1.2f, 0f))).normalized;
            /// <summary>Giro do casco: junto ao cais (origem) fica paralelo a ele, senao dava um tranco ao amarrar e ao soltar.</summary>
            public Quaternion Turn(float s)
            {
                var h = Heading(s); h.y = 0f;
                return Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(h), Mathf.SmoothStep(0f, 1f, At(s).magnitude / 4f));
            }
        }

        Vector3 AtDock(Vector3 local) => berth + dockTurn * local;
        Vector3 Aboard(Vector3 local) => hull.TransformPoint(local);

        void Put(Track t, float s) => boat.SetPositionAndRotation(AtDock(t.At(s)), dockTurn * t.Turn(s));

        void Moor() { boat.SetPositionAndRotation(berth, dockTurn); tied = 1f; }

        void Awake()
        {
            berth = was = boat.position; dockTurn = boat.rotation; yaw = boat.eulerAngles.y; phase = berth.x * 0.37f + berth.z * 0.11f;
            foam = ring.material; Splash();
        }
        void OnDestroy() => Destroy(foam);

        // Esteira, onda da proa e respingo seguem a velocidade: parado nao tem nada disso.
        void Splash()
        {
            wake.force = force; wake.thrust = Mathf.Clamp01(nose * 0.35f);   // acelerando, a helice bate mais espuma na popa
            foam.SetFloat("_Forca", force);
            drops += Mathf.Max(0f, force - 0.35f) * 34f * Time.deltaTime;
            if (drops < 1f) return;
            Sea.Drops(spray, spray.transform.position, (int)drops, UnityEngine.Random.Range(0.02f, 0.05f));
            drops %= 1f;
        }

        // O casco assenta na agua de verdade (popa, proa e os dois bordos medem a onda), levanta a proa quando acelera e deita na curva.
        // Perto do cais o jogo diminui, pra ela entrar e sair com o barco firme.
        void Float()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f), k = 1f - Mathf.Exp(-4f * dt);
            Vector3 at = boat.position, f = boat.forward, r = boat.right;
            float v = Vector3.Distance(at, was) / dt, turn = Mathf.DeltaAngle(yaw, boat.eulerAngles.y) / dt;
            was = at; yaw = boat.eulerAngles.y;
            float before = speed; speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-10f * dt));
            force = Mathf.MoveTowards(force, Mathf.Clamp01(speed / In), dt * 1.2f);
            nose = Mathf.Lerp(nose, Mathf.Clamp((speed - before) / dt * 1.3f, -2.5f, 3.5f), k);
            lean = Mathf.Lerp(lean, Mathf.Clamp(turn * 0.09f, -5f, 5f), k);
            float bow = Sea.Height(at + f * 2.1f), stern = Sea.Height(at - f * 2f), port = Sea.Height(at - r * 0.8f), star = Sea.Height(at + r * 0.8f);
            float calm = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0f, 6f, Vector3.Distance(at, berth))), t = Time.time + phase;
            hull.localPosition = Vector3.up * ((bow + stern + port + star) / 4f - Sea.Level + Mathf.Sin(t * 1.1f) * 0.012f);
            hull.localRotation = Quaternion.Euler(Mathf.Atan2(stern - bow, 4.1f) * Mathf.Rad2Deg * Mathf.Max(calm, 0.6f) - nose + Mathf.Sin(t * 0.77f) * 0.7f * calm, 0f,
                Mathf.Atan2(star - port, 1.6f) * Mathf.Rad2Deg * calm - lean + Mathf.Sin(t * 1.1f) * 1.6f * calm);
        }

        // Cordas: a ponta do pier nao sai do lugar; a do barco vai junto com o cunho, ou volta pro poste quando solta.
        void Lines()
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].gameObject.SetActive(tied > 0.01f);
                var to = Aboard(cleats[i]) - lines[i].position;
                float u = Mathf.SmoothStep(0f, 1f, tied);
                lines[i].rotation = Quaternion.LookRotation(to + Vector3.down * (1f - u));
                lines[i].localScale = new Vector3(1f, Mathf.Lerp(3f, 1f, u), Mathf.Max(0.01f, to.magnitude * u));
            }
        }

        protected override void Start()
        {
            base.Start();
            Sailing = false;
            anim = izzy.GetComponentInChildren<Animator>();
            view = Camera.main.GetComponent<TopDownCamera>();
            if (!Coming) return;
            Coming = false;
            StartCoroutine(Arrive());
        }

        protected override void Update()
        {
            Float();
            Splash();
            Lines();
            base.Update();
        }

        // ---------- a viagem ----------
        IEnumerator Depart(Worlds.World w)
        {
            Take(dock.shotOut, false);
            var from = izzy.transform.position;
            yield return Go(() => from, () => AtDock(dock.ground), 1.7f);
            yield return Go(() => AtDock(dock.ground), () => AtDock(Edge));
            Hold(true);
            yield return Go(() => AtDock(Edge), () => Aboard(Gunwale));
            yield return Go(() => Aboard(Gunwale), () => Aboard(Step));
            yield return Go(() => Aboard(Step), () => Aboard(Deck));
            Hold(null);
            yield return Go(() => Aboard(Deck), () => Aboard(Stand));
            yield return Face(() => Aboard(Stand), () => hull.forward);
            Body(false);
            anim.CrossFadeInFixedTime("Sentar", 0.35f, 0, 0f);
            yield return Until(() => anim.GetCurrentAnimatorStateInfo(0).IsName("Sentada"), 3f, () => { Seat(); tied = Mathf.MoveTowards(tied, 0f, Time.deltaTime / 0.8f); });   // as cordas voltam pros postes
            Steer(true);
            Sound.Play("sentar", 0.35f);
            tied = 0f;
            var t = new Track(dock.depart);
            float s = 0f, v = 0f; bool left = false;
            while (true)
            {
                v = Mathf.MoveTowards(v, Out, Time.deltaTime * 2f);
                s += v * Time.deltaTime;
                Put(t, s); Seat(); Film();
                if (!left && (s > FadeAt || skip))
                {
                    left = Coming = true;
                    if (!Worlds.Travel(w)) { Coming = false; Land(false); yield break; }   // nao gravou: ela volta pro cais e o aviso conta por que
                }
                yield return null;
            }
        }

        IEnumerator Arrive()
        {
            Take(dock.shotIn, true);
            tied = 0f; Lines();
            var t = new Track(dock.arrive);
            float s = 0f;
            Put(t, 0f); was = boat.position; yaw = boat.eulerAngles.y; speed = In; force = 1f; Float(); Splash();
            Body(false);
            anim.Play("Sentada", 0, 0f);
            Seat(); Film();
            yield return null;   // as maos dela nascem no Start do Interactions
            Steer(true);
            while (Loading.Covered) { izzy.Frozen = true; Seat(); Film(); yield return null; }
            while (t.Length - s > 0.02f)
            {
                izzy.Frozen = true;
                s = Mathf.Min(t.Length, s + Mathf.Min(In, Mathf.Sqrt(2.4f * (t.Length - s)) + 0.08f) * Time.deltaTime);   // encosta devagar
                Put(t, s); Seat(); Film();
                if (skip) { Land(true); yield break; }
                yield return null;
            }
            boat.SetPositionAndRotation(berth, dockTurn);
            for (int i = -1; i <= 1; i++) Sea.Ring(boat.position + boat.forward * i * 1.7f + boat.right * 0.9f, 1.3f);   // encostou: a agua entre o casco e o pier se espalha
            Steer(false);
            Sound.Play("roupa", 0.3f);
            anim.CrossFadeInFixedTime("Levantar", 0.3f, 0, 0f);
            yield return Until(() => tied >= 1f && !anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0) is var i && (!i.IsName("Levantar") || i.normalizedTime > 0.95f), 3f,
                () => { tied = Mathf.MoveTowards(tied, 1f, Time.deltaTime / 0.7f); Seat(); });
            if (skip) { Land(true); yield break; }
            anim.CrossFadeInFixedTime("Parada", 0.25f, 0);
            Body(true);
            yield return Go(() => Aboard(Stand), () => Aboard(Deck));
            Hold(false);
            yield return Go(() => Aboard(Deck), () => Aboard(Step));
            yield return Go(() => Aboard(Step), () => Aboard(Gunwale));
            yield return Go(() => Aboard(Gunwale), () => AtDock(Edge));
            Hold(null);
            yield return Go(() => AtDock(Edge), () => AtDock(dock.ground));
            if (skip) { Land(true); yield break; }
            view.enabled = true; view.Settle();   // a camera volta devagar enquanto ela da os ultimos passos
            filming = false;
            yield return Go(() => AtDock(dock.ground), () => AtDock(dock.ashore));
            Free();
        }

        // Fim sem esperar a cena (pulou, ou a viagem nao comecou): tudo no lugar certo de uma vez.
        void Land(bool toShore)
        {
            Moor();
            Steer(false);
            anim.Play("Parada", 0, 0f); anim.SetFloat("Speed", 0f);
            var at = AtDock(toShore ? dock.ashore : dock.ground);
            izzy.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dockTurn * (toShore ? dock.ashore - dock.ground : Vector3.left)));
            Body(true);
            view.enabled = true; view.Jump();
            Free();
        }

        // ---------- a Izzy conduzida: a posicao vem daqui, o corpo anima sozinho ----------
        void Take(Vector3 shot, bool cut)
        {
            Sailing = true; skip = false;
            izzy.Frozen = true;
            izzy.GetComponent<CharacterController>().enabled = false;
            izzy.Led = Vector3.zero;
            view.enabled = false;
            goal = shot; filming = true; began = Time.time;
            camFrom = Quaternion.Inverse(dockTurn) * (view.transform.position - berth); camTurn = view.transform.rotation;
            blend = cut || Prefs.Now.reduceMotion || !Prefs.Now.cameraSway ? 1f : 0f;
            hint = Ui.Hint("Submit", "Pular", Ui.Layer("screens")); hint.AddToClassList("skip");
        }

        void Free()
        {
            hint?.RemoveFromHierarchy(); hint = null;
            filming = false; Sailing = false;
            izzy.Led = null;
            izzy.GetComponent<CharacterController>().enabled = true;
            izzy.Frozen = false;
        }

        // Pe pregado no mundo so com o chao parado: sentada, quem anda e o barco.
        void Body(bool on) { if (anim.TryGetComponent<IzzyBody>(out var b)) b.enabled = on; }

        void Seat() { izzy.Led = Vector3.zero; izzy.transform.SetPositionAndRotation(Aboard(Stand), hull.rotation); }

        void Steer(bool on)
        {
            if (!anim.TryGetComponent<IzzyHands>(out var h)) return;
            if (on) { h.ReachBoth(() => Aboard(Helm + new Vector3(0.13f, 0.03f, -0.03f)), () => Aboard(Helm + new Vector3(-0.13f, 0.03f, -0.03f))); h.Shape(Grip.Agarrar, Grip.Agarrar); }
            else { h.ReachBoth(null, null); h.Shape(Grip.Relaxada, Grip.Relaxada); }
        }

        // Mao no balaustre pra passar entre o pier e o barco: entrando ele fica a esquerda dela, saindo, a direita. Nulo = solta.
        void Hold(bool? boarding)
        {
            if (!anim.TryGetComponent<IzzyHands>(out var h)) return;
            Func<Vector3> at = () => Aboard(Rail);
            h.ReachBoth(boarding == false ? at : null, boarding == true ? at : null);
            h.Shape(boarding == false ? Grip.Agarrar : Grip.Relaxada, boarding == true ? Grip.Agarrar : Grip.Relaxada);
        }

        IEnumerator Until(Func<bool> ok, float max, Action each)
        {
            for (float t = 0f; t < max && !skip && !ok(); t += Time.deltaTime) { each(); Film(); yield return null; }
        }

        IEnumerator Go(Func<Vector3> from, Func<Vector3> to, float pace = Walk)
        {
            for (float done = 0f; !skip;)
            {
                Vector3 a = from(), b = to(), way = b - a; way.y = 0f;
                float len = way.magnitude;
                if (len < 0.02f) yield break;
                done += pace * Time.deltaTime;
                float u = Mathf.Clamp01(done / len);
                izzy.Led = way / len * pace;
                izzy.transform.SetPositionAndRotation(Vector3.Lerp(a, b, u), Quaternion.RotateTowards(Quaternion.Euler(0f, izzy.transform.eulerAngles.y, 0f), Quaternion.LookRotation(way), 420f * Time.deltaTime));
                Film();
                if (u >= 1f) break;
                yield return null;
            }
        }

        IEnumerator Face(Func<Vector3> at, Func<Vector3> dir)
        {
            while (!skip)
            {
                var d = dir(); d.y = 0f;
                var want = Quaternion.LookRotation(d);
                izzy.Led = Vector3.zero;
                izzy.transform.SetPositionAndRotation(at(), Quaternion.RotateTowards(izzy.transform.rotation, want, 260f * Time.deltaTime));
                Film();
                if (Quaternion.Angle(izzy.transform.rotation, want) < 1f) yield break;
                yield return null;
            }
        }

        // ---------- camera ----------
        Vector3 goal, camFrom; Quaternion camTurn; float blend, began; bool filming, skip;
        VisualElement hint;

        // Da a volta em torno do cais ate o ponto da cena e fica olhando o barco; vai um pouco atras dele.
        void Film()
        {
            if (Time.time - began > 0.6f && !Loading.Busy && (Controls.Submit.WasPressedThisFrame() || Controls.Cancel.WasPressedThisFrame() || Controls.Interact.WasPressedThisFrame())) skip = true;
            if (!filming) return;
            blend = Mathf.MoveTowards(blend, 1f, Time.deltaTime / 2.6f);
            float e = Mathf.SmoothStep(0f, 1f, blend);
            float a0 = Mathf.Atan2(camFrom.x, camFrom.z) * Mathf.Rad2Deg, a1 = Mathf.Atan2(goal.x, goal.z) * Mathf.Rad2Deg;
            float r = Mathf.Lerp(new Vector2(camFrom.x, camFrom.z).magnitude, new Vector2(goal.x, goal.z).magnitude, e);
            var at = Quaternion.Euler(0f, Mathf.LerpAngle(a0, a1, e), 0f) * Vector3.forward * r; at.y = Mathf.Lerp(camFrom.y, goal.y, e);
            var away = boat.position - berth;
            if (!Prefs.Now.reduceMotion) at += Quaternion.Inverse(dockTurn) * away * 0.18f * e;
            var eye = AtDock(at);
            var look = Vector3.Lerp(izzy.transform.position + Vector3.up * 0.8f, boat.position + Vector3.up * 1.1f, Mathf.InverseLerp(0f, 6f, away.magnitude));
            view.transform.SetPositionAndRotation(eye, Quaternion.Slerp(camTurn, Quaternion.LookRotation(look - eye), e));
        }
    }
}
