using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    public class LoadingTest
    {
        [Test]
        public void FioNuncaPassaDoProgressoReal()
        {
            float s = 0f;
            foreach (float real in new[] { 0f, 0.1f, 0.1f, 0.45f, 0.9f, 0.9f, 0.9f, 0.9f })
                for (int i = 0; i < 20; i++) { s = Loading.Follow(s, real, false, 0.016f); Assert.LessOrEqual(s, real); }
            for (int i = 0; i < 500; i++) s = Loading.Follow(s, 1f, false, 0.05f);
            Assert.AreEqual(0.9f, s, 1e-4f, "espera a ativacao sem chegar ao fim");
            Assert.AreEqual(s, Loading.Follow(s, 0.2f, false, 0.05f), "a segunda leitura (volta ao menu) nao enrola o fio de novo");
            for (int i = 0; i < 50; i++) s = Loading.Follow(s, 1f, true, 0.05f);
            Assert.AreEqual(1f, s);
        }

        [Test]
        public void CenaSoLigaLidaEVistaPorCincoSegundos()
        {
            Assert.AreEqual(5f, Loading.MinimumSeconds);
            Assert.IsFalse(Loading.MayActivate(0.9f, 4.9f), "carregou rapido: espera a tela completar o tempo");
            Assert.IsFalse(Loading.MayActivate(0.89f, 60f), "demorou: ainda nao terminou de ler");
            Assert.IsTrue(Loading.MayActivate(0.9f, 5f));
            Assert.IsTrue(Loading.MayActivate(0.9f, 12f), "demorou mais que o minimo: nao espera mais nada");
            for (float s = 0f; s < 20f; s += 0.5f) foreach (float real in new[] { 0f, 0.3f, 0.9f }) Assert.LessOrEqual(Loading.Shown(real, s), real);
        }

        // medido no ciclo inteiro: Izzy, Theo, Gael e Heitor de 42% a 85% da largura; Graveto, no peitoril, ate 95,5%; altura de 27% a 93%.
        // Em 4:3 so o rabo do Graveto encosta na borda durante a volta: o menu tem preferencia.
        [TestCase(1920, 1080)] [TestCase(1280, 800)] [TestCase(1024, 768)] [TestCase(2560, 1080)] [TestCase(3440, 1440)] [TestCase(3840, 1080)]
        public void PersonagensInteirosELadoDoTituloLivre(int w, int h)
        {
            var r = TitleArt.Fit(w, h);
            Assert.GreaterOrEqual(r.y + r.height * 0.27f, 0f); Assert.LessOrEqual(r.y + r.height * 0.93f, h + 0.5f);
            Assert.LessOrEqual(r.x + r.width * (w >= h * 1.6f ? 0.955f : 0.85f), w + 0.5f);
            Assert.Greater(r.x + r.width * 0.42f, w * 0.36f, "coluna do menu");
            Assert.LessOrEqual(r.y, 0.01f); Assert.GreaterOrEqual(r.yMax, h - 0.01f);
        }
    }
}
