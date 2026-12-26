using UnityEditor;

namespace Whiskers.EditorTools
{
    // Texturas de personagem (Assets/Art/**/Textures): compressao de alta qualidade (BC7/ASTC),
    // filtro trilinear e anisotropico. A compressao padrao fazia blocos visiveis no pelo e no cabelo.
    public class ArtTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            if (assetPath.StartsWith("Assets/UI/Resources/Viagem/"))   // arte da tela de carregamento: do tamanho que saiu do Blender (o padrao espremia pra 2048 x 2048)
            {
                ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
                foreach (var p in new[] { "Switch", "Switch2" }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = p == "Switch" ? 2048 : 4096, format = TextureImporterFormat.ASTC_6x6 });
                return;
            }
            if (!assetPath.StartsWith("Assets/Art/") || !assetPath.Contains("/Textures/")) return;
            if (assetPath.EndsWith("_Normal.png")) ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.EndsWith("_Detail.png") || assetPath.EndsWith("_Pecas.png")) ti.sRGBTexture = false;   // detalhe de ambiente: 0,5 = neutro, valor linear
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.filterMode = UnityEngine.FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;   // mips mais nitidos de longe (camera alta)
        }
    }
}
