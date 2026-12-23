using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // O gato decide antes de encostar: contorna, para quando nao tem saida, e so sobe onde cabe.
    public class CatSteerTest
    {
        static readonly Vector3 O = new(0f, 800f, 0f);
        GameObject root;
        CatBody cat;

        [SetUp]
        public void Setup()
        {
            root = new GameObject("teste");
            Box("chao", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            var g = new GameObject("gato");
            g.transform.SetParent(root.transform);
            g.transform.position = O;
            cat = g.AddComponent<CatBody>();
        }

        [TearDown] public void Clean() => Object.DestroyImmediate(root);

        Collider Box(string name, Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(root.transform);
            g.transform.position = O + at;
            g.transform.localScale = size;
            Physics.SyncTransforms();
            return g.GetComponent<Collider>();
        }

        [Test]
        public void LivreVaiReto()
        {
            Assert.AreEqual(Vector3.forward, cat.Steer(Vector3.forward, 1f, out float open));
            Assert.AreEqual(1f, open);
        }

        [Test]
        public void ContornaCaixaPeloLadoLivre()
        {
            Box("caixa", new Vector3(0f, 0.5f, 0.9f), new Vector3(0.5f, 1f, 0.3f));
            Box("muro", new Vector3(0.6f, 0.5f, 0f), new Vector3(0.1f, 1f, 6f));   // direita fechada
            var dir = cat.Steer(Vector3.forward, 1f, out float open);
            Assert.Less(dir.x, -0.2f);
            Assert.Greater(open, 0.4f);
        }

        [Test]
        public void MeioFioNaoEObstaculo()
        {
            Box("meio-fio", new Vector3(0f, 0.09f, 0.8f), new Vector3(3f, 0.18f, 0.5f));
            Assert.AreEqual(Vector3.forward, cat.Steer(Vector3.forward, 1f, out _));
        }

        [Test]
        public void SobeNoBancoMasNaoNoMuroFinoNemOcupado()
        {
            var banco = Box("banco", new Vector3(0f, 0.2f, 1.5f), new Vector3(1.4f, 0.4f, 0.5f));
            Assert.IsTrue(Perch.On(banco, O, null, out var p));
            Assert.AreEqual(O.y + 0.4f, p.land.y, 0.01f);
            Assert.Less(p.start.z, 1.25f, "pula do lado de ca");
            Assert.Greater(Mathf.Abs((p.facing * Vector3.forward).x), 0.99f, "fica ao comprido");
            Assert.IsTrue(Perch.Down(p.land, Vector3.back, null, out var down));
            Assert.AreEqual(O.y, down.y, 0.01f);

            Box("ocupado", new Vector3(0f, 0.6f, 1.5f), new Vector3(1.4f, 0.4f, 0.5f));
            Assert.IsFalse(Perch.On(banco, O, null, out _));
            Assert.IsFalse(Perch.On(Box("muro", new Vector3(0f, 0.35f, -2f), new Vector3(3f, 0.7f, 0.1f)), O, null, out _));
        }
    }
}
