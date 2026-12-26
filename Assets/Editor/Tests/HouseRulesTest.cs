using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.Tests
{
    // Casa da Izzy: bau, canto dos gatos, niveis de sujeira, viagem e personalizacao.
    public class HouseRulesTest
    {
        GameObject go;
        Inventory inv;
        [SetUp] public void SetUp() { go = new GameObject("izzy-teste"); inv = go.AddComponent<Inventory>(); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(go);

        static T Json<T>(T d) => JsonUtility.FromJson<T>(JsonUtility.ToJson(d));

        [Test] public void BauNaoDuplicaNemPerde()
        {
            inv.Add("sache", 5);
            Assert.IsNull(inv.Store("sache", 3));
            Assert.AreEqual((2, 3), (inv.Owned("sache"), inv.Stored("sache")));
            Assert.IsNotNull(inv.Store("sache", 3), "nao guarda mais do que tem");
            Assert.IsNotNull(inv.Retrieve("sache", 4), "nao tira mais do que guardou");
            Assert.AreEqual((2, 3), (inv.Owned("sache"), inv.Stored("sache")), "recusa nao mexe em nada");
            Assert.IsNull(inv.Retrieve("sache", 3));
            Assert.AreEqual((5, 0), (inv.Owned("sache"), inv.Stored("sache")));
            Assert.IsNotNull(inv.Store("sache", 0)); Assert.IsNotNull(inv.Retrieve("sache", -1)); Assert.IsNotNull(inv.Store("nao_existe"));
        }

        [Test] public void BauRecusaItemChaveEItemEmUso()
        {
            inv.Add("lanterna"); Assert.IsNotNull(inv.Store("lanterna"));
            Assert.AreEqual(1, inv.Owned("lanterna"));
            inv.Add("bolinha"); Assert.IsTrue(inv.Reserve("bolinha"));
            Assert.IsNotNull(inv.Store("bolinha"), "o gato esta com ela");
        }

        [Test] public void CaixaNoBauGuardaODesgasteENaoDeixaComprarOutra()
        {
            int uses = inv.UsesLeft("caixa");
            inv.Money = 500;
            Assert.IsNull(inv.Store("caixa"));
            Assert.IsFalse(inv.BoxEquipped);
            Assert.IsFalse(inv.Buy(Items.Get("caixa")), "a do bau conta: o desgaste e um so");
            Assert.AreEqual(500, inv.Money);
            Assert.IsNull(inv.Retrieve("caixa"));
            Assert.AreEqual(uses, inv.UsesLeft("caixa"));
        }

        [Test] public void CaixaComGatoNaoVaiProBau()
        {
            var cat = new GameObject("gato").AddComponent<StreetCat>().GetComponent<CatPartner>();
            Assert.IsTrue(inv.BoxIn(cat)); cat.EnterBox();
            Assert.IsNotNull(inv.Store("caixa"));
            cat.ExitBox();
            Object.DestroyImmediate(cat.gameObject);
        }

        [Test] public void BauVaiEVoltaNoSave()
        {
            inv.Add("sache", 4); inv.Store("sache", 3); inv.Store("caixa");
            var d = new SaveData(); inv.Write(d); d = Json(d);
            var b = new GameObject("outra").AddComponent<Inventory>(); b.Read(d);
            Assert.AreEqual((1, 3), (b.Owned("sache"), b.Stored("sache")));
            Assert.AreEqual((0, 1), (b.Owned("caixa"), b.Stored("caixa")));
            b.Read(d);
            Assert.AreEqual(3, b.Stored("sache"), "ler duas vezes nao soma");
            Object.DestroyImmediate(b.gameObject);
        }

        [Test] public void SujeiraAntigaViraPesada()
        {
            var cat = new GameObject("Mel").AddComponent<StreetCat>(); cat.catName = "Mel";
            cat.Read(JsonUtility.FromJson<SaveData>("{\"version\":1,\"cats\":[{\"name\":\"Mel\",\"dirty\":true}]}"));
            Assert.AreEqual(Dirt.Pesada, cat.dirt);
            cat.dirt = Dirt.Leve;
            var d = new SaveData(); cat.Write(d); cat.dirt = Dirt.Limpo; cat.Read(Json(d));
            Assert.AreEqual(Dirt.Leve, cat.dirt);
            Object.DestroyImmediate(cat.gameObject);
        }

        [Test] public void CantoDosGatosSoFazNivel1()
        {
            Assert.AreEqual(CatCorner.Care.Banho, CatCorner.For(Dirt.Leve, Injury.Medio, true, false).care);
            Assert.AreEqual(CatCorner.Care.Nada, CatCorner.For(Dirt.Pesada, Injury.Nenhum, false, true).care);
            Assert.AreEqual(CatCorner.Care.Curativo, CatCorner.For(Dirt.Limpo, Injury.Leve, false, true).care);
            Assert.AreEqual(CatCorner.Care.Curativo, CatCorner.For(Dirt.Pesada, Injury.Leve, true, true).care, "sujeira pesada nao impede o curativo");
            Assert.AreEqual(CatCorner.Care.Nada, CatCorner.For(Dirt.Limpo, Injury.Leve, false, false).care, "sem o item nao trata");
            foreach (Injury i in System.Enum.GetValues(typeof(Injury)))
                if (i > Injury.Leve) Assert.AreEqual(CatCorner.Care.Nada, CatCorner.For(Dirt.Limpo, i, false, true).care, $"cura leve nao trata {i}");
        }

        [Test] public void BarcoSoViajaPraMundoLiberado()
        {
            var home = Worlds.All[0];
            Assert.IsNotNull(Worlds.Blocked(home, home.scene, false), "ja esta aqui");
            Assert.IsNull(Worlds.Blocked(home, "Outra", false));
            Assert.IsNotNull(Worlds.Blocked(home, "Outra", true), "ja carregando: nao carrega duas vezes");
            Assert.IsNotNull(Worlds.Blocked(new Worlds.World(), "Outra", false), "nao descoberto");
            foreach (var w in Worlds.All.Where(w => w.outing))
            {
                Assert.IsNull(Worlds.Blocked(w, home.scene, false));
                Assert.IsNotNull(Worlds.Blocked(w, home.scene, false, night: true), "a noite ela fica na ilha");
                Assert.IsNotNull(Worlds.Blocked(w, home.scene, false, houseCat: true), "gato da casa nao viaja");
                Assert.IsNull(Worlds.Blocked(home, w.scene, false, night: true), "voltar pra casa sempre pode");
            }
            Assert.AreEqual(2, Worlds.All.Count(w => w.outing), "floresta e cidade");
            foreach (var w in Worlds.All.Where(w => w.Open)) Assert.IsTrue(UnityEditor.EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith($"/{w.scene}.unity")), $"{w.scene} fora do build");
        }

        [Test] public void DicaDaViagemNaoRepeteAntesDeMostrarTodas()
        {
            foreach (var w in Worlds.All)
            {
                Assert.AreEqual(w.tips.Length, w.tips.Distinct().Count(), w.name);
                Assert.GreaterOrEqual(w.tips.Length, 5, w.name);
                Assert.IsNotNull(Resources.Load<Texture2D>("Viagem/" + w.art), $"{w.name} sem ilustracao");
                string last = null;
                for (int i = 0; i < 60; i++) { var t = Worlds.Tip(w); Assert.AreNotEqual(last, t, "a mesma duas vezes seguidas"); last = t; }
            }
        }

        [Test] public void RotaDoBarcoPassaPelosPontosSemSalto()
        {
            foreach (var scene in new[] { "Greybox_Rua", "Floresta", "Cidade" })
            {
                var open = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{scene}.unity");
                try
                {
                    var dock = open.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Ferry>(true)).Single().dock;
                    foreach (var (k, moored) in new[] { (dock.depart, 0f), (dock.arrive, 1f) })
                    {
                        var t = new Ferry.Track(k);
                        Assert.Less(Vector3.Distance(k[0], t.At(0f)), 1e-3f); Assert.Less(Vector3.Distance(k[^1], t.At(t.Length)), 1e-3f);
                        for (float s = 0.25f; s < t.Length; s += 0.25f)
                        {
                            Assert.AreEqual(0.25f, Vector3.Distance(t.At(s - 0.25f), t.At(s)), 0.03f, $"{scene}: velocidade igual em toda a rota");
                            Assert.Less(Quaternion.Angle(t.Turn(s - 0.25f), t.Turn(s)), 7f, $"{scene}: a proa nao da tranco em {s} m");
                        }
                        Assert.Less(Quaternion.Angle(Quaternion.identity, t.Turn(moored * t.Length)), 0.1f, $"{scene}: alinhado com o cais");
                        // o contorno do casco (popa, meio e proa) nunca passa da face das defensas, em x = -1,1
                        for (float s = 0f; s <= t.Length; s += 0.1f)
                            foreach (var (z, x) in new[] { (-2.65f, 0.87f), (-1.3f, 0.98f), (-0.1f, 1.05f), (1f, 0.93f), (2f, 0.6f), (2.95f, 0.05f) })
                                foreach (float side in new[] { -1f, 1f })
                                {
                                    var p = t.At(s) + t.Turn(s) * new Vector3(side * x, 0f, z);
                                    if (Mathf.Abs(p.z) < 3.2f) Assert.Greater(p.x, -1.11f, $"{scene}: casco entra no pier em {s} m");
                                }
                    }
                }
                finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(open); }
            }
        }

        [Test] public void OutroAndarNaoConta()
        {
            Assert.AreEqual(1f, Spot.Reach(Vector3.right, Vector3.zero, 1.2f), 1e-4f);
            Assert.IsTrue(float.IsInfinity(Spot.Reach(new Vector3(0f, 3.1f, 0f), Vector3.zero, 1.2f)));
            Assert.IsTrue(float.IsInfinity(Spot.Reach(Vector3.right * 1.3f, Vector3.zero, 1.2f)));
        }

        [Test] public void MoradorTemAsMaosEORostoDaIzzy()
        {
            var go = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(EditorTools.IzzyAnimSetup.DwellerPath));
            try
            {
                var anim = go.GetComponent<Animator>();
                Assert.IsTrue(anim.isHuman);
                Assert.IsTrue(new HandPoses(anim, true).Ready && new HandPoses(anim, false).Ready, "sem dedos ele nao digita");
                Assert.IsTrue(go.GetComponentsInChildren<SkinnedMeshRenderer>().All(s => s.sharedMesh.blendShapeCount == 17), "expressoes");
                Assert.IsFalse(go.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Hair")), "cabelo preso na cabeca: com mola ele poderia furar o bone");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- na cena de verdade: opcoes completas, e nenhuma combinacao de parede e piso some uma na outra ----
        [Test] public void PersonalizacaoCompletaELegivel()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Greybox_Rua.unity", OpenSceneMode.Additive);
            try
            {
                var decor = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<Decor>(true)).First(d => d != null);
                CollectionAssert.AreEquivalent(new[] { "terreo", "quarto", "praca" }, decor.surfaces.Select(s => s.area).Distinct());
                CollectionAssert.AllItemsAreUnique(decor.surfaces.Select(s => s.id));
                foreach (var s in decor.surfaces)
                {
                    CollectionAssert.AllItemsAreUnique(s.options.Select(o => o.name), s.id);
                    Assert.AreEqual(0, s.options[0].level, $"{s.id}: a primeira e a do comeco");
                    Assert.IsTrue(s.options.All(o => o.level is >= 0 and <= 3), $"{s.id}: a casa so conta ate 3 gatos");
                    if (s.source == null) continue;
                    Assert.Less(Far(s.source.GetColor("_BaseColor"), s.options[0].color), 0.005f, $"{s.id}: a opcao do comeco e a cor da cena");
                    Assert.IsTrue(s.root.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Contains(s.source)), $"{s.id}: ninguem usa o material");
                }
                Decor.Option[] O(string id) => decor.surfaces.First(s => s.id == id).options;
                foreach (var (wall, floor, rug) in new[] { ("sala_parede", "sala_piso", "sala_tapete"), ("quarto_parede", "quarto_piso", "quarto_tapete") })
                    foreach (var f in O(floor))
                    {
                        foreach (var w in O(wall)) Assert.Greater(Far(w.color, f.color), 0.09f, $"{w.name} com {f.name}");
                        foreach (var r in O(rug)) Assert.Greater(Far(r.color, f.color), 0.07f, $"{r.name} em cima de {f.name}");
                        Assert.Greater(Far(HexColor("#EEA324"), f.color), 0.09f, $"casaco da Izzy em cima de {f.name}");
                    }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
        static Color HexColor(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // distancia no OKLab: 0,02 e o minimo que se nota
        static float Far(Color a, Color b) => Vector3.Distance(Lab(a), Lab(b));
        static Vector3 Lab(Color c)
        {
            c = c.linear;
            float l = Mathf.Pow(0.4122f * c.r + 0.5363f * c.g + 0.0515f * c.b, 1f / 3f), m = Mathf.Pow(0.2119f * c.r + 0.6807f * c.g + 0.1074f * c.b, 1f / 3f), s = Mathf.Pow(0.0883f * c.r + 0.2817f * c.g + 0.63f * c.b, 1f / 3f);
            return new Vector3(0.2105f * l + 0.7936f * m - 0.0041f * s, 1.978f * l - 2.4286f * m + 0.4506f * s, 0.0259f * l + 0.7828f * m - 0.8087f * s);
        }
    }
}
