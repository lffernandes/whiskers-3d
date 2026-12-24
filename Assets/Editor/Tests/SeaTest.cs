using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // O barco boia na agua que se ve: a onda do Sea.cs tem que ser a mesma do Mar.hlsl.
    public class SeaTest
    {
        [Test]
        public void OndaDoCodigoEIgualADoShader()
        {
            var text = File.ReadAllText("Assets/Shaders/Mar.hlsl");
            float[][] Rows(string kind, string name) => Regex.Matches(Regex.Match(text, name + @"\[4\] = \{(.*?)\};").Groups[1].Value, kind + @"\((.*?)\)")
                .Select(m => m.Groups[1].Value.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray()).ToArray();
            float[][] w = Rows("float4", "MarOndas"), f = Rows("float2", "MarForca");
            Assert.AreEqual(4, w.Length); Assert.AreEqual(4, f.Length);
            float crest = float.Parse(Regex.Match(text, @"MAR_CRISTA ([\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture);
            foreach (var (p, t) in new[] { (new Vector3(80f, 0f, 12f), 3f), (new Vector3(-61f, 0f, 90f), 47.5f) })
            {
                float h = 0f;
                for (int i = 0; i < 4; i++) { float a = (p.x * w[i][0] + p.z * w[i][1]) * w[i][2] + t * w[i][3] + f[i][1]; h += f[i][0] * (Mathf.Sin(a) - crest * Mathf.Cos(2f * a)); }
                h *= 0.78f + 0.22f * Mathf.Sin(p.x * 0.021f + p.z * 0.034f - t * 0.19f);
                Assert.AreEqual(h, Sea.Swell(p, 60f, t), 1e-3f);
            }
            StringAssert.Contains("sin(p.x * 0.4 + t) * cos(p.y * 0.35 + t * 0.8) * 0.03 * saturate(dm / 15.3 * 4.0)", text, "mudou a marola do shader: mude tambem Sea.Ripple");
            foreach (var part in new[] { "smoothstep(4.0, 34.0, dm)", "0.78 + 0.22 * sin(dot(p, float2(0.021, 0.034)) - _MarTempo * 0.19)", "r - r / length(d / _MarIlha.zw)" }) StringAssert.Contains(part, text, "mudou no shader: mude tambem no Sea.cs");
            Assert.AreEqual(0f, Sea.Swell(Vector3.one * 20f, 0f, 5f), "a praia nao tem onda longa");
        }
    }
}
