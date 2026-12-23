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

        [Test] public void GatoEntregueNaoVoltaPraRua()
        {
            var d = new SaveData();
            d.cats.Add(new SaveData.Cat { name = "Mel", state = StreetCat.State.Delivered });
            b.GetComponent<StreetCat>().Read(d);
            Assert.IsFalse(b.activeSelf);
        }
    }
}
