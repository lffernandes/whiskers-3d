using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTests
{
    // O codigo gira ossos pelo nome e sabe de cor onde fica o bico: se o modelo mudar, estes testes avisam.
    public class SeaLifeTest
    {
        static GameObject Load(string n) => Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Mar/{n}.fbx"));

        [TestCase("Gaivota", "Corpo Pescoco Cabeca Bico Boca Rabo Asa.L Asa.R Mao.L Mao.R Ponta.L Ponta.R Perna.L Perna.R")]
        [TestCase("Golfinho", "Corpo Cabeca Meio Tras Pedunculo Rabo Peito.L Peito.R")]
        public void TemOsOssosQueOCodigoGira(string model, string bones)
        {
            var g = Load(model); var names = g.GetComponentsInChildren<Transform>().Select(t => t.name).ToHashSet();
            foreach (var b in bones.Split(' ')) Assert.IsTrue(names.Contains(b), $"{model} sem o osso {b}");
            Assert.IsNotNull(g.GetComponentInChildren<SkinnedMeshRenderer>());
            Object.DestroyImmediate(g);
        }

        [Test]
        public void PescocoEsticadoLevaOBicoOndeACacaEspera()
        {
            var root = new GameObject("g"); var g = Load("Gaivota"); g.transform.SetParent(root.transform, false);
            new Limb(root.transform, "Pescoco").Turn(Gull.NeckDown); new Limb(root.transform, "Cabeca").Turn(Gull.HeadDown);
            var mouth = root.GetComponentsInChildren<Transform>().First(t => t.name == "Boca").position;
            Assert.Less(Vector3.Distance(mouth, Gull.Tip), 0.01f, $"bico em {mouth}, caca espera {Gull.Tip}");
            Assert.Less(mouth.y, -0.16f, "o bico alcanca a agua antes da barriga (0,14 abaixo do centro)");
            Object.DestroyImmediate(root);
        }
    }
}
