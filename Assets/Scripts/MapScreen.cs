using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Mapa (tecla M, direcional direito ou o app do celular): vista de cima de cada lugar, onde a Izzy esta, os pontos que ela
    // conhece e as missoes. So orienta: nao viaja, nao passa o periodo, nao mexe em nada alem de qual missao acompanhar.
    public class MapScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsOpen = false;

        Izzy izzy; Tracker tracker; PawTrail trail; Whiskbook phone;
        Ui.Screen screen; VisualElement tabs, paper, over, info; Label caption;
        int page = -1; string chosen;

        void Awake() { izzy = GetComponent<Izzy>(); tracker = GetComponent<Tracker>(); trail = GetComponent<PawTrail>(); phone = GetComponent<Whiskbook>(); }
        void OnDestroy() => IsOpen = false;

        void Update()
        {
            if (Controls.Map.WasPressedThisFrame()) { if (IsOpen) SetOpen(false); else if (!izzy.Busy && Menus.Playing && !Dialogue.IsOpen) SetOpen(true); }
            else if (IsOpen && Controls.TabNext.WasPressedThisFrame()) Turn(1);
            else if (IsOpen && Controls.TabPrevious.WasPressedThisFrame()) Turn(-1);
        }

        public void SetOpen(bool on)
        {
            if (on == IsOpen) return;
            if (screen == null) Build();
            IsOpen = on; izzy.Frozen = on;
            Sound.Ui(on ? "ui_diario" : "ui_fecha");
            if (on) { page = System.Array.FindIndex(Worlds.All, w => w == Worlds.Here); if (page < 0) page = 0; chosen = tracker.Step?.place; Refresh(true); }
            screen.Show(on);
        }

        void Build()
        {
            screen = Ui.NewScreen("location_on", "Mapa", () => SetOpen(false));
            screen.card.AddToClassList("screen--tall"); screen.card.AddToClassList("screen--map");
            var row = Ui.El("row bag"); screen.card.Insert(screen.card.IndexOf(screen.body), row);
            var left = Ui.El("map", row);
            tabs = Ui.El("tabs", left);
            paper = Ui.El("map__paper", left);
            over = Ui.El("layer", paper); over.pickingMode = PickingMode.Ignore; over.generateVisualContent += Draw;
            screen.body.AddToClassList("map__side"); row.Add(screen.body);
            info = screen.body;
            caption = Ui.Text("O mapa só orienta. Para viajar, use o barco no píer.", "caption"); screen.foot.Insert(0, caption);
        }

        void Turn(int by) { page = (page + by + Worlds.All.Length) % Worlds.All.Length; chosen = null; Refresh(true); }
        Worlds.World World => Worlds.All[page];
        bool Here => World == Worlds.Here;
        /// <summary>Esteve em algum ponto de la (ou e a ilha): a vista aparece. Antes disso, so o papel em branco.</summary>
        bool Been(Atlas a) => a != null && a.places.Exists(p => tracker.Visited(p));

        void Refresh(bool focus = false)
        {
            tabs.Clear();
            for (int i = 0; i < Worlds.All.Length; i++) { int k = i; var w = Worlds.All[i]; Ui.Btn(null, w.Open ? w.name : "???", () => { if (page != k) Turn(k - page); }, "tab" + (i == page ? " tab--on" : ""), tabs); }

            foreach (var old in paper.Query(className: "pin").ToList()) old.RemoveFromHierarchy();
            var atlas = World.Open ? Atlas.Of(World.scene) : null;
            bool been = Been(atlas);
            paper.style.backgroundImage = been ? atlas.picture : null;
            Button first = null;
            if (atlas != null)
                foreach (var p in atlas.places)
                {
                    if (p.hidden) continue;
                    bool knows = tracker.Knows(p);
                    if (!knows && !been) continue;
                    var at = atlas.On(p.at); var id = p.id;
                    var pin = Ui.Btn(knows ? p.icon : "close", null, () => { chosen = id; Refresh(); Focus(id); }, "pin" + (knows ? "" : " pin--unknown") + (id == chosen ? " pin--on" : "") + (IsGoal(p) ? " pin--goal" : ""), paper);
                    pin.style.left = Length.Percent(at.x * 100f); pin.style.top = Length.Percent(at.y * 100f);
                    pin.name = id;
                    Ui.Text(knows ? p.name : "???", "pin__name", pin);
                    if (id == chosen || first == null) first = pin;
                }
            if (Here && atlas != null)
            {
                var at = atlas.On(transform.position);
                var me = Ui.El("pin pin--me", paper); me.pickingMode = PickingMode.Ignore;
                me.style.left = Length.Percent(at.x * 100f); me.style.top = Length.Percent(at.y * 100f);
                var arrow = Ui.Icon("arrow_up", "", me); arrow.style.rotate = new Rotate(transform.eulerAngles.y);
                Ui.Text("Izzy", "pin__name", me);
            }
            over.BringToFront(); foreach (var pin in paper.Query(className: "pin").ToList()) pin.BringToFront();
            over.MarkDirtyRepaint();
            Side(atlas, been);
            // lugar sem marcas: o foco vai pra missao, e LB/RB troca de lugar
            if (focus) { var to = first ?? info.Q<Button>() ?? tabs.Q<Button>(className: "tab--on"); to.schedule.Execute(() => to.Focus()); }
        }
        void Focus(string name) { var e = screen.card.Q<Button>(name); e?.schedule.Execute(() => e.Focus()); }

        // o ponto pra onde a missao aponta neste lugar; uma tarefa dentro de casa acende a casa
        bool IsGoal(Atlas.Place p)
        {
            if (tracker.Step is not { } s) return false;
            if (s.world == World.scene) return p.id == s.place || p.id == "casa" && Atlas.Of(s.world)?.Find(s.place) is { hidden: true, radius: 0f };
            return Here && s.byBoat && p.id == Atlas.Pier;
        }

        // Regiao de busca e o caminho a pe, por cima da vista.
        void Draw(MeshGenerationContext c)
        {
            var atlas = Atlas.Of(World.scene); if (atlas == null || tracker.Step is not { } s) return;
            var g = c.painter2D; Vector2 size = over.contentRect.size;
            Vector2 At(Vector3 w) => Vector2.Scale(atlas.On(w), size);
            if (s.world == World.scene && atlas.Find(s.place) is { radius: > 0f } area)
            {
                float r = area.radius / atlas.size * size.x;
                g.fillColor = new Color(0.95f, 0.757f, 0.306f, 0.34f); g.strokeColor = new Color(0.18f, 0.11f, 0.10f, 0.9f); g.lineWidth = 3f;
                g.BeginPath(); g.Arc(At(area.at), r, 0f, 360f); g.Fill();
                for (int a = 0; a < 360; a += 15) { g.BeginPath(); g.Arc(At(area.at), r, a, a + 9f); g.Stroke(); }
            }
            if (!Here || trail.State != PawTrail.Why.Mostrando || trail.Route.Count < 2) return;
            foreach (var (col, w) in new[] { (new Color(0.18f, 0.11f, 0.10f), 9f), (new Color(0.984f, 0.953f, 0.902f), 4.5f) })
            {
                g.strokeColor = col; g.lineWidth = w; g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round;
                g.BeginPath(); g.MoveTo(At(trail.Route[0])); for (int i = 1; i < trail.Route.Count; i++) g.LineTo(At(trail.Route[i])); g.Stroke();
            }
        }

        // ---------- ao lado: o lugar escolhido e as missoes ----------
        void Side(Atlas atlas, bool been)
        {
            info.Clear();
            string why = Here ? null : Worlds.Blocked(World);
            var top = Ui.El("card card--dim map__card", info);
            if (atlas?.Find(chosen) is { hidden: false } p)
            {
                bool knows = tracker.Knows(p);
                Ui.Text(knows ? p.name : "Lugar não descoberto", "strong", top);
                Ui.Text(knows ? p.about : "A Izzy ainda não passou por aqui.", "caption", top);
                var chips = Ui.El("row wrap", top);
                Ui.Chip(tracker.Visited(p) ? "check" : knows ? "flag" : "close", tracker.Visited(p) ? "Conhecido" : knows ? "Citado em uma missão" : "Não descoberto", tracker.Visited(p) ? "chip--leaf" : knows ? "chip--honey" : "chip--lilac", chips);
                if (knows && Closed(p) is { } shut) { Ui.Chip("schedule", "Agora não", "chip--lilac", chips); Ui.Text(shut, "caption", top); }
            }
            else
            {
                Ui.Text(World.Open ? World.name : "Lugar não descoberto", "strong", top);
                Ui.Text(!World.Open ? "Ainda não descoberto." : been ? World.about : World.about + " A Izzy ainda não foi até lá.", "caption", top);
                var chips = Ui.El("row wrap", top);
                Ui.Chip(Here ? "check" : why == null ? "flag" : "schedule", Here ? "A Izzy está aqui" : why == null ? "Dá para ir de barco" : "Agora não", Here ? "chip--leaf" : why == null ? "chip--honey" : "chip--lilac", chips);
            }
            if (why != null) Ui.Text(why, "caption", top);

            Ui.Text("Missões", "section", info);
            bool any = false;
            foreach (var r in phone.Requests)
            {
                if (r.state == Whiskbook.RequestState.Delivered) continue;
                any = true; Mission(r);
            }
            if (!any) Ui.Text("Nenhum pedido em aberto.", "body", info);
        }

        /// <summary>Por que nao da pra usar este ponto agora (nulo = da).</summary>
        string Closed(Atlas.Place p)
        {
            bool night = GameTime.Instance.Current == GameTime.Period.Noite;
            if (!night) return null;
            foreach (var r in phone.Requests) if (r.home == p.id) return $"À noite a {r.tutor} está dormindo. Volte de manhã.";
            return p.id == Atlas.Pier ? "À noite o barco não sai. Disponível de manhã." : null;
        }

        void Mission(Whiskbook.Request r)
        {
            var s = tracker.StepOf(r); bool on = tracker.Tracks(r);
            var card = Ui.El("card map__card" + (on ? " map__card--on" : ""), info);
            var head = Ui.El("row", card);
            Ui.Icon(on ? "pets" : "flag", on ? "icon--terracotta" : "icon--soft", head);
            Ui.Text(s.title, "strong grow", head);
            Ui.Chip(s.blocked != null ? "schedule" : "flag", s.StateName, s.blocked != null ? "chip--lilac" : "chip--honey", card).style.alignSelf = Align.FlexStart;
            Ui.Text(s.objective, "body", card);
            void Line(string what, string text) { if (!string.IsNullOrEmpty(text)) Ui.Text($"{what}: {text}", "caption", card); }
            Line("Destino", Where(s)); Line("Tutor(a)", r.tutor); Line("Falta", s.need); Line("Período", s.when); Line("Agora não", s.blocked);
            if (on && s.blocked == null && trail.State == PawTrail.Why.SemCaminho) Line("Trilha", "não achei um caminho a pé daqui. Siga pelo mapa.");
            else if (on && s.blocked == null && trail.State == PawTrail.Why.Chegou) Line("Trilha", s.byBoat ? "a Izzy já está no píer." : s.phase <= Quest.Phase.Pegar ? "a Izzy já está na região. Agora é procurar." : "a Izzy já chegou.");
            var b = Ui.Btn(on ? "close" : "pets", on ? "Parar de acompanhar" : "Acompanhar", () => { tracker.Track(on ? null : r); chosen = on ? chosen : tracker.Step?.place; Refresh(); Focus("missao " + r.catId); }, on ? "" : "btn--primary", card);
            b.name = "missao " + r.catId;
        }

        public static string Where(Quest.Step s)
        {
            var (atlas, place) = Atlas.Where(s.place);
            return place == null ? null : $"{place.name} ({Worlds.Of(atlas.scene).name})";
        }
    }
}
