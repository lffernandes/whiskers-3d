using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Configura os gatos feitos no Blender (Art/PrototypeV6/cat_v6_build.py): rig Generic, clipes em loop,
    // material toon com as texturas de cada gato e um Animator compartilhado.
    public static class CatSetup
    {
        public const string Dir = "Assets/Art/Cats";
        public const string ControllerPath = Dir + "/Cat.controller";

        // Momentos dos clipes, em fracao do ciclo (mesmos tempos do cat_v6_anim.py). Quem ouve: CatPartner.
        static readonly (string clip, float at, string name)[] Events =
        {
            ("Sniff", 0.92f, "cheirou"), ("Eat", 0.12f, "mordida"),
            ("Paw", 0.22f, "patadaE"), ("Paw", 0.39f, "patadaE"), ("Paw", 0.72f, "patadaD"), ("Paw", 0.89f, "patadaD"),
        };

        [MenuItem("Whiskers/Setup Gatos")]
        public static void Run()
        {
            AssetDatabase.Refresh();   // PNG e FBX vem juntos do Blender: sem isto o UV novo saia com a pintura velha
            string first = null;
            foreach (var fbx in Directory.GetFiles(Dir, "*.fbx"))
            {
                var path = fbx.Replace('\\', '/');
                first ??= path;
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = true;
                imp.SaveAndReimport();
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.name = c.takeName.Split('|').Last();
                    c.events = Events.Where(e => e.clip == c.name).Select(e => new AnimationEvent { functionName = "AnimEvent", stringParameter = e.name, time = e.at, messageOptions = SendMessageOptions.DontRequireReceiver }).ToArray();
                    c.loopTime = !(c.name == "Groom" || c.name == "BatToy" || c.name == "Meow" || c.name == "Pounce" || c.name == "Roll");
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
                BuildMaterial(Path.GetFileNameWithoutExtension(path));
            }
            if (first != null) BuildController(first);
            Debug.Log("[CatSetup] gatos configurados.");
        }

        public static string MaterialPath(string cat) => $"{Dir}/{cat}_Toon.mat";

        static void BuildMaterial(string cat)
        {
            string normal = $"{Dir}/Textures/{cat}_Normal.png";
            if (AssetImporter.GetAtPath(normal) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(cat));
            if (m == null)
            {
                m = new Material(Shader.Find("Whiskers/Toon"));
                AssetDatabase.CreateAsset(m, MaterialPath(cat));
            }
            m.shader = Shader.Find("Whiskers/Toon");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Textures/{cat}_Albedo.png"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            m.SetFloat("_BumpScale", 0.6f);
            m.SetFloat("_OutlineWidth", 0.005f);
            m.SetFloat("_WcAmount", 0f);       // gato nitido: aquarela so no cenario
            m.SetFloat("_RimStrength", 0.4f);  // borda de luz destaca do cenario pintado
            EditorUtility.SetDirty(m);
        }

        // Todos os gatos tem o mesmo esqueleto e os mesmos clipes: um controller serve pra todos.
        static void BuildController(string fbxPath)
        {
            AnimationClip Clip(string n) => AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().First(c => c.name == n);
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Pose", AnimatorControllerParameterType.Int);   // 0 em pe, 1 sentada, 2 deitada, 3 alerta
            ac.AddParameter("Action", AnimatorControllerParameterType.Int); // 0 nenhuma, 1 higiene, 2 brinca, 3 mia, 4 bote
            var sm = ac.layers[0].stateMachine;

            var loco = ac.CreateBlendTreeInController("Locomocao", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            // velocidade (m/s), meia passada (m) e fracao do ciclo com a pata no chao, iguais as do cat_v6_anim.py:
            // o ritmo sai da passada, senao a pata apoiada patina
            var gaits = new[] { ("Idle", 0f, 0f, 1f), ("Walk", 0.35f, 0.068f, 0.60f), ("Trot", 0.7f, 0.078f, 0.42f), ("Trot", 1.6f, 0.078f, 0.42f), ("Run", 2.3f, 0.09f, 0.28f), ("Run", 4.5f, 0.09f, 0.28f) };
            foreach (var g in gaits) tree.AddChild(Clip(g.Item1), g.Item2);
            var kids = tree.children;
            for (int i = 1; i < kids.Length; i++)
                kids[i].timeScale = gaits[i].Item2 * gaits[i].Item4 * Clip(gaits[i].Item1).length / (2f * gaits[i].Item3);
            tree.children = kids;
            sm.defaultState = loco;

            // agachado: parado fica em alerta, andando espreita (senao desliza congelado ate a presa)
            var low = new BlendTree { name = "Agachado", blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(low, ac);
            low.AddChild(Clip("Alert"), 0f);
            foreach (float v in new[] { 0.1f, 0.15f, 0.21f, 0.28f, 0.4f }) low.AddChild(Clip("Stalk"), v);   // degraus curtos: a mistura faz media da duracao, nao da velocidade
            kids = low.children;
            for (int i = 1; i < kids.Length; i++) kids[i].timeScale = kids[i].threshold * 0.68f * Clip("Stalk").length / (2f * 0.07f);
            low.children = kids;

            var poses = new[] { ("Sentada", "Sit", 1), ("Deitada", "Lie", 2), ("Alerta", "Alert", 3), ("Espreguica", "Stretch", 4), ("Impulso", "Coil", 5) };
            foreach (var (stateName, clip, id) in poses)
            {
                var st = sm.AddState(stateName);
                st.motion = id == 3 ? low : Clip(clip);
                var go = loco.AddTransition(st);
                go.hasExitTime = false; go.duration = id == 5 ? 0.18f : 0.35f;
                go.AddCondition(AnimatorConditionMode.Equals, id, "Pose");
                if (id == 5)   // da espreita direto pro impulso: sem isto levantava no meio
                {
                    var spring = sm.states.First(x => x.state.name == "Alerta").state.AddTransition(st);
                    spring.hasExitTime = false; spring.duration = 0.25f;
                    spring.AddCondition(AnimatorConditionMode.Equals, 5, "Pose");
                }
                var back = st.AddTransition(loco);
                back.hasExitTime = false; back.duration = 0.25f;
                back.AddCondition(AnimatorConditionMode.NotEqual, id, "Pose");
                if (id == 3) back.AddCondition(AnimatorConditionMode.NotEqual, 5, "Pose");
            }
            // Com a Izzy: entram direto de qualquer pose (cheirar -> comer sem levantar no meio).
            foreach (var (stateName, clip, id) in new[] { ("Carinho", "Pet", 6), ("Cheira", "Sniff", 7), ("Come", "Eat", 8), ("Patadas", "Paw", 9), ("NaCaixa", "Boxed", 10) })
            {
                var st = sm.AddState(stateName);
                st.motion = Clip(clip);
                var go = sm.AddAnyStateTransition(st);
                go.hasExitTime = false; go.duration = id == 9 ? 0.15f : 0.3f; go.canTransitionToSelf = false;
                go.AddCondition(AnimatorConditionMode.Equals, id, "Pose");
                go.AddCondition(AnimatorConditionMode.Equals, 0, "Action");
                var back = st.AddTransition(loco);
                back.hasExitTime = false; back.duration = 0.25f;
                back.AddCondition(AnimatorConditionMode.NotEqual, id, "Pose");
            }
            // De uma pose direto pra outra: gato sentado deita e deitado senta, sem ficar em pe no meio. Tem que vir antes da volta pro andar.
            var rests = new[] { ("Sentada", 1), ("Deitada", 2), ("Alerta", 3), ("Espreguica", 4) };
            foreach (var from in sm.states.Select(x => x.state).Where(x => x != loco && x.name != "NaCaixa").ToArray())
            {
                var home = from.transitions;
                foreach (var (name, id) in rests)
                {
                    if (from.name == name || from.name == "Impulso" && id != 3) continue;
                    var to = from.AddTransition(sm.states.First(x => x.state.name == name).state);
                    to.hasExitTime = false; to.duration = 0.45f; to.AddCondition(AnimatorConditionMode.Equals, id, "Pose");
                    to.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
                }
                from.transitions = from.transitions.Except(home).Concat(home).ToArray();
            }
            var actions = new[] { ("Higiene", "Groom", 1), ("Brinca", "BatToy", 2), ("Mia", "Meow", 3), ("Bote", "Pounce", 4), ("Rola", "Roll", 5) };
            foreach (var (stateName, clip, id) in actions)
            {
                var st = sm.AddState(stateName);
                st.motion = Clip(clip);
                st.tag = CatAnimator.ActionTag;
                var go = sm.AddAnyStateTransition(st);
                go.hasExitTime = false; go.duration = 0.12f; go.canTransitionToSelf = false;   // senao recomecava todo quadro
                go.AddCondition(AnimatorConditionMode.Equals, id, "Action");
                if (id != 4)
                {
                    var walk = st.AddTransition(loco);   // saiu andando: larga o que estava fazendo
                    walk.hasExitTime = false; walk.duration = 0.15f;
                    walk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
                    foreach (var (rest, pose) in new[] { ("Sentada", 1), ("Deitada", 2) })   // volta pra pose em que estava
                    {
                        var stay = st.AddTransition(sm.states.First(x => x.state.name == rest).state);
                        stay.hasExitTime = true; stay.exitTime = 0.96f; stay.duration = 0.18f;
                        stay.AddCondition(AnimatorConditionMode.Equals, pose, "Pose");
                    }
                }
                var back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.96f; back.duration = 0.18f;
            }
            AssetDatabase.SaveAssets();
        }
    }
}
