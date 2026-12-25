using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Canteiros dos gatos (Art/horta_build.py -> Assets/Art/Horta): prefabs das plantas, tabela de especies (CropBook) e o canteiro montado na cena.
    public static partial class GreyboxBuilder
    {
        const string HortaArt = "Assets/Art/Horta", BookPath = HortaArt + "/Resources/Cultivo.asset";

        static Dictionary<string, string> hortaColors;
        static Dictionary<string, string> HortaColors => hortaColors ??= new(IslandColors)   // na primeira vez que usa: a ordem dos campos entre arquivos nao e garantida
        {
            ["HortaMilho"] = "#6FA548", ["HortaMilhoClara"] = "#9CC765", ["HortaTrigo"] = "#7DB551", ["HortaTrigoClara"] = "#B4D873", ["HortaAveia"] = "#9CC583", ["HortaAveiaClara"] = "#CBE0A6",
            ["HortaCatnip"] = "#6F9A7C", ["HortaCatnipClara"] = "#97BC98", ["HortaLilas"] = "#B596D8", ["HortaSemente"] = "#E2C27A", ["HortaTerra"] = "#8A6750",
        };

        // (id, nome, dias com agua). So valem na criacao: depois quem manda e o Cultivo.asset.
        static readonly (string id, string name, string product, int nights)[] FirstCrops =
        { ("trigo", "Trigo", "graminha_trigo", 2), ("aveia", "Aveia", "graminha_aveia", 2), ("milho", "Milho", "graminha_milho", 3), ("catnip", "Catnip", "catnip", 4) };

        static GameObject HortaPrefab(string model, string folder)
        {
            string fbx = $"{HortaArt}/{model}.fbx", path = $"{HortaArt}/{folder}/{model}.prefab";
            var done = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (done != null && File.GetLastWriteTimeUtc(path) >= File.GetLastWriteTimeUtc(fbx)) return done;
            Directory.CreateDirectory($"{HortaArt}/{folder}"); AssetDatabase.Refresh();
            var root = new GameObject(model); Model(fbx, root.transform, HortaColors);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root);
            return saved;
        }

        static void HortaAssets()
        {
            foreach (var p in new[] { "Regador", "Comida_graminha", "Comida_catnip" }) HortaPrefab(p, "Resources/Props");
            var book = AssetDatabase.LoadAssetAtPath<CropBook>(BookPath);
            if (book == null) { book = ScriptableObject.CreateInstance<CropBook>(); AssetDatabase.CreateAsset(book, BookPath); }
            var list = book.crops.ToList();
            foreach (var (id, name, product, nights) in FirstCrops)
                if (list.All(c => c.id != id)) list.Add(new Crop { id = id, name = name, seed = "semente_" + id, product = product, nights = nights });
            foreach (var c in list)
                if (c.stages.Length != 4 || c.stages.Any(s => s == null))
                    c.stages = new[] { HortaPrefab("Semeado", "Prefabs"), HortaPrefab($"{c.name}_1", "Prefabs"), HortaPrefab($"{c.name}_2", "Prefabs"), HortaPrefab($"{c.name}_3", "Prefabs") };
                else foreach (var s in c.stages) HortaPrefab(s.name, "Prefabs");
            book.crops = list.ToArray();
            EditorUtility.SetDirty(book); AssetDatabase.SaveAssets();
        }

        /// <summary>Canteiro de tres vagas neste ponto, com o regador no tampo.</summary>
        static void CatBed(Transform at, string id, string place)
        {
            HortaAssets();
            var art = Model($"{HortaArt}/Canteirinho.fbx", at, HortaColors);
            var stop = Child(at, "Canteiro").gameObject.AddComponent<BoxCollider>(); stop.center = new Vector3(0f, 0.225f, 0f); stop.size = new Vector3(1.98f, 0.45f, 0.7f);   // alto: gato contorna em vez de pisar nas plantas
            var bed = at.gameObject.AddComponent<GardenBed>(); bed.id = id; bed.place = place;
            Material dry = Mat("HortaTerra", HortaColors["HortaTerra"]), wet = Mat("HortaTerraMolhada", "#5A4136");
            var parts = art.GetComponentsInChildren<Transform>();
            bed.spots = parts.Where(t => t.name.StartsWith("Terra")).OrderBy(t => t.name).Select((t, i) =>
            {
                var s = Child(at, $"Vaga {i + 1}").gameObject.AddComponent<PlantSpot>();
                s.transform.position = t.position; s.owner = bed; s.soil = t.GetComponent<Renderer>(); s.dry = dry; s.wet = wet; s.radius = 1.1f; s.promptHeight = 0.62f;
                return s;
            }).ToArray();
            var rest = parts.First(t => t.name.StartsWith("Apoio"));
            var can = (GameObject)PrefabUtility.InstantiatePrefab(HortaPrefab("Regador", "Resources/Props"), at);
            can.transform.SetPositionAndRotation(rest.position + Vector3.up * 0.264f, at.rotation * Quaternion.Euler(0f, 20f, 0f)); bed.can = can.transform;
            bed.drops = Kicked(at, "Gotas da rega", "#FFFFFF", 0.95f, new Vector2(0.016f, 0.03f), new Vector2(0.3f, 0.3f), 1f, 0.9f, 60);
            var all = GameObject.Find("Canteiros dos gatos"); var garden = all != null ? all.GetComponent<Garden>() : new GameObject("Canteiros dos gatos").AddComponent<Garden>();
            garden.beds = garden.beds.Append(bed).ToArray();
        }
    }
}
