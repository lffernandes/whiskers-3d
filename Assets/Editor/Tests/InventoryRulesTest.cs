using NUnit.Framework;
using UnityEngine;

namespace Whiskers.Tests
{
    // Regras de dinheiro e caixa de transporte (auditoria item 6): compra, desgaste por uso e caixa que quebra.
    // Roda em Window > General > Test Runner > EditMode, ou `unity command tests.run` com o editor aberto.
    public class InventoryRulesTest
    {
        GameObject go;
        Inventory inv;
        StreetCat cat;

        [SetUp] public void SetUp()
        {
            go = new GameObject("izzy-teste");
            inv = go.AddComponent<Inventory>();
            cat = new GameObject("gato-teste").AddComponent<StreetCat>();
            cat.catName = "Teste";
        }

        [TearDown] public void TearDown() { Object.DestroyImmediate(go); Object.DestroyImmediate(cat.gameObject); }

        [Test] public void CaixaDoComecoQuebraNoTerceiroUso()
        {
            Assert.AreEqual(1, inv.Count("caixa"));
            for (int i = 0; i < 3; i++) { Assert.IsTrue(inv.BoxIn(cat)); inv.BoxOut(cat); }
            Assert.AreEqual(0, inv.Count("caixa"), "caixa com 0 usos quebra quando o gato sai");
            Assert.IsFalse(inv.BoxIn(cat), "sem caixa nao leva gato");
        }

        [Test] public void CompraCobraUmaVezEFerramentaNaoDuplica()
        {
            var caixa = Items.Get("caixa");
            inv.Money = caixa.price * 2;
            Assert.IsFalse(inv.Buy(caixa), "ja tem caixa: ferramenta e uma por vez");
            Assert.AreEqual(caixa.price * 2, inv.Money);

            for (int i = 0; i < 3; i++) { inv.BoxIn(cat); inv.BoxOut(cat); }   // quebra a do comeco
            Assert.IsTrue(inv.Buy(caixa));
            Assert.AreEqual(caixa.price, inv.Money, "cobrou exatamente uma vez");
            Assert.AreEqual(caixa.uses, inv.UsesLeft("caixa"), "caixa nova vem com vida cheia");
        }

        [Test] public void SemDinheiroNaoCompra()
        {
            inv.Money = 0;
            Assert.IsFalse(inv.Buy(Items.Get("racao")));
            Assert.AreEqual(2, inv.Count("racao"));
        }
    }
}
