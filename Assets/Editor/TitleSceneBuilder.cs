using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Whiskers.EditorTools
{
    // Cena leve da tela inicial (camera, painel e Menus) e a lista de cenas do jogo. As imagens vem de Art/Titulo.
    [InitializeOnLoad]
    public static class TitleSceneBuilder
    {
        const string Title = "Assets/Scenes/Titulo.unity", Game = "Assets/Scenes/Greybox_Rua.unity", Forest = "Assets/Scenes/Floresta.unity", City = "Assets/Scenes/Cidade.unity", Images = "Assets/UI/Resources/Titulo";
        const string Pref = "Whiskers.PlayPeloTitulo", Item = "Whiskers/Play abre na tela inicial";

        static TitleSceneBuilder() => EditorApplication.delayCall += Apply;
        static void Apply() => EditorSceneManager.playModeStartScene = EditorPrefs.GetBool(Pref, true) ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Title) : null;

        [MenuItem(Item)] static void Flip() { EditorPrefs.SetBool(Pref, !EditorPrefs.GetBool(Pref, true)); Apply(); }
        [MenuItem(Item, true)] static bool Check() { Menu.SetChecked(Item, EditorPrefs.GetBool(Pref, true)); return !Application.isPlaying; }

        public static void List() => EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Title, true), new EditorBuildSettingsScene(Game, true), new EditorBuildSettingsScene(Forest, true), new EditorBuildSettingsScene(City, true) };

        [MenuItem("Whiskers/Build Tela Inicial")]
        public static void Build()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Images }))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                t.textureType = TextureImporterType.Default; t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp;
                t.alphaIsTransparency = true; t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ;
                // Switch: metade do lado (1/4 da memoria), em ASTC
                foreach (var p in new[] { "Switch", "Switch2" }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = p == "Switch" ? 2048 : 4096, format = TextureImporterFormat.ASTC_6x6 });
                t.SaveAndReimport();
            }
            // ao lado da cena aberta, pra nao fechar o trabalho de ninguem
            var open = EditorSceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x2E, 0x1C, 0x1A, 255); cam.cullingMask = 0;
            cam.gameObject.AddComponent<AudioListener>();
            var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderShadows = false; data.renderPostProcessing = false;
            new GameObject("UI").AddComponent<UnityEngine.UIElements.UIDocument>().panelSettings = UiSetup.Ensure();
            new GameObject("Menus").AddComponent<Menus>();
            EditorSceneManager.SaveScene(scene, Title);
            EditorSceneManager.SetActiveScene(open);
            EditorSceneManager.CloseScene(scene, true);
            List(); Apply();
            Debug.Log($"[Titulo] Cena salva em {Title}");
        }
    }
}
