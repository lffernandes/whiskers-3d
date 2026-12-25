using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;

namespace Whiskers.Tests
{
    public class SoundTest
    {
        [TestCase("Cidade", true, false, 99f, "casa")]
        [TestCase("Cidade", false, false, 99f, "cidade")]
        [TestCase("Floresta", false, false, 99f, "floresta")]
        [TestCase("Greybox_Rua", true, true, 0f, "casa")]
        [TestCase("Greybox_Rua", false, true, 0f, "noite")]
        [TestCase("Greybox_Rua", false, false, 5f, "praca")]
        [TestCase("Greybox_Rua", false, false, 30f, "ilha")]
        public void LugarEscolheMusica(string cena, bool dentro, bool noite, float praca, string musica) =>
            Assert.AreEqual(musica, Sound.Place(cena, dentro, noite, praca));

        // Nome errado no codigo seria um silencio que ninguem percebe.
        [Test]
        public void TodoEfeitoPedidoNoCodigoExiste()
        {
            var tem = new HashSet<string>();
            foreach (var c in Resources.LoadAll<AudioClip>("Sfx")) tem.Add(Sound.KeyOf(c.name));
            foreach (var f in System.IO.Directory.GetFiles("Assets/Scripts", "*.cs"))
                foreach (System.Text.RegularExpressions.Match linha in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(f), "Sound\\.(Play|Ui|Loop)\\([^;]*"))
                    foreach (System.Text.RegularExpressions.Match n in System.Text.RegularExpressions.Regex.Matches(linha.Value, "\"([a-z]+(_[a-z]+)*)\""))
                        if (n.Groups[1].Value is not ("sache" or "ratinho" or "bolinha")) Assert.IsTrue(tem.Contains(n.Groups[1].Value), $"{n.Groups[1].Value} em {f}");
            foreach (var p in new[] { "Pedra", "Grama", "Madeira", "Areia" }) Assert.GreaterOrEqual(Resources.LoadAll<AudioClip>("Passos/" + p).Length, 4, p);
        }

        [Test]
        public void TodaMusicaExiste()
        {
            foreach (var m in new[] { "tema", "ilha", "praca", "casa", "noite", "floresta", "cidade", "entrega" })
                Assert.NotNull(Resources.Load<AudioClip>("Musica/" + m), m);
        }

        [Test]
        public void MixerTemVolumePraCadaGrupo()
        {
            var mixer = Resources.Load<AudioMixer>("Mixer");
            Assert.NotNull(mixer);
            Assert.IsTrue(mixer.GetFloat("Geral", out _));
            foreach (var g in System.Enum.GetNames(typeof(Sound.Group)))
            {
                Assert.IsTrue(mixer.GetFloat(g, out _), g);
                Assert.AreEqual(1, mixer.FindMatchingGroups(g).Length, g);
            }
        }

        [Test]
        public void VariacaoNuncaRepete()
        {
            for (int n = 2; n < 7; n++)
                for (int last = 0; last < n; last++)
                {
                    var saiu = new HashSet<int>();
                    for (float r = 0f; r <= 1f; r += 0.01f) saiu.Add(Sound.Another(n, last, r));
                    Assert.IsFalse(saiu.Contains(last));
                    Assert.AreEqual(n - 1, saiu.Count);
                }
        }

        [TestCase("patas_3", "patas")]
        [TestCase("ronrom_a", "ronrom_a")]
        [TestCase("ronrom_a_2", "ronrom_a")]
        public void VariacaoPertenceAoNome(string clipe, string nome) => Assert.AreEqual(nome, Sound.KeyOf(clipe));

        [Test]
        public void VolumeAntigoVale()
        {
            var d = Prefs.Clamp(new PrefsData { effects = 40, ambience = 20 });
            Assert.AreEqual(40, d.voice);
            d.voice = 90;
            Assert.AreEqual(90, Prefs.Clamp(d).voice);   // so migra uma vez
        }
    }
}
