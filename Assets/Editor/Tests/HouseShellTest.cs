using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // O recorte so abre quando a casa esta mesmo na frente da Izzy, com a casa virada pra qualquer lado.
    public class HouseShellTest
    {
        [Test]
        public void SoAbreComElaAtras([Values(0f, 90f, 180f, 217f)] float yaw)
        {
            var go = new GameObject("casa"); var h = go.AddComponent<HouseShell>();
            go.transform.SetPositionAndRotation(new Vector3(12f, 0f, -7f), Quaternion.Euler(0f, yaw, 0f));
            h.shell = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f));
            var cam = Quaternion.Euler(42f, 0f, 0f) * Vector3.back * 11f;   // a camera do jogo olha pro norte
            bool Hides(float x, float z) { var p = go.transform.position + new Vector3(x, 0f, z); return h.Hides(p + Vector3.up * 0.9f + cam, p); }
            try
            {
                Assert.IsTrue(Hides(0f, 5f), "atras");
                Assert.IsFalse(Hides(0f, -5f), "na frente");
                Assert.IsFalse(Hides(7f, 0f), "do lado");
                Assert.IsFalse(Hides(0f, 13f), "longe atras: a vista passa por cima");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SoAConstrucaoFicaTranslucida()
        {
            var go = new GameObject("casa"); var h = go.AddComponent<HouseShell>();
            h.shell = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f));
            void Peca(string n, Vector3 at) { var p = GameObject.CreatePrimitive(PrimitiveType.Cube); p.name = n; p.transform.SetParent(go.transform, false); p.transform.localPosition = at; }
            Peca("Parede", new Vector3(0f, 1.5f, 3f)); Peca("Toldo", new Vector3(0f, 2.4f, -3.5f)); Peca("Chamine", new Vector3(1f, 5f, 0f));
            Peca("Cerca", new Vector3(0f, 0.4f, -5f)); Peca("Caixote", new Vector3(2f, 0.3f, -3.6f));
            try { CollectionAssert.AreEquivalent(new[] { "Parede", "Toldo", "Chamine" }, System.Array.ConvertAll(h.Body(), r => r.name)); }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
