using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // Lanterna: achada uma vez so, gasta so o tempo acesa, nunca fica acesa sem carga e volta igual do jogo salvo.
    public class LanternTest
    {
        GameObject go; Inventory inv; Lantern lamp;

        [SetUp] public void SetUp() { go = new GameObject("izzy-teste"); inv = go.AddComponent<Inventory>(); lamp = go.AddComponent<Lantern>(); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(go);

        static T Json<T>(T d) => JsonUtility.FromJson<T>(JsonUtility.ToJson(d));

        [Test] public void SoSePegaUmaVez()
        {
            Assert.IsFalse(inv.Has("lanterna"), "jogo novo comeca sem ela");
            var table = new GameObject("mesa").AddComponent<LanternPickup>();
            Assert.IsTrue(table.Give(inv));
            Assert.IsFalse(table.Give(inv));
            Assert.AreEqual(1, inv.Owned("lanterna"));
            Object.DestroyImmediate(table.gameObject);
        }

        [Test] public void SemLanternaNaoAcende()
        {
            lamp.Set(true); lamp.Carry(true);
            Assert.IsFalse(lamp.On || lamp.Out);
        }

        [Test] public void GastaAteApagarENaoAcendeVazia()
        {
            inv.Add("lanterna");
            lamp.Set(true);
            Assert.IsTrue(lamp.On && lamp.Out, "acender tira da mochila");
            lamp.Spend(lamp.batterySeconds / 2f);
            Assert.AreEqual(50f, lamp.Battery, 0.01f);
            Assert.AreEqual("50%", lamp.Charge);
            lamp.Spend(lamp.batterySeconds * 0.4f);
            StringAssert.StartsWith("Fraca", lamp.Charge);
            Assert.IsTrue(lamp.On);
            lamp.Spend(lamp.batterySeconds);
            Assert.AreEqual(0f, lamp.Battery);
            Assert.IsFalse(lamp.On);
            lamp.Set(true);
            Assert.IsFalse(lamp.On, "vazia nao acende");
            Assert.AreEqual("Vazia", lamp.Charge);
        }

        [Test] public void GuardadaFicaApagada()
        {
            inv.Add("lanterna");
            lamp.Set(true); lamp.Carry(false);
            Assert.IsFalse(lamp.On || lamp.Out);
        }

        [Test] public void SaveGuardaCargaEMaoEVoltaApagada()
        {
            inv.Add("lanterna");
            lamp.Set(true); lamp.Spend(lamp.batterySeconds * 0.3f);
            var d = new SaveData(); inv.Write(d); lamp.Write(d); d = Json(d);
            var other = new GameObject("outra"); var bag = other.AddComponent<Inventory>(); var l = other.AddComponent<Lantern>();
            bag.Read(d); l.Read(d);
            Assert.AreEqual(70f, l.Battery, 0.01f);
            Assert.IsTrue(l.Out); Assert.IsFalse(l.On);
            Assert.AreEqual(1, bag.Owned("lanterna"));
            Object.DestroyImmediate(other);
        }

        [Test] public void OFachoTemSombraENasceApagado()
        {
            var g = Resources.Load<GameObject>("Props/Lanterna");
            Assert.IsNotNull(g);
            var l = g.GetComponentInChildren<Light>(true);
            Assert.AreEqual(LightType.Spot, l.type);
            Assert.AreEqual(LightShadows.Soft, l.shadows);
            Assert.IsFalse(l.enabled);
        }
    }
}
