using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Whiskers
{
    // O que o mapa sabe de um lugar: a vista de cima, os pontos e o chao por onde da pra andar.
    // Gravado pelo GreyboxBuilder.Mapa junto com a cena (Resources/Mapa/<cena>), entao o mapa nunca discorda do cenario.
    public class Atlas : ScriptableObject
    {
        [Serializable]
        public class Place
        {
            public string id, name, icon, about;
            public Vector3 at;         // onde a Izzy para
            public float radius;       // > 0 = area de busca: o mapa mostra a regiao, nunca o gato
            public bool known;         // ela ja conhece desde o comeco
            public bool hidden;        // fica dentro de outro ponto: so vira destino, nao tem marca no mapa
        }

        public string scene;
        public Vector2 center; public float size;   // quadrado do mundo que a vista mostra
        public Texture2D picture;
        public NavMeshData ground;
        public List<Place> places = new();

        public const string Pier = "pier";
        /// <summary>Areas do chao: a rua custa menos que o gramado, entao a trilha prefere o caminho.</summary>
        public const int Grass = 0, Street = 3;

        static readonly Dictionary<string, Atlas> loaded = new();
        public static Atlas Of(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return null;
            if (!loaded.TryGetValue(scene, out var a) || a == null) loaded[scene] = a = Resources.Load<Atlas>("Mapa/" + scene);
            return a;
        }

        public Place Find(string id) => places.Find(p => p.id == id);
        public static (Atlas atlas, Place place) Where(string id)
        {
            foreach (var w in Worlds.All) if (Of(w.scene) is { } a && a.Find(id) is { } p) return (a, p);
            return (null, null);
        }

        /// <summary>Ponto do mundo na vista: 0 a 1, com o norte em cima.</summary>
        public Vector2 On(Vector3 world) => new((world.x - center.x) / size + 0.5f, 0.5f - (world.z - center.y) / size);
    }
}
