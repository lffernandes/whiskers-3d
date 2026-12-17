using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Monta a fase cinza da rua (passo 2 do fluxo: formas simples + camera, sem arte).
    // Re-rodar recria a cena do zero; e' descartavel por design.
    public static class GreyboxBuilder
    {
        const string ScenePath = "Assets/Scenes/Greybox_Rua.unity";
        const string MatDir = "Assets/Greybox/Materials";

        [MenuItem("Whiskers/Build Greybox Rua")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Paleta warm cozy do GDD §14.3 (sombra nunca preto puro).
            var ground = Mat("Ground", "#E8D9B5");
            var road = Mat("Road", "#9A9AA3");
            var wall = Mat("Wall", "#D9A68C");
            var roof = Mat("Roof", "#B5654A");
            var leaf = Mat("Leaf", "#8DBF7A");
            var trunk = Mat("Trunk", "#8A6A4F");
            var izzyMat = Mat("Izzy", "#F2EDE4");
            var hair = Mat("Hair", "#8E2A2A");
            var catCalm = Mat("CatCalm", "#E39A4C");
            var catCurious = Mat("CatCurious", "#6E6E78");

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = HexColor("#FFE9C7");
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = HexColor("#9C93A8");

            Box("Ground", ground, new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 30f));
            Box("Road", road, new Vector3(0f, 0.01f, -2f), new Vector3(40f, 0.02f, 5f));

            // Casas no lado norte da rua, cada uma com telhado.
            for (int i = 0; i < 4; i++)
            {
                float x = -13.5f + i * 9f;
                var h = Box($"Casa_{i + 1}", wall, new Vector3(x, 1.5f, 6f), new Vector3(6f, 3f, 5f));
                Box("Telhado", roof, new Vector3(x, 3.25f, 6f), new Vector3(6.4f, 0.5f, 5.4f)).transform.SetParent(h.transform, true);
            }

            // Arvores e um carro parado como obstaculos/esconderijos.
            foreach (var p in new[] { new Vector3(-8f, 0f, -7f), new Vector3(4f, 0f, -8f), new Vector3(13f, 0f, -6.5f), new Vector3(-16f, 0f, 2f) })
                Tree(p, trunk, leaf);
            Box("Carro", roof, new Vector3(6f, 0.6f, -1f), new Vector3(3.6f, 1.2f, 1.7f));

            var izzy = Character("Izzy", izzyMat, new Vector3(-14f, 0f, -2f), 0.35f, 1.7f);
            var hairBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hairBall.name = "Cabelo";
            Object.DestroyImmediate(hairBall.GetComponent<Collider>());
            hairBall.GetComponent<Renderer>().sharedMaterial = hair;
            hairBall.transform.SetParent(izzy.transform.Find("Body"), false);
            hairBall.transform.localPosition = new Vector3(0f, 1.55f, -0.03f);
            hairBall.transform.localScale = Vector3.one * 0.5f;
            var cc = izzy.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.height = 1.7f;
            cc.radius = 0.35f;
            izzy.AddComponent<Izzy>();
            izzy.AddComponent<PhotoMode>();
            izzy.AddComponent<Whiskbook>();

            // Mel tem dona procurando no Whiskbook; Fumaca nao (testa foto do gato errado).
            Cat("Mel", catCalm, new Vector3(-2f, 0f, -6.5f), StreetCat.Temperament.Calm);
            Cat("Fumaça", catCurious, new Vector3(10f, 0f, 1.5f), StreetCat.Temperament.Curious);

            // Dona Cida na porta da ultima casa da rua, com farol que acende quando a missao de entrega abre.
            var cida = Character("Dona Cida", Mat("Owner", "#7FA6C9"), new Vector3(13.5f, 0f, 2.8f), 0.35f, 1.6f);
            cida.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var owner = cida.AddComponent<Owner>();
            owner.ownerName = "Dona Cida";
            owner.catName = "Mel";
            var farol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            farol.name = "Farol";
            Object.DestroyImmediate(farol.GetComponent<Collider>());
            farol.GetComponent<Renderer>().sharedMaterial = Mat("Beacon", "#F2C74D");
            farol.transform.SetParent(cida.transform, false);
            farol.transform.localPosition = new Vector3(0f, 5f, 0f);
            farol.transform.localScale = new Vector3(0.35f, 3f, 0.35f);
            farol.SetActive(false);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = HexColor("#BFE3E8");
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<TopDownCamera>();
            follow.target = izzy.transform;
            camGo.transform.SetPositionAndRotation(izzy.transform.position + Quaternion.Euler(follow.pitch, 0f, 0f) * Vector3.back * follow.distance, Quaternion.Euler(follow.pitch, 0f, 0f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[Greybox] Cena salva em {ScenePath}");
        }

        static GameObject Character(string name, Material m, Vector3 pos, float radius, float height)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.GetComponent<Renderer>().sharedMaterial = m;
            cap.transform.SetParent(body.transform, false);
            cap.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            cap.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            // Nariz marca pra onde o personagem olha.
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.GetComponent<Renderer>().sharedMaterial = m;
            nose.transform.SetParent(body.transform, false);
            nose.transform.localPosition = new Vector3(0f, height * 0.75f, radius);
            nose.transform.localScale = Vector3.one * 0.15f;
            return root;
        }

        static void Cat(string name, Material m, Vector3 pos, StreetCat.Temperament t)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            var body = Box("Corpo", m, pos + new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.3f, 0.6f));
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, true);
            var head = Box("Cabeca", m, pos + new Vector3(0f, 0.38f, 0.33f), new Vector3(0.24f, 0.22f, 0.2f));
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, true);
            var cat = root.AddComponent<StreetCat>();
            cat.catName = name;
            cat.temperament = t;
        }

        static void Tree(Vector3 pos, Material trunk, Material leaf)
        {
            var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            t.name = "Arvore";
            t.GetComponent<Renderer>().sharedMaterial = trunk;
            t.transform.position = pos + new Vector3(0f, 1f, 0f);
            t.transform.localScale = new Vector3(0.4f, 1f, 0.4f);
            var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c.name = "Copa";
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.GetComponent<Renderer>().sharedMaterial = leaf;
            c.transform.SetParent(t.transform, false);
            c.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            c.transform.localScale = new Vector3(6f, 2.6f, 6f);
        }

        static GameObject Box(string name, Material m, Vector3 pos, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.position = pos;
            g.transform.localScale = size;
            return g;
        }

        static Material Mat(string name, string hex)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Greybox")) AssetDatabase.CreateFolder("Assets", "Greybox");
                if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Greybox", "Materials");
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", HexColor(hex));
            m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color HexColor(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
