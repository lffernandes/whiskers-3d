using UnityEditor;

namespace Whiskers.EditorTools
{
    // Texturas de personagem (Assets/Art/**/Textures): compressao de alta qualidade (BC7/ASTC),
    // filtro trilinear e anisotropico. A compressao padrao fazia blocos visiveis no pelo e no cabelo.
    public class ArtTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") || !assetPath.Contains("/Textures/")) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_Normal.png")) ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.EndsWith("_Detail.png")) ti.sRGBTexture = false;   // detalhe de ambiente: 0,5 = neutro, valor linear
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.filterMode = UnityEngine.FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;   // mips mais nitidos de longe (camera alta)
        }
    }
}
