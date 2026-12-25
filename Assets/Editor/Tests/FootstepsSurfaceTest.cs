using NUnit.Framework;

namespace Whiskers.Tests
{
    // Material embaixo da Izzy -> som do passo (grama, pedra ou madeira).
    public class FootstepsSurfaceTest
    {
        [TestCase("Ground", Footsteps.Surface.Grama)]
        [TestCase("Canteiro", Footsteps.Surface.Grama)]
        [TestCase("Areia", Footsteps.Surface.Areia)]
        [TestCase("CalcadaLoja", Footsteps.Surface.Pedra)]
        [TestCase("Estacionamento", Footsteps.Surface.Pedra)]
        [TestCase("Caminho", Footsteps.Surface.Pedra)]
        [TestCase("MeioFio", Footsteps.Surface.Pedra)]
        [TestCase("Road", Footsteps.Surface.Pedra)]
        [TestCase("Calcada", Footsteps.Surface.Pedra)]
        [TestCase("FloorTile", Footsteps.Surface.Pedra)]
        [TestCase("FloorWood", Footsteps.Surface.Madeira)]
        [TestCase("PisoPier", Footsteps.Surface.Madeira)]
        public void MaterialViraSom(string material, Footsteps.Surface esperado) => Assert.AreEqual(esperado, Footsteps.Of(material));
    }
}
