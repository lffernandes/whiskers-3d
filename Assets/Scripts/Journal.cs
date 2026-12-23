using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Caderno da Izzy (GDD §15.1 app Notas, §10.2 historico de dialogo): quem ela ja conheceu e o que ja foi dito.
    // So guarda e devolve; quem mostra e o celular (app Diario) e a conversa (falas anteriores).
    public class Journal : MonoBehaviour
    {
        [System.Serializable] public struct Line { public string who, text; public int day; }
        const int MaxLines = 80;

        public readonly HashSet<string> Met = new();
        public readonly List<Line> Talks = new();

        StreetCat[] cats;
        float lookAt;

        void Start() => cats = FindObjectsByType<StreetCat>(FindObjectsInactive.Include);

        // Conheceu = o gato ja reparou nela. Nada aparece no diario antes disso.
        void Update()
        {
            if (Time.time < lookAt) return;
            lookAt = Time.time + 0.5f;
            foreach (var c in cats)
                if (c != null && c.isActiveAndEnabled && c.CurrentState != StreetCat.State.Idle && Met.Add(c.catName)) Ui.Toast("book", $"{c.catName} entrou no diário.");
        }

        public void Heard(string who, string text)
        {
            Talks.Add(new Line { who = who, text = text, day = GameTime.Instance != null ? GameTime.Instance.Day : 1 });
            if (Talks.Count > MaxLines) Talks.RemoveAt(0);
        }

        public void Write(SaveData d) { d.met.AddRange(Met); d.talks.AddRange(Talks); }
        public void Read(SaveData d) { Met.Clear(); Met.UnionWith(d.met); Talks.Clear(); Talks.AddRange(d.talks); }

        // Do GDD §19.1, resumido em docs/identidade-visual.md. Sao os gatos dela: ja estao no caderno desde o comeco.
        public static readonly (string name, string about)[] Home =
        {
            ("Theo", "O mais velho e o primeiro que resgatei. Calmo, carinhoso, dorminhoco de colo e de sol."),
            ("Gael", "Brincalhão e curioso. Me segue pela casa, sobe nos móveis e derruba coisas."),
            ("Heitor", "O mais tímido. Se esconde de estranhos e só chega perto com a casa quieta."),
            ("Graveto", "Chegou por último, ainda com jeito de rua. Come rápido e não desgruda de mim."),
        };
    }
}
