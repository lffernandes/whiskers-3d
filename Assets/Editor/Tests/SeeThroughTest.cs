using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // Clareia numa copia, some de vez no 1 e devolve o material de verdade; a cor trocada na decoracao vale na abertura seguinte.
    public class SeeThroughTest
    {
        [Test]
        public void ClareiaEDevolveOMaterial()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); var r = go.GetComponent<Renderer>();
            var m = new Material(Shader.Find("Whiskers/Toon")); r.sharedMaterial = m;
            var s = new SeeThrough(new[] { r });
            try
            {
                s.Set(0.5f);
                Assert.AreNotSame(m, r.sharedMaterial); Assert.IsFalse(r.forceRenderingOff);
                s.Set(1f);
                Assert.IsTrue(r.forceRenderingOff, "invisivel nem desenha");
                s.Set(0f);
                Assert.AreSame(m, r.sharedMaterial); Assert.IsFalse(r.forceRenderingOff);
                m.SetColor("_BaseColor", Color.red);
                s.Set(0.5f);
                Assert.AreEqual(Color.red, r.sharedMaterial.GetColor("_BaseColor"));
                Assert.Greater(r.sharedMaterial.renderQueue, 2999, "copiar o material nao pode trazer de volta a fila de opaco");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(m); }
        }
    }
}
