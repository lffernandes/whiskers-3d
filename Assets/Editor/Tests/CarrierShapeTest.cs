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
    }
}
