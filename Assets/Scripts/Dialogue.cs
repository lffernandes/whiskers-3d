using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Conversa: caixa embaixo, longe do rosto de quem fala; o mundo continua e a camera nao muda.
    // Confirmar completa a frase e depois avanca; escolha sem pressa nenhuma. Pausa continua valendo.
    public class Dialogue : MonoBehaviour
    {
        public sealed class Beat
        {
            public string who, text;
            public List<(string say, Beat[] then)> choices;   // depois do texto
            public Beat(string who, string text) { this.who = who; this.text = text; }
            public Beat Ask(string say, params Beat[] then) { (choices ??= new()).Add((say, then)); return this; }
        }

        public static bool IsOpen { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsOpen = false;

        readonly List<Beat> queue = new();
        Beat beat;
        Transform other;
        Izzy izzy; Journal journal; IzzyFace face; TopDownCamera view;
        float shown, waited;
        int painted, openFrame;

        void Awake() { izzy = GetComponent<Izzy>(); journal = GetComponent<Journal>(); IsOpen = false; }

        public bool Play(Transform who, params Beat[] beats)
        {
            if (IsOpen || izzy.Busy || beats.Length == 0) return false;
            if (root == null || root.panel == null) Build();
            IsOpen = true;
            other = who;
            izzy.Frozen = true;
            face = GetComponentInChildren<IzzyFace>();
            GetComponentInChildren<IzzyHands>()?.LookAt(() => other.position + Vector3.up * 1.35f);
            if (Camera.main != null && Camera.main.TryGetComponent(out view)) view.talkingTo = who;
            queue.Clear(); queue.AddRange(beats);
            openFrame = Time.frameCount;
            Ui.Fade(root, true);
            Ui.Show(log, false);
            Next();
            return true;
        }

        void Next()
        {
            if (queue.Count == 0) { Close(); return; }
            beat = queue[0]; queue.RemoveAt(0);
            shown = 0f; waited = 0f; painted = -1;
            openFrame = Time.frameCount;   // o aperto que trouxe esta fala nao completa ela
            Sound.Ui("ui_aba");
            journal.Heard(beat.who, beat.text);
            bool izzySpeaks = beat.who == "Izzy";
            name_.text = beat.who;
            badge.text = beat.who[..1];
            badge.EnableInClassList("avatar--izzy", izzySpeaks);
            Ui.Show(tag, Prefs.Now.speakerName);
            if (izzySpeaks && face != null) face.Talk(beat.text.Length * 0.045f);
            answers.Clear();
            Ui.Show(answers, false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            izzy.Frozen = false;
            if (view != null) view.talkingTo = null;
            GetComponentInChildren<IzzyHands>()?.LookAt(null);
            Ui.Fade(root, false);
            Ui.Show(answers, false);
            Ui.Pop(root);
        }

        void OnDisable() => IsOpen = false;

        bool Done => shown >= beat.text.Length;

        void Update()
        {
            if (!IsOpen || Menus.Open) return;
            // as duas se olham
            var to = other.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 6f * Time.deltaTime);

            if (Controls.Journal.WasPressedThisFrame()) ToggleLog();
            float cps = Prefs.CharsPerSecond[Prefs.Now.textSpeed];
            if (!Done) { shown = cps <= 0f ? beat.text.Length : shown + cps * Time.deltaTime; if (Done) Finished(); }
            else if (beat.choices == null) waited += Time.deltaTime;
            Paint();
            if (log.style.display == DisplayStyle.Flex) return;   // lendo as anteriores: nada avanca
            if (Time.frameCount == openFrame) return;
            if (Controls.Confirm) Advance();
            else if (Prefs.Now.autoAdvance && Done && beat.choices == null && waited > 1.4f + beat.text.Length * 0.05f) Next();
        }

        /// <summary>Completa a frase; se ja estava inteira, segue. Com escolha na tela, quem responde e o botao.</summary>
        public void Advance()
        {
            if (!Done) { shown = beat.text.Length; Finished(); Paint(); }
            else if (beat.choices == null) Next();
        }

        void Finished()
        {
            if (beat.choices == null) return;
            Ui.Show(answers, true);
            foreach (var (say, then) in beat.choices)
                Ui.Btn(null, say, () => { Ui.Pop(root); queue.Clear(); queue.Add(new Beat("Izzy", say)); queue.AddRange(then); Next(); }, "answer", answers);
            Ui.Push(root, null);
            Ui.FocusFirst(answers);
        }

        // Texto inteiro desde o comeco, com o resto transparente: a linha nao pula enquanto escreve.
        void Paint()
        {
            int n = Mathf.Min((int)shown, beat.text.Length);
            if (n == painted) return;
            painted = n;
            words.text = n >= beat.text.Length ? beat.text : beat.text[..n] + "<alpha=#00>" + beat.text[n..];
            Ui.Fade(next, n >= beat.text.Length && beat.choices == null);
        }

        void ToggleLog()
        {
            bool on = log.style.display != DisplayStyle.Flex;
            Ui.Show(log, on);
            if (!on) return;
            log.Clear();
            for (int i = Mathf.Max(0, journal.Talks.Count - 13); i < journal.Talks.Count - 1; i++)
            {
                var l = journal.Talks[i];
                Ui.Text(l.who, "caption strong", log);
                Ui.Text(l.text, "body", log);
            }
            if (log.childCount == 0) Ui.Text("Nenhuma fala anterior.", "caption", log);
            log.schedule.Execute(() => log.scrollOffset = new Vector2(0f, 99999f)).StartingIn(30);
        }

        VisualElement root, tag, answers, next;
        ScrollView log;
        Label name_, badge, words;

        void Build()
        {
            root = Ui.El("talk away", Ui.Layer("screens"));
            root.pickingMode = PickingMode.Ignore;
            log = Ui.Scroll(root, "card talk__log");
            answers = Ui.El("talk__answers", root);
            var card = Ui.El("card talk__card", root);
            card.RegisterCallback<PointerDownEvent>(_ => { if (IsOpen && !Menus.Open) Advance(); });
            tag = Ui.El("talk__who", card);
            badge = Ui.Text("", "avatar", tag);
            name_ = Ui.Text("", "strong", tag);
            words = Ui.Text("", "talk__text", card);
            words.enableRichText = true;
            var foot = Ui.El("talk__foot", card);
            Ui.Hint("Journal", "Falas anteriores", foot);
            Ui.El("grow", foot);
            next = Ui.Hint("Interact", "Continuar", foot);
            Ui.Show(answers, false);
        }
    }
}
