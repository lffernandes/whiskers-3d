using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Whiskers.Tests
{
    public class TextureCompressionTest
    {
        // Lado que nao e multiplo de 4: a Unity ignora a compressao sem avisar (a capa do titulo ocupava 14 MB assim).
        [Test]
        public void TexturaPedidaComprimidaFicaComprimida()
        {
            var raw = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art", "Assets/UI/Resources" }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => AssetImporter.GetAtPath(p) is TextureImporter t && t.textureCompression != TextureImporterCompression.Uncompressed)
                .Where(p => !GraphicsFormatUtility.IsCompressedFormat(AssetDatabase.LoadAssetAtPath<Texture2D>(p).graphicsFormat)).ToArray();
            Assert.IsEmpty(raw, "Sem compressao: " + string.Join(", ", raw));
        }
    }
}
