using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // Regras da direcao (docs/direcao): camera, foto, curvas.
    public class DirectionTest
    {
        [Test] public void CurvasComecamETerminamNoLugar()
        {
            foreach (System.Func<float, float> f in new System.Func<float, float>[] { Ease.InOut, Ease.Out, t => Ease.Settle(t) })
            {
                Assert.AreEqual(0f, f(-1f), 1e-4f); Assert.AreEqual(1f, f(2f), 1e-4f);
            }
        }

        [Test] public void NoGestoElaNuncaFicaEntreACameraEOGato()
        {
            for (int a = -180; a < 180; a += 5)
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.back;
                Assert.GreaterOrEqual(Vector3.Angle(Interactions.Sides(dir, Vector3.back)[0], Vector3.back), 54.9f, $"chegando a {a} graus");
            }
        }

        [TestCase(1f)] [TestCase(2f)] [TestCase(4f)]
        public void CameraAbreMirandoOGato(float dist)
        {
            var eye = new Vector3(0f, 1.5f, 0f);
            var cat = new Vector3(dist * 0.3f, 0.25f, dist);
            var (yaw, pitch) = PhotoMode.Aim(eye, 0f, new[] { cat });
            Assert.Less(Vector3.Angle(Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward, cat - eye), 5f);
        }

        [Test] public void CameraIgnoraGatoNasCostas() => Assert.AreEqual((0f, 20f), PhotoMode.Aim(Vector3.up, 0f, new[] { Vector3.back }));

        [Test] public void RajadaSobeSeguraEAssentaSemDegrau()
        {
            Assert.AreEqual(0f, Wind.Envelope(0f)); Assert.AreEqual(1f, Wind.Envelope(Wind.Rise + Wind.Hold / 2f)); Assert.AreEqual(0f, Wind.Envelope(60f));
            for (float t = 0f; t < 6f; t += 0.02f) Assert.Less(Mathf.Abs(Wind.Envelope(t + 0.02f) - Wind.Envelope(t)), 0.03f, $"degrau em {t:F2} s");
        }

        [TestCase(0, null, "Ontem foi um dia tranquilo.")]
        [TestCase(1, null, "Ontem a Izzy tirou 1 foto.")]
        [TestCase(3, null, "Ontem a Izzy tirou 3 fotos.")]
        [TestCase(3, "a Mel", "Ontem a Mel voltou para casa.")]
        public void ResumoDeOntemContaUmaCoisaSo(int photos, string home, string line) => Assert.AreEqual(line, Home.Recap(photos, home));
    }
}
