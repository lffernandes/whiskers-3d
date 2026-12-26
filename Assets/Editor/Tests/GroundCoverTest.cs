using System.IO;
using NUnit.Framework;
using UnityEngine;
using Whiskers.EditorTools;

namespace Whiskers.Tests
{
    // Miudezas do chao: mais perto da beira, nada em cima de construcao; e cada superficie com mapa de pecas do seu detalhe.
    public class GroundCoverTest
    {
        [Test]
        public void MaisDensoNaBeira()
        {
            Assert.AreEqual(1f, GreyboxBuilder.CoverWeight(0f), 1e-3f);
            Assert.Less(GreyboxBuilder.CoverWeight(0.8f), 0.7f);
            Assert.Less(GreyboxBuilder.CoverWeight(3f), 0.1f);
            var r = new Vector4(-1f, -1f, 1f, 1f);
            Assert.AreEqual(0f, GreyboxBuilder.RectDist(r, 0.5f, -0.5f));
            Assert.AreEqual(5f, GreyboxBuilder.RectDist(r, 4f, 5f), 1e-3f);
        }

        [Test]
        public void MapaDePecasTemDetalhe()
        {
            var maps = Directory.GetFiles("Assets/Art/Textures/Painted", "*_Pecas.png");
            Assert.AreEqual(8, maps.Length);
            foreach (var m in maps) Assert.IsTrue(File.Exists(m.Replace("_Pecas", "_Detail")), m);
        }
    }
}
