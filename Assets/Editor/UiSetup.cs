using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Whiskers.EditorTools
{
    // Assets da interface: fonte SDF da Fredoka, tema (padrao da Unity + Whiskers.uss) e PanelSettings.
    public static class UiSetup
    {
        const string Font = "Assets/UI/Fonts/Fredoka.ttf";
        const string FontAssetPath = "Assets/UI/Fonts/Fredoka SDF.asset";
        const string Theme = "Assets/UI/Whiskers.tss";
        public const string PanelPath = "Assets/UI/PanelSettings.asset";

        [MenuItem("Whiskers/Setup UI")]
        public static PanelSettings Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<FontAsset>(FontAssetPath) == null)
            {
                var ttf = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(Font);
                // 90 pt + padding 9 em atlas 1024: texto nitido ate titulo grande; dinamico pega os acentos sob demanda.
                var fa = FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = "Fredoka SDF";
                AssetDatabase.CreateAsset(fa, FontAssetPath);
                fa.atlasTextures[0].name = "Fredoka SDF Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "Fredoka SDF Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                AssetDatabase.SaveAssets();
                // O tema le a fonte por caminho: reimporta depois que ela existe.
                AssetDatabase.ImportAsset("Assets/UI/Whiskers.uss", ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(Theme, ImportAssetOptions.ForceUpdate);
            }

            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, PanelPath);
            }
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Theme);
            // Escala pela tela (PC 1080p, celular, Steam Deck) mantendo a proporcao do layout de referencia.
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
            AssetDatabase.SaveAssets();
            return ps;
        }
    }

    // Icones brancos (tingidos pelo guia): sem compressao, mip trilinear pra reduzir sem serrilhar.
    class UiIconImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/UI/Resources/Icons/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Trilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
