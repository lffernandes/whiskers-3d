using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers.Tests
{
    public class ControlsPrefsTest
    {
        // copia: o asset do projeto e as preferencias de quem joga nao sao tocados
        InputActionAsset copy;
        [SetUp] public void Copy() => copy = Object.Instantiate(InputSystem.actions);
        [TearDown] public void Drop() => Object.DestroyImmediate(copy);

        [Test]
        public void TeclaRepetidaTrocaDeDonoENinguemFicaSem()
        {
            var interact = copy.FindAction("Interact"); var phone = copy.FindAction("Phone");
            int i = Controls.Binding(interact, false), p = Controls.Binding(phone, false);
            string e = interact.bindings[i].effectivePath, q = phone.bindings[p].effectivePath;
            interact.ApplyBindingOverride(i, q);
            Assert.AreEqual("Phone", Controls.Swap(interact, i, e));
            Assert.AreEqual(e, phone.bindings[p].effectivePath);
            Assert.AreEqual(q, interact.bindings[i].effectivePath);
        }

        [Test]
        public void TodaAcaoTemTeclaEBotao()
        {
            foreach (var map in new[] { "Player", "Camera" })
                foreach (var a in copy.FindActionMap(map).actions)
                {
                    Assert.GreaterOrEqual(Controls.Binding(a, true), 0, a.name + " sem botao no controle");
                    if (a.name != "Look") Assert.GreaterOrEqual(Controls.Binding(a, false), 0, a.name + " sem tecla");
                }
        }

        [Test]
        public void NenhumaTeclaPadraoRepeteNoMesmoGrupo()
        {
            foreach (var map in new[] { "Player", "Camera" })
            {
                var seen = new System.Collections.Generic.HashSet<string>();
                foreach (var b in copy.FindActionMap(map).bindings)
                    if (!b.isComposite) Assert.IsTrue(seen.Add(b.path), $"{map}: {b.path} repetida");
            }
        }

        [Test]
        public void PreferenciaForaDoLimiteVoltaPraDentro()
        {
            Assert.AreEqual(100, JsonUtility.FromJson<PrefsData>("{\"ambience\":40}").music, "arquivo de antes da musica: ela entra no volume cheio");
            var d = Prefs.Clamp(new PrefsData { uiScale = 999, subtitleScale = -5, textSpeed = 42, volume = 300, sensitivity = 0 });
            Assert.That(d.uiScale, Is.InRange(100, 150));
            Assert.That(d.subtitleScale, Is.InRange(100, 150));
            Assert.That(d.textSpeed, Is.InRange(0, Prefs.CharsPerSecond.Length - 1));
            Assert.That(d.volume, Is.InRange(0, 100));
            Assert.Greater(d.sensitivity, 0);
        }

        [Test]
        public void DiarioVaiEVoltaDoSave()
        {
            var go = new GameObject();
            try
            {
                var j = go.AddComponent<Journal>();
                j.Met.Add("Mel");
                for (int i = 0; i < 100; i++) j.Heard("Dona Cida", "fala " + i);
                var d = new SaveData(); j.Write(d);
                d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
                j.Met.Clear(); j.Talks.Clear(); j.Read(d);
                Assert.IsTrue(j.Met.Contains("Mel"));
                Assert.AreEqual(80, j.Talks.Count);
                Assert.AreEqual("fala 99", j.Talks[79].text);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
