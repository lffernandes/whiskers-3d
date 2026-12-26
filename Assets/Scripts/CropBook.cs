using System;
using UnityEngine;

namespace Whiskers
{
    [Serializable]
    public class Crop
    {
        public string id, name;          // "trigo", "Trigo"
        public string seed, product;     // itens (Items)
        [Min(1), Tooltip("Dias com agua ate ficar pronta. Conta quando o dia vira.")] public int nights = 2;
        [Min(1), Tooltip("Porcoes por vaga colhida.")] public int yield = 1;
        [Min(1), Tooltip("Quantas vezes um gato da praca come da planta pronta antes de ela acabar.")] public int bites = 3;
        public GameObject[] stages = new GameObject[0];   // semente, broto, crescendo, pronta
    }

    // Plantas que a Izzy cultiva pros gatos. Dados em Assets/Art/Horta/Resources/Cultivo.asset: mudar duracao e rendimento la, sem mexer em codigo
    // (o GreyboxBuilder so preenche o que falta, nunca por cima).
    public class CropBook : ScriptableObject
    {
        public Crop[] crops = new Crop[0];

        static CropBook now;
        public static CropBook Now => now != null ? now : now = Resources.Load<CropBook>("Cultivo");
        public static Crop Get(string id) => string.IsNullOrEmpty(id) || Now == null ? null : Array.Find(Now.crops, c => c.id == id);
    }
}
