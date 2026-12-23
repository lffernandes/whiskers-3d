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
        CatPartner cat;

        [SetUp] public void SetUp()
        {
            go = new GameObject("izzy-teste");
            inv = go.AddComponent<Inventory>();
            cat = new GameObject("gato-teste").AddComponent<StreetCat>().GetComponent<CatPartner>();
        }

        [TearDown] public void TearDown() { Object.DestroyImmediate(go); Object.DestroyImmediate(cat.gameObject); }

        [Test] public void CaixaDoComecoQuebraNoTerceiroUso()
        {
            Assert.AreEqual(1, inv.Count("caixa"));
            for (int i = 0; i < 3; i++) { Assert.IsTrue(inv.BoxIn(cat)); inv.BoxOut(); }
            Assert.AreEqual(0, inv.Count("caixa"), "caixa com 0 usos quebra quando o gato sai");
            Assert.IsFalse(inv.BoxIn(cat), "sem caixa nao leva gato");
        }

        [Test] public void CompraCobraUmaVezEFerramentaNaoDuplica()
        {
            var caixa = Items.Get("caixa");
            inv.Money = caixa.price * 2;
            Assert.IsFalse(inv.Buy(caixa), "ja tem caixa: ferramenta e uma por vez");
            Assert.AreEqual(caixa.price * 2, inv.Money);

            for (int i = 0; i < 3; i++) { inv.BoxIn(cat); inv.BoxOut(); }   // quebra a do comeco
            Assert.IsTrue(inv.Buy(caixa));
            Assert.AreEqual(caixa.price, inv.Money, "cobrou exatamente uma vez");
            Assert.AreEqual(caixa.uses, inv.UsesLeft("caixa"), "caixa nova vem com vida cheia");
        }

        [Test] public void ItemEmUsoGastaOuVoltaUmaVezSo()
        {
            inv.Add("sache", 2 - inv.Owned("sache"));
            Assert.IsTrue(inv.Reserve("sache")); Assert.IsTrue(inv.Reserve("sache"));
            Assert.IsFalse(inv.Reserve("sache"), "dois gatos nao dividem a mesma unidade");
            Assert.AreEqual(0, inv.Count("sache")); Assert.AreEqual(2, inv.Owned("sache"));
            inv.Unreserve("sache");
            Assert.IsTrue(inv.Consume("sache"));
            Assert.IsFalse(inv.Consume("sache"), "o mesmo uso nao gasta duas vezes");
            inv.Unreserve("sache");
            Assert.AreEqual(1, inv.Count("sache")); Assert.AreEqual(1, inv.Owned("sache"));
        }

        [Test] public void CuraSoServeAteONivelDela()
        {
            inv.Add("curativo");
            Assert.IsNull(Interactions.CureFor(Injury.Nenhum, inv));
            Assert.AreEqual("curativo", Interactions.CureFor(Injury.Leve, inv).id);
            Assert.IsNull(Interactions.CureFor(Injury.Medio, inv), "cura leve nao trata ferimento medio");
            inv.Add("cura_media");
            Assert.AreEqual("cura_media", Interactions.CureFor(Injury.Medio, inv).id);
            Assert.AreEqual("curativo", Interactions.CureFor(Injury.Leve, inv).id, "gasta a mais fraca que resolve");
        }

        [Test] public void CaixaComGatoNaoSaiDasCostasNemLevaDois()
        {
            Assert.IsTrue(inv.BoxIn(cat));
            cat.EnterBox();
            Assert.AreEqual(cat, CatPartner.InCarrier);
            Assert.IsFalse(inv.EquipBox(false));
            Assert.IsFalse(inv.BoxIn(cat));
            cat.ExitBox();
            Assert.IsNull(CatPartner.InCarrier);
            Assert.IsTrue(inv.EquipBox(false));
        }

        [Test] public void SemDinheiroNaoCompra()
        {
            inv.Money = 0;
            Assert.IsFalse(inv.Buy(Items.Get("racao")));
            Assert.AreEqual(2, inv.Count("racao"));
        }
    }
}
