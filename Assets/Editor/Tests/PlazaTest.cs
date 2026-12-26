using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.Tests
{
    // Praca dos Gatos: abrigo, comida, porcoes do canteiro, calendario da feira e adocao, sem perder nem duplicar ninguem.
    public class PlazaTest
    {
        readonly List<GameObject> made = new();
        [TearDown] public void TearDown() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); }
        T New<T>(string name) where T : Component { var g = new GameObject(name); made.Add(g); return g.AddComponent<T>(); }

        Plaza Praca(int houses)
        {
            var p = New<Plaza>("praca");
            p.shelters = Enumerable.Range(1, houses).Select(i => { var s = New<Shelter>("abrigo"); s.id = "abrigo_" + i; return s; }).ToArray();
            var b = New<FoodBowl>("pote"); b.id = "pote"; p.bowls = new[] { b };
            return p;
        }

        [Test] public void CadaGatoUmAbrigoECheioNaoQuebra()
        {
            var p = Praca(2); var a = New<StreetCat>("a"); var b = New<StreetCat>("b"); var c = New<StreetCat>("c");
            Assert.AreEqual("abrigo_2", p.House(a, "abrigo_2").id, "o pedido, se livre");
            Assert.AreEqual("abrigo_2", p.House(a, "abrigo_1").id, "quem ja tem fica no seu");
            Assert.AreEqual("abrigo_1", p.House(b, "abrigo_2").id, "ocupado: o primeiro vago");
            Assert.IsNull(p.House(c), "cheio: sem casa, e sem erro"); Assert.AreEqual(2, p.Housed);
            p.Vacate(a); Assert.AreEqual("abrigo_2", p.House(c).id); Assert.IsNull(p.Of(a));
        }

        [Test] public void UmGatoPorPonto()
        {
            var p = Praca(1); var a = New<StreetCat>("a"); var b = New<StreetCat>("b"); var bowl = p.bowls[0];
            Assert.IsTrue(p.Take(bowl, a)); Assert.IsTrue(p.Take(bowl, a)); Assert.IsFalse(p.Take(bowl, b)); Assert.IsNull(p.Any(p.bowls));
            p.Leave(a); Assert.IsTrue(p.Take(bowl, b));
            Object.DestroyImmediate(b.gameObject); Assert.IsFalse(p.Taken(bowl), "quem sumiu nao segura o ponto");
        }

        [Test] public void PoteDaUmaPorcaoPorVezEGrava()
        {
            var p = Praca(1); var b = p.bowls[0]; var food = Items.Get("racao");
            Assert.IsFalse(b.Eat(), "vazio"); Assert.IsFalse(b.Fill(Items.Get("caixa")), "so comida");
            Assert.IsTrue(b.Fill(food)); Assert.IsFalse(b.Fill(food), "nao empilha"); Assert.IsTrue(b.Eat());
            var d = new SaveData(); p.Write(d); d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            var q = Praca(1); q.Read(d);
            Assert.AreEqual((1, "racao"), (q.bowls[0].Left, q.bowls[0].Food.id));
            Assert.IsTrue(q.bowls[0].Eat()); Assert.IsFalse(q.bowls[0].Eat()); Assert.IsTrue(q.bowls[0].Empty);
            q.Read(new SaveData()); Assert.IsTrue(q.bowls[0].Empty, "save antigo: pote vazio");
        }

        [Test] public void PlantaTemPorcoesENaoSeColheComida()
        {
            foreach (var c in CropBook.Now.crops)
            {
                var p = new Plot(); p.Sow(c); Assert.IsFalse(p.Bite(c), "crescendo nao se come");
                while (!p.Grown(c)) { p.Water(c); p.Night(c); }
                for (int i = 0; i < c.bites; i++) { Assert.IsTrue(p.Ripe(c)); Assert.IsTrue(p.Bite(c)); }
                Assert.IsFalse(p.Bite(c)); Assert.IsFalse(p.Ripe(c)); Assert.IsTrue(p.Spent(c)); Assert.IsFalse(p.Night(c)); Assert.IsFalse(p.Water(c));
                Assert.IsTrue(p.Sow(c), "replantar"); Assert.AreEqual((0, 0), (p.eaten, p.grown));
            }
        }

        [Test] public void FeiraTodoSabadoANoite()
        {
            for (int day = 1; day <= 21; day++)
            {
                bool sat = GameTime.WeekDay(day).ToLower().StartsWith("s\u00e1b");
                Assert.AreEqual(sat, Fair.On(day), $"dia {day}"); Assert.IsTrue(Fair.On(day + Fair.DaysTo(day)));
                foreach (GameTime.Period p in System.Enum.GetValues(typeof(GameTime.Period)))
                {
                    Assert.AreEqual(sat && p == GameTime.Period.Noite, Fair.OpenAt(day, p));
                    Assert.AreEqual(sat && p != GameTime.Period.Noite, Fair.AheadAt(day, p));
                }
            }
        }

        [Test] public void SoOGatoCertoNaHoraCerta()
        {
            Assert.AreEqual(Adopter.Match.Pode, Adopter.For("x", true, "x", true, false, true, false));
            Assert.AreEqual(Adopter.Match.SemFeira, Adopter.For("x", false, "x", true, false, true, false));
            Assert.AreEqual(Adopter.Match.OutroGato, Adopter.For("x", true, "y", true, false, true, false));
            Assert.AreEqual(Adopter.Match.OutroGato, Adopter.For("", true, "", true, false, true, false), "sem pedido nao adota ninguem");
            Assert.AreEqual(Adopter.Match.Longe, Adopter.For("x", true, "x", false, false, true, false), "ainda na rua");
            Assert.AreEqual(Adopter.Match.Longe, Adopter.For("x", true, "x", true, true, true, false), "ja adotado");
            Assert.AreEqual(Adopter.Match.Longe, Adopter.For("x", true, "x", true, false, true, true), "na caixa");
            Assert.AreEqual(Adopter.Match.Cuidar, Adopter.For("x", true, "x", true, false, false, false));
            Assert.IsNull(Shelter.Refuse("Mel", null)); StringAssert.Contains("Cida", Shelter.Refuse("Mel", "Cida"));
        }

        [Test] public void AcolhidoEAdotadoSobrevivemAoSave()
        {
            StreetCat Cat() { var c = New<StreetCat>("gato"); c.id = "g1"; c.catName = "G"; return c; }
            var a = Cat(); a.resident = true; a.sick = true;
            var d = new SaveData(); a.Write(d); d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            Assert.AreEqual(1, d.cats.Count); Assert.IsTrue(d.cats[0].resident);
            var b = Cat(); b.Read(d); Assert.IsTrue(b.resident); Assert.IsTrue(b.sick, "o cuidado que falta continua faltando");

            // confirmou e o jogo fechou no meio da cena: ja vale
            b.sick = false; b.PromiseAdoption("Tutora"); d = new SaveData(); b.Write(d); d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            Assert.AreEqual((StreetCat.State.Adopted, "Tutora", false), (d.cats[0].state, d.cats[0].tutor, d.cats[0].resident));
            var e = Cat(); e.Read(d);
            Assert.IsTrue(e.Gone); Assert.AreEqual("Tutora", e.AdoptedBy); Assert.IsFalse(e.gameObject.activeSelf, "nao volta pra rua nem pra praca");
        }

        [Test] public void EstadosAntigosDoSaveNaoMudamDeNumero() =>
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, new[] { StreetCat.State.Idle, StreetCat.State.Alert, StreetCat.State.Captured, StreetCat.State.Delivered, StreetCat.State.Sheltered, StreetCat.State.Adopted }.Select(s => (int)s));

        [Test] public void CaminhoNaoCruzaFonteNemCanteiro()
        {
            var c = new Vector3(3f, 0f, -2f);
            Vector3 P(float yaw, float r) => c + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * r;
            bool Bed(Vector3 p) => new[] { 67.5f, 157.5f, 247.5f, 337.5f }.Any(a => { var q = Quaternion.Euler(0f, -a, 0f) * (p - c); return Mathf.Abs(q.x) < 1f && Mathf.Abs(q.z - 2.88f) < 0.36f; });
            var stops = Enumerable.Range(0, 24).SelectMany(i => new[] { 2.2f, 2.6f, 3.74f, 5.1f }.Select(r => P(i * 15f, r))).Where(p => !Bed(p)).ToList();
            foreach (var from in stops) foreach (var to in stops)
            {
                var a = from;
                foreach (var w in Plaza.Route(c, 2.1f, from, to).Append(to))
                {
                    for (int s = 0; s <= 20; s++) { var p = Vector3.Lerp(a, w, s / 20f); Assert.IsFalse(Bed(p), $"canteiro: {from - c} -> {to - c} em {p - c}"); Assert.Greater((p - c).magnitude, 1.7f, $"fonte: {from - c} -> {to - c}"); }
                    a = w;
                }
            }
        }

        [Test] public void PracaNaCena()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Greybox_Rua.unity", OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects(); IEnumerable<T> Find<T>() => all.SelectMany(g => g.GetComponentsInChildren<T>(true));
                var p = Find<Plaza>().Single();
                Assert.AreEqual((4, 2, 2, 2), (p.shelters.Length, p.bowls.Length, p.sips.Length, p.naps.Length));
                CollectionAssert.AllItemsAreUnique(p.shelters.Select(s => s.id)); CollectionAssert.AllItemsAreUnique(p.bowls.Select(b => b.id));
                foreach (var s in p.shelters) { Assert.IsNotNull(s.bed); Assert.IsNotNull(s.door); Assert.IsNotNull(s.tied); Assert.IsFalse(s.tied.activeSelf); }
                Assert.IsFalse(Find<Fair>().Single().stage.activeSelf, "a mesa so aparece na feira"); Assert.AreEqual(1, Find<PlazaBoard>().Count());
                Assert.AreEqual(3, Find<HouseCat>().Count(h => h.plaza == p), "Bolacha, Pipoca e Tigrinho usam a praca");
                foreach (var a in Find<Adopter>()) Assert.IsTrue(Find<StreetCat>().Any(c => c.id == a.catId), a.tutorName);
                Assert.IsTrue(Find<StreetCat>().All(c => !string.IsNullOrEmpty(c.id))); CollectionAssert.AllItemsAreUnique(Find<StreetCat>().Select(c => c.id));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
