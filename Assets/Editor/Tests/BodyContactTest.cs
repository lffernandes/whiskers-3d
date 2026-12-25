using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Whiskers.Tests
{
    // Corpos nao atravessam nada: patas e barriga dos gatos no chao em todo clipe, perna da Izzy dentro do casaco.
    public class BodyContactTest
    {
        [Test]
        public void ClipesDosGatosRespeitamOChao([Values("Mel", "Fumaça", "Theo", "Gael", "Heitor", "Graveto", "Rei")] string cat)
        {
            string path = $"Assets/Art/Cats/{cat}.fbx";
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var mesh = new Mesh();
            try
            {
                var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
                Assert.AreEqual(20, clips.Length);
                var limbs = go.GetComponentsInChildren<Transform>().Where(t => t.name.Contains("_upper.") || t.name.Contains("_lower.") || t.name.Contains("_paw.")).ToArray();
                Assert.AreEqual(12, limbs.Length);
                foreach (var clip in clips)   // perna nenhuma da meia volta de um quadro pro outro
                {
                    Quaternion[] before = null;
                    for (int f = 0; f <= Mathf.RoundToInt(clip.length * 30f); f++)
                    {
                        clip.SampleAnimation(go, f / 30f);
                        for (int b = 0; before != null && b < limbs.Length; b++)
                            Assert.Less(Quaternion.Angle(before[b], limbs[b].localRotation), 100f, $"{clip.name} quadro {f} {limbs[b].name}");
                        before = limbs.Select(t => t.localRotation).ToArray();
                    }
                }
                foreach (var clip in clips)
                    for (int k = 0; k < 4; k++)
                    {
                        clip.SampleAnimation(go, clip.length * k / 4f);
                        skin.BakeMesh(mesh, true);
                        float low = mesh.vertices.Min(v => skin.transform.TransformPoint(v).y);
                        bool airborne = clip.name.EndsWith("Run") || clip.name.EndsWith("Pounce");
                        Assert.That(low, Is.InRange(-0.008f, airborne ? 0.05f : 0.008f), $"{clip.name} em {k}/4");
                    }
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void CasacoAbreQuandoAPernaSobe()
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Whiskers.EditorTools.IzzyAnimSetup.ModelPath));
            try
            {
                var anim = go.GetComponent<Animator>();
                Assert.IsTrue(anim.isHuman);
                var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                var thigh = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var knee = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var hems = Enumerable.Range(0, 12).Select(i => hips.Find($"Skirt_{i}").GetChild(0)).ToArray();
                var skirt = go.AddComponent<Skirt>();
                skirt.Solve(1f);
                var hem = hems.OrderBy(h => (h.position - knee.position - go.transform.forward * 0.2f).sqrMagnitude).First();
                float before = Vector3.Dot(hem.position - hips.position, go.transform.forward);
                thigh.RotateAround(thigh.position, go.transform.right, -60f);
                skirt.Solve(1f);
                Assert.Greater(Vector3.Dot(hem.position - hips.position, go.transform.forward), before + 0.05f, "a perna empurra o tecido");
                hips.position += Vector3.down * 0.35f;   // agachada
                skirt.Solve(1f);
                Assert.That(hems.Min(h => h.position.y), Is.GreaterThan(0f), "a barra nao entra no chao");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
