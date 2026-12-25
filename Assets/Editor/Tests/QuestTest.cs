using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Whiskers.Tests
{
    public class QuestTest
    {
        static Whiskbook.Request Mel(Whiskbook.RequestState s = Whiskbook.RequestState.Open) => new() { tutor = "Dona Cida", catId = "mel", catName = "Mel", state = s, lastSeen = "rua", lastSeenIn = SaveGame.Game, home = "cida", homeIn = Worlds.City };
        static Quest.State At(string here, bool carrying = false, GameTime.Period p = GameTime.Period.Manha) => new() { here = here, carrying = carrying, hasBox = true, period = p };

        [Test] public void ProcurarApontaSoARegiao()
        {
            var s = Quest.Now(Mel(), At(SaveGame.Game));
            Assert.AreEqual(Quest.Phase.Procurar, s.phase); Assert.AreEqual("rua", s.Next); Assert.IsNull(s.blocked);
            Assert.Greater(Atlas.Of(SaveGame.Game).Find("rua").radius, 5f, "busca e area, nunca ponto");
            Assert.IsNotNull(Quest.Now(Mel(), new Quest.State { here = SaveGame.Game }).need, "sem caixa: diz o que falta");
        }

        [Test] public void CuidadoVaiPeloLugarOndeElaEsta()
        {
            var ilha = At(SaveGame.Game, true); ilha.dirt = Dirt.Pesada; ilha.sick = true;
            Assert.AreEqual("petshop", Quest.Now(Mel(), ilha).Next);
            ilha.dirt = Dirt.Limpo;
            var s = Quest.Now(Mel(), ilha); Assert.AreEqual("veterinario", s.place); Assert.AreEqual(Atlas.Pier, s.Next);
            var cidade = At(Worlds.City, true); cidade.dirt = Dirt.Pesada; cidade.sick = true;
            Assert.AreEqual("veterinario", Quest.Now(Mel(), cidade).Next);
            cidade.sick = false; Assert.AreEqual(Atlas.Pier, Quest.Now(Mel(), cidade).Next, "banho so na ilha");
        }

        [Test] public void EntregaPassaPeloPierERespeitaANoite()
        {
            Assert.AreEqual(Atlas.Pier, Quest.Now(Mel(), At(SaveGame.Game, true)).Next);
            Assert.AreEqual(Atlas.Pier, Quest.Now(Mel(), At("Floresta", true)).Next);
            var s = Quest.Now(Mel(), At(Worlds.City, true)); Assert.AreEqual("cida", s.Next); Assert.AreEqual(Quest.Phase.Entregar, s.phase);
            Assert.IsNotNull(Quest.Now(Mel(), At(SaveGame.Game, true, GameTime.Period.Noite)).blocked);
            Assert.IsNull(Quest.Now(Mel(Whiskbook.RequestState.Delivered), At(Worlds.City)).place);
        }

        // O mapa gravado com a cena: todo ponto tem caminho a pe ate o pier, e o pier existe em todo lugar.
        [Test] public void TodoPontoTemCaminhoAPe()
        {
            foreach (var w in Worlds.All)
            {
                var a = Atlas.Of(w.scene); Assert.IsNotNull(a, w.scene); Assert.IsNotNull(a.picture); Assert.IsNotNull(a.Find(Atlas.Pier));
                Assert.AreEqual(a.places.Count, a.places.Select(p => p.id).Distinct().Count());
                var live = NavMesh.AddNavMeshData(a.ground); var way = new List<Vector3>();
                try { foreach (var p in a.places) if (p.id != Atlas.Pier) Assert.IsTrue(PawTrail.Walkable(a.Find(Atlas.Pier).at, p.at, way), $"{w.scene}: {p.id}"); }
                finally { live.Remove(); }
            }
        }
    }
}
