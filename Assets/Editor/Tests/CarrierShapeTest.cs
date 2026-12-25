using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Whiskers.Tests
{
    public class CarrierShapeTest
    {
        // A cabeca do gato e mais larga que a caixa e fica pra fora na frente: ali nada pode passar da altura do peito dele.
        [Test]
        public void NadaCruzaACabecaDoGatoNaFrenteDaCaixa()
        {
            var box = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Props/Resources/Props/Caixa.prefab");
            var seat = box.GetComponent<Carrier>().seat.localPosition;
            float top = 0f, door = 0f;
            foreach (var f in box.GetComponentsInChildren<MeshFilter>())
                foreach (var v in f.sharedMesh.vertices.Select(v => box.transform.InverseTransformPoint(f.transform.TransformPoint(v))))
                {
                    if (v.z > seat.z - 0.04f) top = Mathf.Max(top, v.y);
                    door = Mathf.Max(door, v.z);
                }
            Assert.Less(top, seat.y + 0.21f, "o queixo mais baixo (Bolacha) fica 0,23 acima do piso");
            Assert.Greater(door, seat.z + 0.22f, "peito e patas da frente cabem antes da porta");
        }
    
        // Ida e volta pelo mesmo lado: pela direita da Izzy (90), nunca pela esquerda (-90 = 270).
        [TestCase(180f, 0f)] [TestCase(-179f, 4f)] [TestCase(0f, 180f)] [TestCase(6f, -178f)]
        public void CaixaGiraSemprePelaDireita(float from, float to)
        {
            for (float u = 0f; u <= 1f; u += 0.05f)
            {
                float y = Mathf.Repeat(Carrier.Around(from, to, u) + 90f, 360f) - 90f;
                Assert.That(y, Is.InRange(-1f, 183f), $"{from} para {to}, em {u:F2}");
            }
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(to, Carrier.Around(from, to, 1f))), 0.01f, "termina onde devia");
        }
    }
}
