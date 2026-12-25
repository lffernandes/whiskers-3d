using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Whiskers
{
    // Cores, texturas e enfeites que a Izzy escolhe, so na casa e na praca. Cada superficie tem um material proprio criado ao abrir a cena:
    // mudar o tapete muda so o tapete, e os arquivos de material nunca sao alterados.
    // As opcoes abrem com os gatos devolvidos (HomeUpgrades.Level), sem compra. Lista montada pelo GreyboxBuilder.
    [DefaultExecutionOrder(-50)]   // antes do Interior guardar os materiais opacos
    public class Decor : MonoBehaviour
    {
        [Serializable] public class Option
        {
            public string name; public int level;
            public Color color = Color.white;
            public Texture2D detail, normal; public float scale, strength;   // sem textura: cor lisa
            public GameObject thing;                                        // enfeite: aparece so com esta opcao
        }
        [Serializable] public class Surface
        {
            public string id, area, label;
            public Transform root; public Material source;   // todo renderer desta raiz com este material (null = so enfeite)
            public Option[] options;
            [NonSerialized] public Material mine;
            [NonSerialized] public int current;
        }

        public Surface[] surfaces = new Surface[0];
        public static Decor Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Map = Shader.PropertyToID("_DetailMap"), Bump = Shader.PropertyToID("_DetailNormal"),
                            Scale = Shader.PropertyToID("_DetailScale"), Strength = Shader.PropertyToID("_DetailStrength"), World = Shader.PropertyToID("_WorldDetail");

        void Awake()
        {
            Instance = this;
            foreach (var s in surfaces)
            {
                if (s.source != null)
                {
                    s.mine = new Material(s.source) { name = s.source.name };   // o nome diz o som do passo (Footsteps)
                    foreach (var r in s.root.GetComponentsInChildren<Renderer>(true)) if (Array.IndexOf(r.sharedMaterials, s.source) >= 0) r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => m == s.source ? s.mine : m);
                }
                Apply(s);
            }
        }

        void OnDestroy() { foreach (var s in surfaces) if (s.mine != null) Destroy(s.mine); }

        static int Level => HomeUpgrades.Instance != null ? HomeUpgrades.Instance.Level : 0;
        public static bool Unlocked(Option o, int cats) => cats >= o.level;
        public static bool Unlocked(Option o) => Unlocked(o, Level);
        public static int Missing(Option o) => Mathf.Max(0, o.level - Level);

        /// <summary>Troca a opcao. Bloqueada nao troca.</summary>
        public bool Pick(string id, int option)
        {
            var s = Array.Find(surfaces, x => x.id == id);
            if (s == null || option < 0 || option >= s.options.Length || !Unlocked(s.options[option])) return false;
            s.current = option;
            Apply(s);
            return true;
        }

        static void Apply(Surface s)
        {
            var o = s.options[s.current];
            foreach (var x in s.options) if (x.thing != null && x.thing.activeSelf != (x == o)) x.thing.SetActive(x == o);
            if (s.mine == null) return;
            s.mine.SetColor(Base, o.color);
            s.mine.SetTexture(Map, o.detail); s.mine.SetTexture(Bump, o.normal);
            s.mine.SetFloat(Scale, o.scale); s.mine.SetFloat(Strength, o.strength);
            s.mine.SetFloat(World, o.detail != null ? 1f : 0f);
            if (o.detail != null) s.mine.EnableKeyword("_WORLD_DETAIL"); else s.mine.DisableKeyword("_WORLD_DETAIL");
        }

        // Grava o nome da opcao, nao a posicao: a lista pode crescer no meio.
        public void Write(SaveData d) { foreach (var s in surfaces) d.decor.Add(new SaveData.Look { id = s.id, option = s.options[s.current].name }); }
        public void Read(SaveData d)
        {
            foreach (var l in d.decor)
            {
                var s = Array.Find(surfaces, x => x.id == l.id);
                int i = s == null ? -1 : Array.FindIndex(s.options, o => o.name == l.option);
                if (i < 0) continue;   // opcao que saiu do jogo: fica a padrao
                s.current = i;
                Apply(s);
            }
        }

        public IEnumerable<Surface> In(string area) => surfaces.Where(s => s.area == area);
    }
}
