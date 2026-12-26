using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Whiskers.Tests
{
    // Caixas chanfradas das construcoes: face virada pra fora, tamanho unitario (o colisor do cubo continua valendo) e textura em metros.
    public class BoxMeshTest
    {
        [Test]
        public void CaixasFechadasComTexturaEmMetros()
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("Assets/Greybox/Meshes/Caixas.asset").OfType<Mesh>().Where(m => m.name != "Caixas").ToArray();   // a cabeca do arquivo e vazia
            Assert.Greater(all.Length, 20);
            foreach (var m in all)
            {
                var v = m.vertices; var n = m.normals; var t = m.triangles;
                Assert.Less((m.bounds.size - Vector3.one).magnitude, 1e-3f, m.name);
                var uv = new System.Collections.Generic.List<Vector3>(); m.GetUVs(3, uv);
                Assert.IsTrue(uv.Count == v.Length && uv.All(q => q.z == 1f), m.name);
                var size = m.name.Split(' ').Take(3).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                Vector3 P(int i) => new Vector3(v[i].x * size[0], v[i].y * size[1], v[i].z * size[2]);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var face = Vector3.Cross(P(t[i + 1]) - P(t[i]), P(t[i + 2]) - P(t[i]));
                    Assert.Greater(Vector3.Dot(face, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]), 0f, m.name + " triangulo " + i / 3);
                }
                // face da frente: a medida da textura e o tamanho da face em metros
                var frente = Enumerable.Range(16, 4).ToArray();   // as 6 faces vem primeiro, 4 pontos cada; o chanfro usa a textura da vizinha
                Assert.IsTrue(frente.All(i => n[i] == Vector3.back), m.name);
                float larg = frente.Max(i => P(i).x) - frente.Min(i => P(i).x);
                Assert.AreEqual(larg, frente.Max(i => uv[i].x) - frente.Min(i => uv[i].x), 2e-3f, m.name);
            }
        }
    }
}
