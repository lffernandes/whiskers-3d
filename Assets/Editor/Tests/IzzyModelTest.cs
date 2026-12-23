using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whiskers.EditorTools;

namespace Whiskers.Tests
{
    // O que o rosto, as maos e as passadas da Izzy esperam do modelo. Quebrou aqui = o gerador (Art/izzy_v4_build.py) mudou o contrato.
    public class IzzyModelTest
    {
        GameObject go; Animator anim;
        [SetUp] public void Up() { go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(IzzyAnimSetup.ModelPath)); anim = go.GetComponentInChildren<Animator>(); }
        [TearDown] public void Down() => Object.DestroyImmediate(go);

        [Test]
        public void LodsTemOMesmoRostoTamanhoERig()
        {
            var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(s => s.name).ToArray();
            Assert.AreEqual(3, skins.Length);
            string[] Keys(Mesh m) => Enumerable.Range(0, m.blendShapeCount).Select(m.GetBlendShapeName).Select(n => n.Split('.').Last()).ToArray();
            foreach (var s in skins)
            {
                Assert.AreEqual(17, s.sharedMesh.blendShapeCount);
                CollectionAssert.AreEqual(Keys(skins[0].sharedMesh), Keys(s.sharedMesh));
                CollectionAssert.AreEqual(skins[0].bones.Select(b => b.name), s.bones.Select(b => b.name));
                Assert.That((s.sharedMesh.bounds.size - skins[0].sharedMesh.bounds.size).magnitude, Is.LessThan(0.04f), s.name);
                Assert.That(s.sharedMesh.GetBonesPerVertex().Max(), Is.LessThanOrEqualTo(4));
            }
            Assert.That(skins[1].sharedMesh.triangles.Length, Is.LessThan(skins[0].sharedMesh.triangles.Length * 0.75f));
            Assert.That(skins[2].sharedMesh.triangles.Length, Is.LessThan(skins[1].sharedMesh.triangles.Length * 0.6f));
        }

        // A caixa de transporte entra no lugar da mochila de couro: ela precisa de osso so dela (com o chaveiro) pra sumir.
        [Test]
        public void MochilaTemOssoProprio()
        {
            var bag = go.GetComponentsInChildren<Transform>().Single(t => t.name == "Mochila");
            Assert.AreEqual(anim.GetBoneTransform(HumanBodyBones.Chest), bag.parent);
            Assert.IsNotNull(bag.Find("Hair_lanterna_1"));
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int bone = System.Array.IndexOf(s.bones, bag);
                Assert.That(s.sharedMesh.GetAllBoneWeights().Count(w => w.boneIndex == bone && w.weight > 0.99f), Is.GreaterThan(100), s.name);
            }
        }

        [Test]
        public void MaoFechaNaPalmaEAbre([Values(true, false)] bool left)
        {
            var hand = new HandPoses(anim, left);
            Assert.IsTrue(hand.Ready);
            var tips = new[] { HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleDistal, HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleDistal }
                .Select(b => anim.GetBoneTransform(left ? b : b + (HumanBodyBones.RightIndexDistal - HumanBodyBones.LeftIndexDistal))).ToArray();
            float[] Out(Grip g) { hand.Pose(g); hand.Apply(10f); return tips.Select(t => Vector3.Dot(t.position - hand.Hand.position, hand.Fingers)).ToArray(); }
            var open = Out(Grip.Aberta); var shut = Out(Grip.Agarrar); var point = Out(Grip.Apontar);
            for (int i = 0; i < 4; i++) Assert.That(shut[i], Is.LessThan(open[i] - 0.02f), $"dedo {i} nao fechou");
            Assert.That(point[0], Is.GreaterThan(open[0] - 0.01f), "indicador estica ao apontar");
            Assert.That(point[1], Is.LessThan(open[1] - 0.02f));
        }

        [TestCase("Passear", 1.4f)]
        [TestCase("Andar", 3f)]
        [TestCase("Correr", 5.5f)]
        [TestCase("AndarAgachada", 1.4f)]
        public void PeDeApoioAndaNaVelocidadeDoJogo(string name, float speed)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/Art/Izzy/Acoes/{name}.anim");
            var toe = anim.GetBoneTransform(HumanBodyBones.LeftToes);
            float rest = toe.position.y, dt = clip.length / 120f;
            var v = new System.Collections.Generic.List<float>();
            var last = Vector3.zero;
            for (int i = 0; i <= 120; i++)
            {
                clip.SampleAnimation(anim.gameObject, Mathf.Min(i * dt, clip.length - 0.0001f));
                var p = toe.position;
                Assert.That(p.y, Is.GreaterThan(rest - 0.012f), "pe dentro do chao");
                if (i > 0 && p.y < rest + 0.004f && last.y < rest + 0.004f) v.Add(Mathf.Abs(p.z - last.z) / dt);
                last = p;
            }
            Assert.That(v.Count, Is.GreaterThan(15), "quase nao encosta no chao");
            v.Sort();
            Assert.That(v[v.Count / 2], Is.EqualTo(speed).Within(speed * 0.08f));
        }

        // Agachada as pernas ficam embaixo do corpo: quadril baixo, joelho dobrado, pe perto do quadril (ja foi 69 cm na frente).
        [TestCase("ParadaAgachada", 0.30f)]
        [TestCase("AndarAgachada", 0.42f)]
        public void AgachadaFicaEmCimaDosPes(string name, float reach)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/Art/Izzy/Acoes/{name}.anim");
            Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            for (int i = 0; i < 40; i++)
            {
                clip.SampleAnimation(anim.gameObject, clip.length * i / 40f);
                var hips = B(HumanBodyBones.Hips).position;
                Assert.That(hips.y, Is.InRange(0.33f, 0.44f), "altura do quadril");
                for (int f = 0; f < 2; f++)
                {
                    Vector3 up = B(HumanBodyBones.LeftUpperLeg + f).position, knee = B(HumanBodyBones.LeftLowerLeg + f).position, foot = B(HumanBodyBones.LeftFoot + f).position;
                    Assert.That(Mathf.Abs(B(HumanBodyBones.LeftToes + f).position.z - hips.z), Is.LessThan(reach), $"perna {f} esticada no quadro {i}");
                    Assert.That(Vector3.Angle(knee - up, foot - knee), Is.GreaterThan(70f), $"joelho {f} reto no quadro {i}");
                }
            }
        }
    }
}
