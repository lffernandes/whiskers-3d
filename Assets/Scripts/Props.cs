using UnityEngine;

namespace Whiskers
{
    // Objetos das interacoes (Art/props_build.py, prefabs montados por Whiskers/Setup Objetos em Resources/Props).
    public static class Props
    {
        public static GameObject Spawn(string prop, Transform parent = null)
        {
            var prefab = Resources.Load<GameObject>("Props/" + prop);
            if (prefab == null) { Debug.LogError($"[Props] falta Resources/Props/{prop}: rode Whiskers/Setup Objetos."); return null; }
            var g = Object.Instantiate(prefab, parent);
            g.name = prop;
            return g;
        }
    }
}
