using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Monta a fase cinza da rua (passo 2 do fluxo: formas simples + camera, sem arte).
    // Re-rodar recria a cena do zero; e' descartavel por design.
    public static partial class GreyboxBuilder
    {
        const string ScenePath = "Assets/Scenes/Greybox_Rua.unity";
        const string MatDir = "Assets/Greybox/Materials";

        [MenuItem("Whiskers/Build Greybox Rua")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Paleta warm cozy do GDD §14.3 (sombra nunca preto puro).
            var ground = Mat("Ground", "#94C47A");
            var road = Mat("Road", "#B3ABA0");
            var wall = Mat("Wall", "#D9A68C");
            var roof = Mat("Roof", "#B5654A");
            var leaf = Mat("Leaf", "#8DBF7A");
            var trunk = Mat("Trunk", "#8A6A4F");
            var izzyMat = Mat("Izzy", "#F2EDE4", painted: false);   // personagens: textura assada no Blender, nunca repintar
            var hair = Mat("Hair", "#8E2A2A", painted: false);
            var catCalm = Mat("CatCalm", "#E39A4C", 0.012f, painted: false);
            var catCurious = Mat("CatCurious", "#6E6E78", 0.012f, painted: false);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = HexColor("#FFE9C7");
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = HexColor("#9C93A8");

            Town(ground, road, wall, roof, leaf, trunk);

            var izzy = Character("Izzy", izzyMat, new Vector3(-14f, 0f, -2f), 0.35f, 1.7f);
            Grass(izzy.transform);
            // Modelo da Izzy feito no Blender (Art/izzy_cozy_build.py); sem ele, fica a capsula cinza.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Izzy/Izzy_Rig.fbx");
            var izzyBody = izzy.transform.Find("Body");
            if (model != null)
            {
                for (int i = izzyBody.childCount - 1; i >= 0; i--) Object.DestroyImmediate(izzyBody.GetChild(i).gameObject);
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
                art.name = "Izzy_Modelo";
                art.transform.SetParent(izzyBody, false);
                AttachAnimator(art);
                var izzyToon = AssetDatabase.LoadAssetAtPath<Material>(IzzyAnimSetup.MaterialPath);
                if (izzyToon != null)
                    foreach (var r in art.GetComponentsInChildren<Renderer>())
                        r.sharedMaterials = Enumerable.Repeat(izzyToon, r.sharedMaterials.Length).ToArray();
            }
            else
            {
                var hairBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hairBall.name = "Cabelo";
                Object.DestroyImmediate(hairBall.GetComponent<Collider>());
                hairBall.GetComponent<Renderer>().sharedMaterial = hair;
                hairBall.transform.SetParent(izzyBody, false);
                hairBall.transform.localPosition = new Vector3(0f, 1.55f, -0.03f);
                hairBall.transform.localScale = Vector3.one * 0.5f;
            }
            var cc = izzy.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.height = 1.7f;
            cc.radius = 0.35f;
            izzy.AddComponent<Izzy>();
            izzy.AddComponent<PhotoMode>();
            izzy.AddComponent<Whiskbook>();
            izzy.AddComponent<CareMenu>();
            var inv = izzy.AddComponent<Inventory>();
            // Caixa de transporte nas maos da Izzy (aparece com gato dentro). Greybox: corpo, porta de grade e alca.
            var carrier = new GameObject("Caixa de transporte").transform;
            carrier.SetParent(izzy.transform, false);
            carrier.localPosition = new Vector3(0f, 0.72f, 0.42f);
            var shell = Mat("Carrier", "#8FB4D6", 0.004f, painted: false);
            Part(carrier, "Corpo", shell, Vector3.zero, new Vector3(0.52f, 0.34f, 0.36f), false);
            Part(carrier, "Porta", Mat("CarrierGrade", "#F1E2C9", 0.004f, painted: false), new Vector3(0f, 0f, 0.185f), new Vector3(0.32f, 0.24f, 0.02f), false);
            Part(carrier, "Alca", shell, new Vector3(0f, 0.21f, 0f), new Vector3(0.24f, 0.06f, 0.06f), false);
            carrier.gameObject.SetActive(false);
            inv.carrierModel = carrier.gameObject;

            // Interface (UI Toolkit): um painel so; cada sistema monta a sua parte nele.
            var ui = new GameObject("UI").AddComponent<UnityEngine.UIElements.UIDocument>();
            ui.panelSettings = Whiskers.EditorTools.UiSetup.Ensure();

            // Mel tem dona procurando no Whiskbook; Fumaca nao (testa foto do gato errado).
            // Mel chega suja e doente: banho no pet shop e consulta no veterinario antes da foto valer (GDD §9.1 Dia 2).
            var mel = Cat("Mel", catCalm, new Vector3(-2f, 0f, -6.5f), StreetCat.Temperament.Calm).GetComponent<StreetCat>();
            mel.dirty = true;
            mel.sick = true;
            // Fumaca e' gato noturno: so aparece a noite (o tempo muda o que da pra fazer, GDD §1.5).
            var fumaca = Cat("Fumaça", catCurious, new Vector3(10f, 0f, 1.5f), StreetCat.Temperament.Curious);
            var avail = fumaca.AddComponent<PeriodAvailability>();
            avail.manha = false;
            avail.tarde = false;
            // Fumaca tem so um arranhao: da pra tratar em casa com o curativo da mochila.
            fumaca.GetComponent<StreetCat>().hurt = true;

            // Lanterna da Izzy: liga/desliga com L, bateria (Lantern.cs). Referencia do rewind02.
            var lantern = new GameObject("Lanterna").AddComponent<Light>();
            lantern.type = LightType.Point;
            lantern.color = HexColor("#FFD08A");
            lantern.range = 11f;
            lantern.intensity = 12f;
            lantern.transform.SetParent(izzy.transform, false);
            lantern.transform.localPosition = new Vector3(0f, 2.2f, 0.4f);
            lantern.enabled = false;
            izzy.AddComponent<Lantern>().lightSource = lantern;

            // Porta da casa da Izzy, virada pra rua: dormir avanca o dia.
            var home = new GameObject("Casa da Izzy (porta)").AddComponent<Home>();
            home.transform.SetPositionAndRotation(new Vector3(-13.5f, 0f, 3.3f), Quaternion.Euler(0f, 180f, 0f));

            var time = new GameObject("GameTime").AddComponent<GameTime>();
            time.sun = sun;
            time.home = home;

            // Dona Cida na porta da ultima casa da rua, com farol que acende quando a missao de entrega abre.
            var cida = Character("Dona Cida", Mat("Owner", "#7FA6C9", 0.012f, painted: false), new Vector3(11.8f, 0f, 2.8f), 0.35f, 1.6f);   // ao lado da porta, sem bloquear a entrada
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

        // Modelo Humanoid ganha o controller da Izzy (IzzyAnimSetup); movimento continua no CharacterController.
        public static void AttachAnimator(GameObject art)
        {
            var anim = art.GetComponent<Animator>();
            if (anim == null) return;
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IzzyAnimSetup.ControllerPath);
            anim.applyRootMotion = false;
            // Alguns FBX vem de costas pro +Z da Unity: frente = (quadril dir - esq) x cima; se aponta pra tras, gira 180.
            if (Facing(anim, art.transform.parent).z < 0f)
                art.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);
            // Ossos Hair_* (Art/izzy_rig_build.py) balancam com mola.
            if (anim.isHuman && art.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Hair")))
                art.AddComponent<HairSpring>().head = anim.GetBoneTransform(HumanBodyBones.Head);
        }

        public static Vector3 Facing(Animator anim, Transform space)
        {
            if (!anim.isHuman) return Vector3.forward;
            var right = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            return space.InverseTransformDirection(Vector3.Cross(right, Vector3.up)).normalized;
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

        static GameObject Cat(string name, Material m, Vector3 pos, StreetCat.Temperament t)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            // Gato cozy feito no Blender (Art/cat_build.py), se existir; senao caixas cinza.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CatSetup.Dir}/{name}.fbx");
            if (model != null)
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
                art.name = name + "_Modelo";
                art.transform.SetParent(root.transform, false);
                var anim = art.GetComponent<Animator>() ?? art.AddComponent<Animator>();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CatSetup.ControllerPath);
                anim.applyRootMotion = false;
                var toon = AssetDatabase.LoadAssetAtPath<Material>(CatSetup.MaterialPath(name));
                if (toon != null)
                    foreach (var r in art.GetComponentsInChildren<Renderer>()) r.sharedMaterial = toon;
                var tail = art.AddComponent<HairSpring>();
                tail.bonePrefix = "Tail";
                tail.followAnimation = true;
                tail.headRadius = 0f;
                tail.stiffness = 0.25f;
                root.AddComponent<CatAnimator>();
                var c = root.AddComponent<StreetCat>();
                c.catName = name;
                c.temperament = t;
                return root;
            }
            var body = Box("Corpo", m, pos + new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.3f, 0.6f));
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, true);
            var head = Box("Cabeca", m, pos + new Vector3(0f, 0.38f, 0.33f), new Vector3(0.24f, 0.22f, 0.2f));
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, true);
            var cat = root.AddComponent<StreetCat>();
            cat.catName = name;
            cat.temperament = t;
            return root;
        }

        // Arvores do Art/trees_build.py. Estilo, cor da copa, giro e tamanho saem da posicao (mesmo mapa a cada build).
        static readonly (string model, string leaf, string hex)[] TreeStyles =
        {
            ("Arvore_Redonda", "Leaf", "#8DBF7A"),
            ("Arvore_Alta", "LeafEscura", "#6FA36E"),
            ("Arvore_Redonda", "LeafClara", "#A9CF7C"),
            ("Arvore_Florida", "LeafIpe", "#EFC35A"),      // ipe amarelo
            ("Arvore_Pinheiro", "LeafPinho", "#5E8F6E"),
            ("Arvore_Florida", "LeafFlor", "#F0AFC6"),     // cerejeira
            ("Arvore_Alta", "Leaf", "#8DBF7A"),
        };

        static void Tree(Vector3 pos, Material trunk, Material leaf, string model = null, Material leafOverride = null)
        {
            int hsh = Mathf.Abs(Mathf.RoundToInt(pos.x * 7.3f + pos.z * 13.7f));
            var st = TreeStyles[hsh % TreeStyles.Length];
            model ??= st.model;
            var lm = leafOverride ?? Mat(st.leaf, st.hex);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Environment/Trees/{model}.fbx");
            var t = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(t, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            t.name = model == "Arbusto" ? "Arbusto" : "Arvore";
            // mantem a rotacao/escala de eixo que o FBX do Blender traz (Z pra cima -> Y pra cima)
            t.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, hsh * 47 % 360, 0f) * src.transform.rotation);
            t.transform.localScale = src.transform.localScale * (0.9f + hsh % 5 * 0.06f);
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("Trunk") ? trunk : lm).ToArray();
            if (model == "Arbusto") return;
            var col = t.AddComponent<CapsuleCollider>();
            col.radius = 0.3f;
            col.height = 2.4f;
            col.direction = 2;                       // Z local do FBX = vertical no mundo
            col.center = new Vector3(0f, 0f, 1.2f);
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

        // Sombreado toon (Whiskers/Toon, ref. de estilo do video do rewind02); contorno so em personagens.
        static Material Mat(string name, string hex, float outline = 0f, bool painted = true)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Greybox")) AssetDatabase.CreateFolder("Assets", "Greybox");
                if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Greybox", "Materials");
                m = new Material(Shader.Find("Whiskers/Toon"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Whiskers/Toon");
            m.SetColor("_BaseColor", HexColor(hex));
            m.SetFloat("_OutlineWidth", outline);
            var (tex, scale, strength) = painted ? DetailFor(name) : default;
            if (tex != null)
            {
                // pintada a mao (Art/painted_textures.py) quando existe; senao a de relevo (Art/env_textures.py)
                var dir = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Painted/{tex}_Detail.png") != null
                    ? "Assets/Art/Textures/Painted/" : "Assets/Art/Environment/Textures/";
                m.SetTexture("_DetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}{tex}_Detail.png"));
                m.SetTexture("_DetailNormal", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}{tex}_Normal.png"));
                m.SetFloat("_DetailScale", scale);
                m.SetFloat("_DetailStrength", strength);
                m.SetFloat("_DetailSwap", name == "RoadAv" ? 1f : 0f);
                m.SetFloat("_WorldDetail", 1f);
                m.EnableKeyword("_WORLD_DETAIL");
            }
            else
            {
                m.SetFloat("_WorldDetail", 0f);
                m.DisableKeyword("_WORLD_DETAIL");
            }
            // Pincelada procedural por cima: forte onde nao ha textura de ambiente
            // (moveis, placas), leve onde ha (so quebra a repeticao do tiling).
            // Personagem (quem tem contorno) fica sem: textura ja assada do Blender.
            // ruido do PR #2: so variacao sutil por cima da textura pintada; forte so onde nao ha textura
            m.SetFloat("_PaintStrength", !painted || outline > 0f ? 0f : tex != null ? 0.1f : 0.55f);
            m.SetFloat("_PaintScale", 0.8f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Textura de ambiente de cada material (Art/env_textures.py), repetida pelo mundo em escala real.
        // scale = repeticoes por metro (cada textura cobre 1 a 4 m). Sem textura: cor lisa (moveis, gatos, placas).
        static (string tex, float scale, float strength) DetailFor(string name)
        {
            if (name is "Ground" or "Grama") return ("Grama", 0.25f, 1f);
            if (name.StartsWith("Road")) return ("Paralelepipedo", 0.3f, 0.75f);
            if (name == "Calcada") return ("Calcada", 0.45f, 0.6f);
            if (name is "Caminho" or "Pedra") return ("Caminho", 0.6f, 0.9f);
            if (name == "FloorWood") return ("Madeira", 0.5f, 0.8f);
            if (name == "FloorTile") return ("Ceramica", 0.55f, 0.7f);
            if (name == "Trunk") return ("Casca", 1f, 0.9f);
            if (name.StartsWith("Leaf") || name == "Canteiro") return ("Folhas", 0.7f, 0.8f);
            if (name.StartsWith("Roof"))
                return name is "RoofVet" or "RoofFarmacia" or "RoofPetShop" or "RoofLavanderia" or "RoofBarbearia"
                    ? ("Zinco", 0.5f, 0.8f) : ("Telha", 0.5f, 0.9f);
            if (name.StartsWith("WallCasa")) return (new[] { "Madeira", "Reboco", "Tijolo" }[(name[^1] - '0') % 3], 0.5f, 0.7f);
            if (name is "Wall" or "WallFlores" or "WallSorvete") return ("Madeira", 0.5f, 0.7f);
            if (name is "WallPadaria" or "WallLivraria" or "WallCafe" or "WallBarbearia") return ("Tijolo", 0.45f, 0.7f);
            if (name.StartsWith("Wall")) return ("Reboco", 0.5f, 0.8f);
            return (null, 0f, 0f);
        }

        static Material MatUnlit(string name, string hex)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", HexColor(hex));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color HexColor(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
