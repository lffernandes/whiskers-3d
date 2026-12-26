using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // Gravar -> JSON -> ler devolve o mesmo estado em componentes novos.
    public class SaveGameTest
    {
        GameObject a, b;
        [SetUp] public void SetUp() { a = New(); b = New(); }
        [TearDown] public void TearDown() { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }

        static GameObject New()
        {
            var go = new GameObject("save-teste");
            go.AddComponent<Inventory>();
            // em outro objeto: junto do Inventory ele tentaria mostrar aviso sem ter tela
            var phone = new GameObject("celular");
            phone.transform.SetParent(go.transform);
            phone.AddComponent<Whiskbook>();
            go.AddComponent<StreetCat>().catName = "Mel";
            return go;
        }

        [Test] public void IdaEVolta()
        {
            var inv = a.GetComponent<Inventory>();
            inv.Money = 7;
            inv.Take("racao", 2);
            inv.Add("sache", 3);
            Assert.IsTrue(inv.BoxIn(a.GetComponent<CatPartner>()));
            var book = a.GetComponentInChildren<Whiskbook>();
            book.Find("Mel").state = Whiskbook.RequestState.Recognized;
            book.Feed.Add(new Whiskbook.Post { author = "Izzy", text = "coração" });
            var cat = a.GetComponent<StreetCat>();
            cat.sick = true;
            cat.injury = Injury.Medio;
            Assert.IsTrue(inv.EquipBox(false));
            Assert.IsTrue(inv.Reserve("sache"));   // brinquedo ou comida em uso na hora de salvar
            cat.transform.position = new Vector3(1f, 2f, 3f);

            var d = new SaveData();
            inv.Write(d); book.Write(d); cat.Write(d);
            d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            var inv2 = b.GetComponent<Inventory>(); var book2 = b.GetComponentInChildren<Whiskbook>(); var cat2 = b.GetComponent<StreetCat>();
            inv2.Read(d); book2.Read(d); cat2.Read(d);

            Assert.AreEqual(7, inv2.Money);
            Assert.AreEqual(0, inv2.Count("racao"), "item gasto nao volta");
            Assert.AreEqual(3, inv2.Count("sache"));
            Assert.AreEqual(2, inv2.UsesLeft("caixa"));
            Assert.AreEqual(Whiskbook.RequestState.Recognized, book2.Find("Mel").state);
            Assert.AreEqual("coração", book2.Feed[^1].text);
            Assert.IsTrue(cat2.sick);
            Assert.AreEqual(Injury.Medio, cat2.injury);
            Assert.IsFalse(inv2.BoxEquipped, "caixa guardada continua guardada");
            Assert.AreEqual(3, inv2.Count("sache"), "o que estava em uso volta pra mochila");
            Assert.AreEqual(new Vector3(1f, 2f, 3f), cat2.transform.position);
        }

        [Test] public void SaveAntigoContinuaValendo()
        {
            // como era gravado antes dos niveis de ferimento e da caixa equipavel
            var d = JsonUtility.FromJson<SaveData>("{\"version\":1,\"items\":[{\"id\":\"caixa\",\"n\":1}],\"cats\":[{\"name\":\"Mel\",\"state\":0,\"trust\":12.0,\"hurt\":true}]}");
            b.GetComponent<Inventory>().Read(d);
            b.GetComponent<StreetCat>().Read(d);
            Assert.AreEqual(Injury.Leve, b.GetComponent<StreetCat>().injury);
            Assert.IsTrue(b.GetComponent<Inventory>().BoxEquipped);
        }

        [Test] public void SoEncerrarASaidaGastaOPeriodo()
        {
            const string ilha = SaveGame.Game, mata = "Floresta";
            var home = new SaveData { boxedHouseCat = "Theo" };
            home.cats.Add(new SaveData.Cat { id = "mel", name = "Mel", trust = 40f });
            home.decor.Add(new SaveData.Look { id = "sofa", option = "azul" });
            SaveData Go(string from, string to, GameTime.Period p = GameTime.Period.Manha)
            {
                var d = new SaveData { day = 3, period = p, money = 9 };
                SaveGame.Stamp(d, from, to, home);
                return d;
            }
            foreach (var (from, to) in new[] { (ilha, ilha), (ilha, mata), (mata, mata), (mata, Worlds.City), (Worlds.City, mata) })
            {
                var d = Go(from, to);
                Assert.AreEqual((3, GameTime.Period.Manha, false), (d.day, d.period, d.returned), $"{from} -> {to}");
                Assert.AreEqual(to == ilha, string.IsNullOrEmpty(d.outing), "saida ativa so fora da ilha");
            }
            var back = Go(mata, ilha);
            Assert.AreEqual((3, GameTime.Period.Tarde, true), (back.day, back.period, back.returned));
            Assert.IsTrue(string.IsNullOrEmpty(back.outing));
            Assert.AreEqual(9, back.money, "o que mudou na floresta vale");
            Assert.AreEqual(("Theo", "mel", "azul"), (back.boxedHouseCat, back.cats[0].id, back.decor[0].option), "a casa e os gatos seguem como estavam");
            Assert.AreEqual((3, GameTime.Period.Noite), (Go(mata, ilha, GameTime.Period.Tarde).day, Go(mata, ilha, GameTime.Period.Tarde).period));
        }

        [Test] public void GatoViajaNaCaixaESoNela()
        {
            var cat = b.GetComponent<StreetCat>(); cat.id = "mel"; cat.visitor = true;
            SaveData Saved(StreetCat.State state)
            {
                var d = new SaveData();
                d.cats.Add(new SaveData.Cat { id = "mel", name = "Mel", state = state, trust = 80f, pos = Vector3.one * 5f });
                return d;
            }
            cat.Read(Saved(StreetCat.State.Alert));
            Assert.IsFalse(b.activeSelf, "ficou na ilha");
            b.SetActive(true);
            cat.Read(Saved(StreetCat.State.Captured));
            Assert.IsTrue(b.activeSelf);
            Assert.AreSame(cat, StreetCat.Carried());
            var again = new SaveData(); cat.Write(again);
            Assert.AreEqual((StreetCat.State.Captured, Vector3.one * 5f), (again.cats[0].state, again.cats[0].pos), "solto fora, volta pro canto dele na ilha");
            SaveGame.Stamp(again, Worlds.City, SaveGame.Game, Saved(StreetCat.State.Alert));
            Assert.AreEqual(1, again.cats.Count, "sem gato repetido");
        }

        [Test] public void GatosDeMesmoNomeNaoSeMisturam()
        {
            var d = new SaveData();
            d.cats.Add(new SaveData.Cat { id = "outra", name = "Mel", trust = 90f });
            d.cats.Add(new SaveData.Cat { id = "mel", name = "Mel", trust = 12f });
            var cat = b.GetComponent<StreetCat>(); cat.id = "mel";
            cat.Read(d);
            Assert.AreEqual(12f, cat.Trust);
        }

        [Test] public void GatoEntregueNaoVoltaPraRua()
        {
            var d = new SaveData();
            d.cats.Add(new SaveData.Cat { name = "Mel", state = StreetCat.State.Delivered });
            b.GetComponent<StreetCat>().Read(d);
            Assert.IsFalse(b.activeSelf);
        }
    }
}
