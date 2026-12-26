using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Roda de interacao: E (ou A) perto de um gato. So mostra e escolhe; quem sabe o que vale e executa e o Interactions.
    // Mouse aponta e clica; WASD, setas, direcional ou analogico escolhem pela direcao; E/Enter/A confirma; Esc/B volta.
    // A Izzy fica parada com a roda aberta, o mundo continua.
    [DefaultExecutionOrder(100)]   // depois de porta, balcao e placa: eles tem prioridade no E
    public class InteractionWheel : MonoBehaviour
    {
        public static CatPartner Target { get; private set; }   // gato que o E pegaria agora
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Target = null;

        public bool IsOpen { get; private set; }

        Izzy izzy; Interactions act; Inventory inv;
        CatPartner cat;
        List<Interactions.Option> options = new();
        int pick, subPick = -1;
        int openFrame;
        float refreshAt;
        string shown;

        void Awake() { izzy = GetComponent<Izzy>(); act = GetComponent<Interactions>(); inv = GetComponent<Inventory>(); }

        void Update()
        {
            if (IsOpen) { Tick(); return; }
            Target = izzy.Busy || act.Running ? null : act.Nearest();
            if (Target != null && Spot.Beats(transform.position, Flat(Target.transform.position - transform.position))) Target = null;
            if (izzy.Busy || act.Running || (Target == null && CatPartner.InCarrier == null) || !izzy.UseInteract()) return;
            Open(Target);
        }

        public void Open(CatPartner target)
        {
            if (IsOpen || izzy.Busy) return;
            cat = target != null ? target : CatPartner.InCarrier;
            options = act.Options(target);
            if (options.Count == 0) return;
            IsOpen = true;
            openFrame = Time.frameCount;
            pick = Mathf.Max(0, options.FindIndex(o => o.reason == null));
            subPick = -1;
            shown = null;
            izzy.Frozen = true;
            cat.Attend(true);
            Build();
            Ui.Show(root, true);
            Sound.Ui("ui_abre");
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            izzy.Frozen = false;
            if (cat != null) cat.Attend(false);
            Ui.Show(root, false);
        }

        void OnDisable() { if (IsOpen) Close(); }

        Interactions.Option Current => subPick >= 0 ? options[pick].sub[subPick] : options[pick];

        void Tick()
        {
            // o gato saiu, sumiu ou alguem levou a Izzy
            if (cat == null || !cat.isActiveAndEnabled || (!cat.Boxed && (!cat.Free || Flat(cat.transform.position - transform.position) > act.range + 0.7f)))
            {
                Close();
                if (cat != null && !cat.Boxed) Ui.Toast("pets", $"{cat.Name} se afastou.");
                return;
            }
            if (!cat.Boxed) cat.Body.LookAt(transform.position + Vector3.up * 1.1f);
            if (Time.time >= refreshAt) Refresh();

            if (Controls.Cancel.WasPressedThisFrame()) { Back(); return; }
            var dir = Controls.Step;
            if (dir != Vector2.zero) Move(dir);
            if (Time.frameCount == openFrame) return;   // o E que abriu nao confirma
            if (Controls.Confirm) Choose();
        }

        void Back() { if (subPick >= 0) { subPick = -1; Paint(); } else Close(); Sound.Ui("ui_volta"); }

        /// <summary>Escolhe pela direcao: na roda, a opcao daquele lado; na lista, a proxima.</summary>
        public void Move(Vector2 dir)
        {
            if (subPick >= 0)
            {
                int n = options[pick].sub.Count;
                if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) { if (dir.x < 0f) Back(); return; }
                subPick = (subPick + (dir.y < 0f ? 1 : -1) + n) % n;
                Sound.Ui("ui_foco");
                Paint();
                return;
            }
            float best = -2f; int at = pick;
            for (int i = 0; i < options.Count; i++)
            {
                float d = Vector2.Dot(dir.normalized, Dir(i));
                if (d > best + 0.001f) { best = d; at = i; }
            }
            if (at == pick) return;
            pick = at;
            Sound.Ui("ui_foco");
            Paint();
        }

        Vector2 Dir(int i) { float a = Mathf.PI * 2f * i / options.Count; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        /// <summary>Confirma a opcao marcada: abre a lista dela ou comeca a acao.</summary>
        public void Choose()
        {
            var o = Current;
            if (o.reason != null) { Sound.Ui("ui_nao"); hub.AddToClassList("wheel__hub--no"); hub.schedule.Execute(() => hub.RemoveFromClassList("wheel__hub--no")).StartingIn(220); return; }
            if (o.sub != null) { subPick = Mathf.Max(0, o.sub.FindIndex(s => s.reason == null)); Sound.Ui("ui_ok"); Paint(); return; }
            Close();
            Sound.Ui("ui_ok");
            if (!o.run()) Ui.Toast("pets", "Agora não dá. Tente de novo.");
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        // ---------- interface ----------
        VisualElement root, ring, hub, side, items;
        Label who, what, why;

        void Build()
        {
            if (root != null && root.panel != null) return;
            root = Ui.El("layer", Ui.Layer("screens"));
            root.pickingMode = PickingMode.Position;
            root.RegisterCallback<PointerDownEvent>(e => { if (e.target == root) Back(); });
            ring = Ui.El("wheel", root);
            side = Ui.El("wheel__side", root);
            hub = Ui.El("card wheel__hub", side);
            who = Ui.Text("", "caption", hub);
            what = Ui.Text("", "strong", hub);
            why = Ui.Text("", "caption", hub);
            var keys = Ui.El("row", hub);
            Ui.Hint("Interact", "Escolher", keys); Ui.Hint("Cancel", "Voltar", keys);
            items = Ui.El("card wheel__list", side);
        }

        const float Size = 460f, Radius = 168f, Slot = 112f, SideWidth = 350f;

        // Confere de novo o que vale (o gato pode ter se assustado, o item acabado) e remonta so se mudou.
        void Refresh()
        {
            refreshAt = Time.time + 0.25f;
            string keep = options.Count > 0 ? options[Mathf.Min(pick, options.Count - 1)].id : null;
            string keepSub = subPick >= 0 ? options[pick].sub[subPick].id : null;
            options = act.Options(cat);
            if (options.Count == 0) { Close(); return; }
            pick = Mathf.Max(0, options.FindIndex(o => o.id == keep));
            subPick = keepSub == null || options[pick].sub == null || options[pick].reason != null ? -1 : options[pick].sub.FindIndex(s => s.id == keepSub);
            Place();
            var sig = string.Join("|", options.ConvertAll(o => o.id + o.label + o.detail + o.reason + (o.sub == null ? "" : string.Join(",", o.sub.ConvertAll(s => s.id + s.detail + s.reason)))));
            if (sig != shown) { shown = sig; Fill(); }
            Paint();
        }

        // Em volta dos dois, com o cartao ao lado: ninguem fica tapado e nada sai da tela.
        void Place()
        {
            var size = Ui.Root.layout.size;
            var at = size / 2f;
            if (ring.panel != null && Camera.main != null) at = Ui.ToPanel((cat.transform.position + izzy.transform.position) / 2f + Vector3.up * 0.55f);
            float m = Size / 2f + 40f;
            if (size.x > m * 2f) at = new Vector2(Mathf.Clamp(at.x, m, size.x - m), Mathf.Clamp(at.y, m, size.y - m));
            ring.style.left = at.x - Size / 2f;
            ring.style.top = at.y - Size / 2f;
            bool left = at.x + Size / 2f + SideWidth + 40f > size.x;
            side.style.left = left ? at.x - Size / 2f - SideWidth : at.x + Size / 2f;
            side.style.top = Mathf.Clamp(at.y - side.layout.height / 2f, 40f, Mathf.Max(40f, size.y - side.layout.height - 40f));
        }

        void Fill()
        {
            ring.Clear();
            for (int i = 0; i < options.Count; i++)
            {
                int k = i;
                var o = options[i];
                var b = Ui.El("wheel__slot", ring);
                Ui.Icon(o.icon, "icon--l", b);
                Ui.Text(char.ToUpper(o.id[0]) + o.id[1..], "wheel__name", b);
                var d = Dir(i);
                b.style.left = Size / 2f + d.x * Radius - Slot / 2f;
                b.style.top = Size / 2f - d.y * Radius - Slot / 2f;
                b.EnableInClassList("wheel__slot--off", o.reason != null);
                b.RegisterCallback<PointerEnterEvent>(_ => { if (pick != k || subPick >= 0) { pick = k; subPick = -1; Paint(); } });
                b.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); pick = k; subPick = -1; Choose(); });
            }
        }

        void Paint()
        {
            int n = 0;
            foreach (var b in ring.Children()) { b.EnableInClassList("wheel__slot--on", n == pick); n++; }
            var o = Current;
            who.text = cat.Name;
            what.text = o.label;
            why.text = o.reason ?? o.detail ?? "";
            why.EnableInClassList("wheel__why", o.reason != null);
            var subs = options[pick].sub;
            bool list = subs != null && options[pick].reason == null;
            Ui.Show(items, list);
            if (!list) return;
            items.Clear();
            for (int i = 0; i < subs.Count; i++)
            {
                int k = i;
                var s = subs[i];
                var row = Ui.El("wheel__row", items);
                Ui.Icon(s.icon, "", row);
                var col = Ui.El("grow", row);
                Ui.Text(s.label, "strong", col);
                Ui.Text(s.reason ?? s.detail, "caption", col);
                row.EnableInClassList("wheel__row--on", i == subPick);
                row.EnableInClassList("wheel__slot--off", s.reason != null);
                row.RegisterCallback<PointerMoveEvent>(_ => { if (subPick != k) { subPick = k; Paint(); } });
                row.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); subPick = k; Choose(); });
            }
        }

        Ui.Prompt prompt;
        void LateUpdate()
        {
            if (IsOpen) Place();
            prompt ??= new Ui.Prompt();
            // gato de rua ja tem etiqueta propria (StreetCat), com a confianca
            if (!IsOpen && Target != null && Target.Street == null && !izzy.Frozen) prompt.Set(Target.transform.position + Vector3.up * 0.85f, "pets", Target.Name);
            else prompt.Hide();
        }
    }
}
