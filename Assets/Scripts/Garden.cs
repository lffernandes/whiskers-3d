using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Whiskers
{
    // Uma vaga de canteiro, so as regras. Rega vale ate a Izzy dormir; sem rega a planta espera, nunca morre.
    public sealed class Plot
    {
        public string crop;      // vazio = vaga livre
        public int grown;        // dias com agua ja contados
        public bool watered, thirsty;   // regada neste ciclo; passou a ultima noite sem agua
        public int eaten;        // porcoes que os gatos ja comeram da planta pronta

        public bool Empty => string.IsNullOrEmpty(crop);
        public bool Grown(Crop c) => !Empty && c != null && grown >= c.nights;
        /// <summary>Madura e com porcao sobrando: da pra colher ou pra um gato comer.</summary>
        public bool Ripe(Crop c) => Grown(c) && eaten < c.bites;
        /// <summary>Os gatos comeram tudo: so o toco, pronta pra plantar de novo.</summary>
        public bool Spent(Crop c) => Grown(c) && eaten >= c.bites;
        /// <summary>Um gato come uma porcao. Falso = nao ha o que comer.</summary>
        public bool Bite(Crop c) { if (!Ripe(c)) return false; eaten++; return true; }
        public int Left(Crop c) => Mathf.Max(0, c.nights - grown);

        public bool Sow(Crop c)
        {
            if (!Empty && !Spent(CropBook.Get(crop)) || c == null) return false;
            crop = c.id; grown = eaten = 0; watered = thirsty = false;
            return true;
        }

        /// <summary>Falso = nao precisava (vazia, pronta ou ja regada hoje): nada muda.</summary>
        public bool Water(Crop c)
        {
            if (Empty || watered || Grown(c)) return false;
            watered = true; thirsty = false;
            return true;
        }

        /// <summary>Fecha o dia. Verdadeiro = cresceu.</summary>
        public bool Night(Crop c)
        {
            if (Empty || c == null || Grown(c)) return false;
            thirsty = !watered;
            if (watered) grown++;
            watered = false;
            return !thirsty;
        }

        public void Clear() { crop = null; grown = eaten = 0; watered = thirsty = false; }

        /// <summary>0 semente, 1 broto, 2 crescendo, 3 pronta. A rega do dia ja encorpa a planta, sem contar no prazo: assim ate a de dois dias passa por todas.</summary>
        public int Stage(Crop c) => Grown(c) ? 3 : grown == 0 ? 0 : (grown + (watered ? 0.5f : 0f)) / c.nights <= 0.5f ? 1 : 2;
    }

    // Canteiros dos gatos na praca e em casa. Cada vaga guarda o seu estado; dormir (GameTime.NextMorning) e a unica coisa que faz crescer.
    [DefaultExecutionOrder(-50)]
    public class Garden : MonoBehaviour
    {
        public GardenBed[] beds = new GardenBed[0];
        public static Garden Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        int lastDay;   // a noite deste dia ja foi contada

        /// <summary>O que contar ao acordar (null = nada plantado).</summary>
        public string Morning { get; private set; }

        void Awake() => Instance = this;

        IEnumerable<PlantSpot> Spots => beds.SelectMany(b => b.spots);

        /// <summary>A Izzy dormiu e agora e este dia. Chamar de novo no mesmo dia nao faz nada.</summary>
        public bool Night(int day)
        {
            if (day <= lastDay) return false;
            lastDay = day;
            foreach (var s in Spots) { s.Plot.Night(s.Crop); s.Show(false); }
            Morning = Tell(beds);
            return true;
        }

        static string Tell(GardenBed[] beds)
        {
            var where = beds.Where(b => b.spots.Any(s => s.Ripe)).Select(b => b.place).Distinct().ToList();
            if (where.Count > 0) return $"Tem planta pronta para colher: {string.Join(" e ", where)}.";
            if (beds.Any(b => b.spots.Any(s => s.Spent))) return "Os gatos da praça comeram uma planta inteira. A vaga está pronta para plantar de novo.";
            int dry = beds.Sum(b => b.spots.Count(s => s.Plot.thirsty));
            if (dry > 0) return dry == 1 ? "Uma planta ficou sem água e está esperando. Regue para ela voltar a crescer." : $"{dry} plantas ficaram sem água e estão esperando. Regue para elas voltarem a crescer.";
            return beds.Any(b => b.spots.Any(s => !s.Plot.Empty)) ? "As plantas dos canteiros cresceram um pouco." : null;
        }

        public void Write(SaveData d)
        {
            d.gardenDay = lastDay;
            foreach (var b in beds)
                for (int i = 0; i < b.spots.Length; i++)
                    if (b.spots[i].Plot is { Empty: false } p) d.plants.Add(new SaveData.Plant { bed = b.id, spot = i, crop = p.crop, grown = p.grown, watered = p.watered, thirsty = p.thirsty, eaten = p.eaten });
        }

        public void Read(SaveData d)
        {
            lastDay = d.gardenDay;
            foreach (var s in Spots) s.Plot.Clear();
            foreach (var p in d.plants)
            {
                var b = System.Array.Find(beds, x => x.id == p.bed);
                if (b == null || p.spot < 0 || p.spot >= b.spots.Length || CropBook.Get(p.crop) == null) continue;   // canteiro ou especie que saiu do jogo
                var plot = b.spots[p.spot].Plot;
                plot.crop = p.crop; plot.grown = p.grown; plot.watered = p.watered; plot.thirsty = p.thirsty; plot.eaten = p.eaten;
            }
            foreach (var s in Spots) s.Show(false);
        }
    }
}
