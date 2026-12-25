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
        public void FalhaViraFalsoENaoErro()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"^\[Disk\]"));
            Assert.IsFalse(Disk.Rename(File, Copy), "nao existe");
        }
    }
}
