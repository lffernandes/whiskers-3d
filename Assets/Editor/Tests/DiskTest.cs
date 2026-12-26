using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    public class DiskTest
    {
        const string File = "teste-disk.txt", Copy = File + ".bak";
        [SetUp, TearDown] public void Clean() { Disk.Delete(File); Disk.Delete(Copy); }

        [Test]
        public void GravaTrocaEGuardaOAnterior()
        {
            Assert.IsNull(Disk.Read(File)); Assert.IsNull(Disk.ReadBytes(File)); Assert.IsFalse(Disk.Exists(File));
            Assert.IsTrue(Disk.Write(File, "um", Copy)); Assert.IsFalse(Disk.Exists(Copy), "primeira gravacao nao tem anterior");
            Assert.IsTrue(Disk.Write(File, "dois", Copy));
            Assert.AreEqual("dois", Disk.Read(File)); Assert.AreEqual("um", Disk.Read(Copy));
            Assert.IsTrue(Disk.Write(File, "três")); Assert.AreEqual("três", Disk.Read(File)); Assert.AreEqual("um", Disk.Read(Copy), "sem copia pedida, a antiga fica");
        }

        [Test]
        public void MudancaDePastaTrazOJogoUmaVezSo()
        {
            string root = System.IO.Path.Combine(Application.temporaryCachePath, "teste-mudanca"), old = root + "/velha", to = root + "/nova/Whiskers";
            if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            try
            {
                Assert.IsFalse(Disk.MoveIn(old, to), "sem pasta antiga nao ha o que trazer");
                System.IO.Directory.CreateDirectory(old + "/Photos");
                System.IO.File.WriteAllText(old + "/save.json", "antigo"); System.IO.File.WriteAllText(old + "/settings.json", "opcoes"); System.IO.File.WriteAllText(old + "/Photos/a.png", "foto");
                Assert.IsTrue(Disk.MoveIn(old, to));
                Assert.AreEqual("antigo", System.IO.File.ReadAllText(to + "/save.json")); Assert.AreEqual("opcoes", System.IO.File.ReadAllText(to + "/settings.json"));
                Assert.IsTrue(System.IO.File.Exists(to + "/Photos/a.png")); Assert.IsTrue(System.IO.File.Exists(old + "/save.json"), "a antiga fica");
                System.IO.File.WriteAllText(to + "/save.json", "novo");
                Assert.IsFalse(Disk.MoveIn(old, to)); Assert.AreEqual("novo", System.IO.File.ReadAllText(to + "/save.json"), "nunca por cima do jogo novo");
            }
            finally { if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true); }
        }

        [Test]
        public void FalhaViraFalsoENaoErro()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"^\[Disk\]"));
            Assert.IsFalse(Disk.Rename(File, Copy), "nao existe");
        }
    }
}
