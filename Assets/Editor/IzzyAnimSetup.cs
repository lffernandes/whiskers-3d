using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Configura a Universal Animation Library (Quaternius, CC0) como Humanoid e monta o Animator da Izzy.
    // Qualquer modelo Humanoid (a Izzy do Blender) reaproveita essas animacoes por retarget.
    public static class IzzyAnimSetup
    {
        public const string LibraryPath = "Assets/ThirdParty/Quaternius/UAL/AnimationLibrary_Unity_Standard.fbx";
        public const string ControllerPath = "Assets/Art/Izzy/Izzy.controller";
        public const string IzzyRigPath = "Assets/Art/Izzy/Izzy_Rig.fbx";
        public const string MaterialPath = "Assets/Art/Izzy/Izzy_Cozy.mat";
        const string AlbedoPath = "Assets/Art/Izzy/Textures/Izzy_Albedo.png";
        const string NormalPath = "Assets/Art/Izzy/Textures/Izzy_Normal.png";

        [MenuItem("Whiskers/Setup Animacoes Izzy")]
        public static void Run()
        {
            ConfigureHumanoid(LibraryPath, isLibrary: true);
            if (AssetImporter.GetAtPath(IzzyRigPath) != null) ConfigureHumanoid(IzzyRigPath, isLibrary: false);
            BuildController();
            BuildMaterial();
            Debug.Log("[IzzyAnim] biblioteca Humanoid + controller prontos.");
        }

        // Humanoid com avatar proprio; na biblioteca, clipes *_Loop em loop e nomes sem o prefixo "Rig|".
        public static void ConfigureHumanoid(string path, bool isLibrary)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = isLibrary;
            if (!isLibrary) imp.humanDescription = new HumanDescription();   // mapeia do zero: o mapa salvo apontava pra osso que mudou de nome
            imp.SaveAndReimport();
            if (!isLibrary)
            {
                // o mapeamento automatico as vezes pega osso de cabelo como olho/mandibula: osso de mola nunca e corpo
                var hd = imp.humanDescription;
                hd.human = hd.human.Where(h => !h.boneName.StartsWith("Hair")).ToArray();
                imp.humanDescription = hd;
                imp.SaveAndReimport();
                return;
            }

            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Split('|').Last();
                bool loop = c.name.Contains("_Loop") || c.name == "Fixing_Kneeling";
                c.loopTime = loop;
                // Movimento vem do CharacterController: raiz presa na pose (sem deslizar nem girar).
                c.lockRootRotation = c.keepOriginalOrientation = true;
                c.lockRootHeightY = c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        // Material toon da Izzy com as texturas assadas no Blender (Art/izzy_cozy_build.py).
        static void BuildMaterial()
        {
            if (AssetImporter.GetAtPath(NormalPath) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Whiskers/Toon"));
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = Shader.Find("Whiskers/Toon");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            m.SetFloat("_BumpScale", 0.8f);
            m.SetFloat("_OutlineWidth", 0.008f);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
        }

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(LibraryPath).OfType<AnimationClip>().First(c => c.name == name);

        static void BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Caring", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("PickUp", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;

            // Andar elegante (Walk_Formal) combina com a Izzy vaidosa (GDD §4.2.2); timeScale casa o passo com a velocidade do jogo.
            var loco = ac.CreateBlendTreeInController("Locomocao", out var locoTree);
            locoTree.blendParameter = "Speed";
            locoTree.useAutomaticThresholds = false;
            locoTree.AddChild(Clip("Idle_Loop"), 0f);
            locoTree.AddChild(Clip("Walk_Formal_Loop"), 3f);
            locoTree.AddChild(Clip("Jog_Fwd_Loop"), 5.5f);
            SetTimeScales(locoTree, 1f, 1.45f, 1.25f);

            var crouch = ac.CreateBlendTreeInController("Agachada", out var crouchTree);
            crouchTree.blendParameter = "Speed";
            crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(Clip("Crouch_Idle_Loop"), 0f);
            crouchTree.AddChild(Clip("Crouch_Fwd_Loop"), 1.4f);
            SetTimeScales(crouchTree, 1f, 1.2f);

            var caring = sm.AddState("Cuidando");
            caring.motion = Clip("Fixing_Kneeling");
            var interact = sm.AddState("Interagir");
            interact.motion = Clip("Interact");
            var pick = sm.AddState("PegarGato");
            pick.motion = Clip("PickUp_Table");
            sm.defaultState = loco;

            Link(loco, crouch, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            Link(crouch, loco, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            foreach (var from in new[] { loco, crouch })
                Link(from, caring, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Caring");
            Link(caring, loco, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Caring");

            // Acoes curtas: de qualquer estado, voltam sozinhas pra locomocao no fim.
            foreach (var (state, trigger) in new[] { (interact, "Interact"), (pick, "PickUp") })
            {
                var t = sm.AddAnyStateTransition(state);
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);
                t.duration = 0.1f;
                t.canTransitionToSelf = false;
                var back = state.AddTransition(loco);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.2f;
            }
            AssetDatabase.SaveAssets();
        }

        static AnimatorStateTransition Link(AnimatorState a, AnimatorState b, float duration)
        {
            var t = a.AddTransition(b);
            t.hasExitTime = false;
            t.duration = duration;
            return t;
        }

        static void SetTimeScales(BlendTree tree, params float[] scales)
        {
            var kids = tree.children;
            for (int i = 0; i < kids.Length; i++) kids[i].timeScale = scales[i];
            tree.children = kids;
        }
    }
}
