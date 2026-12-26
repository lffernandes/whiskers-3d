using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.Tests
{
    // Canteiros dos gatos: plantar, regar, dormir, colher e gravar, sem perder nem duplicar nada.
    public class GardenTest
    {
        GameObject go; Garden garden; Inventory inv;
        [SetUp] public void SetUp() { go = new GameObject("horta-teste"); garden = New(go); inv = go.AddComponent<Inventory>(); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(go);

        static Garden New(GameObject root)
        {
            var g = root.AddComponent<Garden>();
            g.beds = new[] { "praca", "casa" }.Select(id =>
            {
                var b = new GameObject(id).AddComponent<GardenBed>(); b.transform.SetParent(root.transform); b.id = id; b.place = id;
                b.spots = Enumerable.Range(0, 3).Select(i => { var s = new GameObject("vaga").AddComponent<PlantSpot>(); s.transform.SetParent(b.transform); s.owner = b; return s; }).ToArray();
                return b;
            }).ToArray();
            return g;
        }
        static Crop C(string id) => CropBook.Get(id);

        [Test]
        public void DormirPassaUmPeriodoESoANoiteViraODia()
        {
            var go = new GameObject("Relogio");
            try
            {
                var t = go.AddComponent<GameTime>();
                Assert.AreEqual(("Descansar", "Dormir", "Dormir"), (Home.Verb(GameTime.Period.Manha), Home.Verb(GameTime.Period.Tarde), Home.Verb(GameTime.Period.Noite)));
                Assert.IsFalse(t.Sleep()); Assert.AreEqual((1, GameTime.Period.Tarde), (t.Day, t.Current));
                Assert.IsFalse(t.Sleep()); Assert.AreEqual((1, GameTime.Period.Noite), (t.Day, t.Current));
                Assert.IsTrue(t.Sleep()); Assert.AreEqual((2, GameTime.Period.Manha), (t.Day, t.Current));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void TabelaTemQuatroEspeciesComItensEEtapas()
        {
            CollectionAssert.AreEquivalent(new[] { "trigo", "aveia", "milho", "catnip" }, CropBook.Now.crops.Select(c => c.id));
            foreach (var c in CropBook.Now.crops)
            {
                Assert.IsTrue(Items.Get(c.seed).seed && Items.Get(c.seed).price > 0, c.id);
                Assert.IsTrue(Items.Get(c.product).food && !Items.Get(c.product).seed && Items.Get(c.product).price == 0, c.id);
                Assert.AreEqual(4, c.stages.Count(s => s != null), c.id);
                foreach (var i in new[] { Items.Get(c.seed), Items.Get(c.product) }) Assert.IsNotNull(Resources.Load<Texture2D>("Icons/" + i.icon), i.icon);
                Assert.IsNotNull(Resources.Load<GameObject>("Props/" + Items.Get(c.product).prop), c.product);
            }
        }

        [TestCase("trigo")] [TestCase("aveia")] [TestCase("milho")] [TestCase("catnip")]
        public void AmadureceNoPrazoEPassaPelasQuatroEtapas(string id)
        {
            var c = C(id); var p = new Plot(); var seen = new System.Collections.Generic.List<int>();
            Assert.IsTrue(p.Sow(c));
            for (int n = 0; n < c.nights; n++)
            {
                Assert.IsFalse(p.Ripe(c), "antes do prazo");
                seen.Add(p.Stage(c)); Assert.IsTrue(p.Water(c)); seen.Add(p.Stage(c));
                Assert.IsTrue(p.Night(c));
            }
            Assert.IsTrue(p.Ripe(c)); seen.Add(p.Stage(c));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, seen.Distinct()); CollectionAssert.IsOrdered(seen);
            Assert.IsFalse(p.Night(c)); Assert.IsFalse(p.Water(c), "pronta nao pede agua");
        }

        [Test] public void SemRegaEsperaERegarDeNovoNaoAdianta()
        {
            var c = C("milho"); var p = new Plot(); p.Sow(c);
            Assert.IsFalse(p.Sow(C("trigo")), "vaga ocupada"); Assert.AreEqual("milho", p.crop);
            for (int i = 0; i < 5; i++) Assert.IsFalse(p.Night(c));
            Assert.AreEqual((0, true, false), (p.grown, p.thirsty, p.Empty), "parou, com sede e viva");
            Assert.IsTrue(p.Water(c)); for (int i = 0; i < 5; i++) Assert.IsFalse(p.Water(c));
            Assert.IsTrue(p.Night(c)); Assert.AreEqual((1, false, false), (p.grown, p.thirsty, p.watered));
        }

        [Test] public void UmaNoitePorDiaECanteirosIndependentes()
        {
            var a = garden.beds[0].spots[0]; var b = garden.beds[1].spots[0];
            a.Plot.Sow(C("trigo")); b.Plot.Sow(C("catnip")); a.Plot.Water(C("trigo"));
            Assert.IsTrue(garden.Night(2)); Assert.IsFalse(garden.Night(2), "a mesma noite nao conta duas vezes");
            Assert.AreEqual((1, 0), (a.Plot.grown, b.Plot.grown)); Assert.IsTrue(b.Plot.thirsty);
            StringAssert.Contains("sem água", garden.Morning);
            a.Plot.Water(C("trigo")); Assert.IsTrue(garden.Night(4), "um dia passou no barco: conta uma noite so"); Assert.AreEqual(2, a.Plot.grown);
            StringAssert.Contains("praca", garden.Morning);
        }

        [Test] public void ColheUmaVezSoEAVagaVolta()
        {
            var s = garden.beds[0].spots[1]; var c = C("aveia");
            s.Plot.Sow(c); Assert.IsFalse(s.Harvest(inv), "verde nao se colhe"); Assert.AreEqual(0, inv.Owned(c.product));
            s.Plot.grown = c.nights;
            Assert.IsTrue(s.Harvest(inv)); Assert.IsFalse(s.Harvest(inv));
            Assert.AreEqual(c.yield, inv.Owned(c.product)); Assert.IsTrue(s.Plot.Empty); Assert.IsTrue(s.Plot.Sow(C("trigo")));
        }

        [Test] public void GravaELeCadaVagaESaidaNaoMexeNelas()
        {
            Plot p = garden.beds[0].spots[2].Plot, q = garden.beds[1].spots[0].Plot;
            p.Sow(C("catnip")); p.grown = 3; p.Water(C("catnip")); q.Sow(C("trigo")); garden.Night(7);
            var d = new SaveData(); garden.Write(d); d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            var away = new SaveData(); SaveGame.Stamp(away, Worlds.City, Worlds.City, d);   // fora da ilha nao ha canteiros na cena
            away = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(away));
            var other = new GameObject("outra");
            try
            {
                var g = New(other); g.Read(away);
                Assert.AreEqual(("catnip", 4, false), (g.beds[0].spots[2].Plot.crop, g.beds[0].spots[2].Plot.grown, g.beds[0].spots[2].Plot.watered));
                Assert.AreEqual(("trigo", 0, true), (g.beds[1].spots[0].Plot.crop, g.beds[1].spots[0].Plot.grown, g.beds[1].spots[0].Plot.thirsty));
                Assert.IsTrue(g.beds[0].spots[0].Plot.Empty); Assert.IsFalse(g.Night(7), "recarregar nao repete a noite"); Assert.IsTrue(g.Night(8));
                g.Read(JsonUtility.FromJson<SaveData>("{\"version\":1,\"day\":3}")); Assert.IsTrue(g.beds[0].spots[2].Plot.Empty, "save de antes dos canteiros abre vazio");
            }
            finally { Object.DestroyImmediate(other); }
        }

        [Test] public void IlhaTemCanteirosNaPracaENaCasa()
        {
            var s = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Greybox_Rua.unity");
            try
            {
                var g = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Garden>(true)).Single();
                Assert.AreEqual((2, 2), (g.beds.Count(b => b.place == "praça"), g.beds.Count(b => b.place == "casa")));
                Assert.AreEqual(4, g.beds.Select(b => b.id).Distinct().Count());
                foreach (var b in g.beds) { Assert.AreEqual(3, b.spots.Length, b.id); Assert.IsNotNull(b.can, b.id); Assert.IsTrue(b.spots.All(v => v.soil != null && v.owner == b), b.id); }
            }
            finally { EditorSceneManager.ClosePreviewScene(s); }
        }
    }
}
