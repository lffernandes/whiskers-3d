using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Configura os gatos feitos no Blender (Art/cat_build.py): rig Generic, clipes em loop,
    // material toon com as texturas de cada gato e um Animator compartilhado.
    public static class CatSetup
    {
        public const string Dir = "Assets/Art/Cats";
        public const string ControllerPath = Dir + "/Cat.controller";

        [MenuItem("Whiskers/Setup Gatos")]
        public static void Run()
        {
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
                    c.loopTime = !(c.name == "Groom" || c.name == "BatToy" || c.name == "Meow" || c.name == "Pounce");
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
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walk"), 0.6f);
            tree.AddChild(Clip("Trot"), 1.6f);
            tree.AddChild(Clip("Run"), 4f);
            var kids = tree.children;
            float[] scales = { 1f, 1.5f, 1.4f, 1.3f };
            for (int i = 0; i < kids.Length; i++) kids[i].timeScale = scales[i];
            tree.children = kids;
            sm.defaultState = loco;

            var poses = new[] { ("Sentada", "Sit", 1), ("Deitada", "Lie", 2), ("Alerta", "Alert", 3) };
            foreach (var (stateName, clip, id) in poses)
            {
                var st = sm.AddState(stateName);
                st.motion = Clip(clip);
                var go = loco.AddTransition(st);
                go.hasExitTime = false; go.duration = 0.35f;
                go.AddCondition(AnimatorConditionMode.Equals, id, "Pose");
                var back = st.AddTransition(loco);
                back.hasExitTime = false; back.duration = 0.25f;
                back.AddCondition(AnimatorConditionMode.NotEqual, id, "Pose");
            }
            var actions = new[] { ("Higiene", "Groom", 1), ("Brinca", "BatToy", 2), ("Mia", "Meow", 3), ("Bote", "Pounce", 4) };
            foreach (var (stateName, clip, id) in actions)
            {
                var st = sm.AddState(stateName);
                st.motion = Clip(clip);
                var go = sm.AddAnyStateTransition(st);
                go.hasExitTime = false; go.duration = 0.12f;
                go.AddCondition(AnimatorConditionMode.Equals, id, "Action");
                var back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.96f; back.duration = 0.18f;
            }
            AssetDatabase.SaveAssets();
        }
    }
}
