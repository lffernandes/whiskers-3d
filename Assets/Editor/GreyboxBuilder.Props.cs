using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // Objetos das interacoes (Art/props_build.py -> Assets/Art/Props): prefab com material toon por nome, em Resources/Props.
    public static partial class GreyboxBuilder
    {
        const string PropsArt = "Assets/Art/Props", PropsOut = "Assets/Art/Props/Resources/Props";

        // Mesmas cores do props_build.py; claros demais puxados pro creme do guia.
        static readonly (string name, string hex)[] PropColors =
        {
            ("Caixa", "#8A5A3C"), ("CaixaCreme", "#F1E2C9"), ("CaixaForro", "#E9A0BA"), ("Couro", "#7A4A32"), ("Metal", "#F2C14E"), ("Novelo", "#C9402F"), ("NoveloFio", "#E2664F"), ("NoveloChave", "#E8B53A"),
            ("Feltro", "#A9A3B8"), ("FeltroRosa", "#E9A0BA"), ("Olho", "#2E1C1A"), ("Bambu", "#C99A5E"), ("Pena", "#6FB3A8"), ("PenaClara", "#F6D25C"), ("Pote", "#C9674A"),
            ("Racao", "#8A5633"), ("Pate", "#D98F7A"), ("Branco", "#FBF3E6"), ("Cruz", "#C9674A"), ("Gaze", "#FBF3E6"),
        };

        [MenuItem("Whiskers/Setup Objetos")]
        public static void SetupProps() => SetupProps(null);
        static void SetupProps(string only)
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(PropsOut);
            AssetDatabase.Refresh();
            var mats = PropColors.ToDictionary(c => c.name, c => Mat("Prop_" + c.name, c.hex, 0.0035f, painted: false));
            foreach (var file in Directory.GetFiles(PropsArt, "*.fbx"))
            {
                if (only != null && Path.GetFileNameWithoutExtension(file) != only) continue;
                string path = file.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(path);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SaveAndReimport();
                var root = new GameObject(name);
                var art = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
                art.name = "Modelo";
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = r.sharedMaterials.Select(m => mats[m.name.Split('.')[0]]).ToArray();
                if (name == "Caixa") Fit(root);
                if (name == "Lanterna") Beam(root);
                PrefabUtility.SaveAsPrefabAsset(root, $"{PropsOut}/{name}.prefab");
                Object.DestroyImmediate(root);
            }
            // linha da mira e do fio da varinha: cor por vertice, sem luz
            string line = $"{PropsOut}/Linha.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(line) == null) AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), line);
            AssetDatabase.SaveAssets();
            Debug.Log("[Props] prontos.");
        }

        static GameObject LanternPrefab()
        {
            SetupProps("Lanterna");
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsOut}/Lanterna.prefab");
        }

        // Facho: um spot no vidro (sombra: parede, porta e tronco seguram a luz) e o vidro aceso. Forca e alcance quem manda e o Lantern.
        static void Beam(GameObject root)
        {
            var glass = root.GetComponentsInChildren<Renderer>().First(r => r.name == "Lanterna_Vidro");
            var glow = Object.Instantiate(glass.gameObject, glass.transform.parent);
            glow.name = "Brilho";
            glow.transform.localScale = glass.transform.localScale * 1.03f;
            var gr = glow.GetComponent<Renderer>(); gr.sharedMaterial = MatUnlit("Glow", "#FFD58A"); gr.shadowCastingMode = ShadowCastingMode.Off; gr.enabled = false;
            var l = new GameObject("Facho").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = new Vector3(0f, 0f, 0.13f);
            l.type = LightType.Spot; l.color = HexColor("#FFDDA6");
            l.spotAngle = 54f; l.innerSpotAngle = 8f; l.range = 13f; l.intensity = 0f;
            l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.1f; l.shadowStrength = 1f;
            l.enabled = false;
        }

        static readonly Vector3 SeatAt = new(0f, 0.092f, 0.038f);   // rabo cabe atras, peito antes da porta, cabeca livre do cabelo
        static void Fit(GameObject root)
        {
            var c = root.AddComponent<Carrier>();
            c.door = root.GetComponentsInChildren<Transform>().First(t => t.name == "Caixa_Porta");
            c.seat = new GameObject("Assento").transform;
            c.seat.SetParent(root.transform, false);
            c.seat.localPosition = SeatAt;
        }

        // Vestida como mochila: presa ao mesmo osso da mochila de couro, com a porta (e o gato) virada pra quem vem atras.
        static GameObject CarrierOn(GameObject izzy)
        {
            var anim = izzy.GetComponentInChildren<Animator>();
            var bone = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine) : null;
            var socket = new GameObject("CarrierSocket").transform;
            socket.SetParent(bone != null ? bone : izzy.transform, false);
            PlaceSocket(socket, izzy.transform);
            var s = socket.lossyScale;
            socket.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsOut}/Caixa.prefab");
            if (prefab == null) { SetupProps(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsOut}/Caixa.prefab"); }
            var box = (GameObject)PrefabUtility.InstantiatePrefab(prefab, socket);
            box.name = "Caixa de transporte";
            return box;
        }
        public static void PlaceSocket(Transform socket, Transform izzy) => socket.SetPositionAndRotation(izzy.TransformPoint(CarrierOffset), izzy.rotation * Quaternion.Euler(CarrierTurn));
        // painel de couro colado no casaco, topo logo abaixo das pontas do cabelo
        static readonly Vector3 CarrierOffset = new(0f, 0.50f, -0.41f), CarrierTurn = new(0f, 180f, 0f);
    }
}
