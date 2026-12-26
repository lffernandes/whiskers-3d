using System.Collections.Generic;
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
            Floresta(); Cidade();   // antes: a ilha e a cena que fica aberta no fim
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            treeShade.Clear(); LoadBoxes();
            Shape(new Vector3(0f, 0f, 1f), IslandRX, IslandRZ, PierHalf + 0.1f);

            // Paleta warm cozy do GDD §14.3 (sombra nunca preto puro).
            var ground = Mat("Ground", "#94C47A");
            var road = Mat("Road", "#B3ABA0");
            var wall = Mat("Wall", "#F4CB45");   // casa da Izzy: amarelo mostarda desbotado, o ponto mais amarelo do mapa
            var roof = Mat("Roof", "#B9593A");   // telha de barro
            var leaf = Mat("Leaf", "#8DBF7A");
            var trunk = Mat("Trunk", "#8A6A4F");
            var izzyMat = Mat("Izzy", "#F2EDE4", painted: false);   // personagens: textura assada no Blender, nunca repintar
            var hair = Mat("Hair", "#8E2A2A", painted: false);
            var catCalm = Mat("CatCalm", "#E39A4C", 0.012f, painted: false);
            var catCurious = Mat("CatCurious", "#6E6E78", 0.012f, painted: false);

            var sun = Sun();
            Town(ground, road, wall, roof, leaf, trunk);

            // o jogo sempre comeca dentro de casa: logo depois da porta, virada pra sala
            var izzy = Player(izzyHouse.TransformPoint(new Vector3(-0.1f, Ground2 + 0.02f, -1.2f)), izzyMat, hair, izzyHouse.eulerAngles.y);
            Grass(izzy.transform);

            // Mel tem tutora procurando no Whiskbook; Fumaca nao (testa foto do gato errado).
            // Mel chega suja e doente: banho no pet shop e consulta no veterinario antes da foto valer (GDD §9.1 Dia 2).
            var mel = Cat("Mel", catCalm, melSpawn, StreetCat.Temperament.Calm).GetComponent<StreetCat>();
            mel.id = "mel";
            mel.dirt = Dirt.Pesada;
            mel.sick = true;
            // Fumaca e' gato noturno: so aparece a noite (o tempo muda o que da pra fazer, GDD §1.5).
            var fumaca = Cat("Fumaça", catCurious, fumacaSpawn, StreetCat.Temperament.Curious);
            var avail = fumaca.AddComponent<PeriodAvailability>();
            avail.manha = false;
            avail.tarde = false;
            // Fumaca tem so um arranhao: da pra tratar com a cura leve da mochila, com ela fora da caixa.
            fumaca.GetComponent<StreetCat>().id = "fumaca";
            fumaca.GetComponent<StreetCat>().injury = Injury.Leve;
            fumaca.GetComponent<StreetCat>().dirt = Dirt.Leve;   // banho e curativo dela da pra fazer em casa

            var home = new GameObject("Cama da Izzy").AddComponent<Home>();
            // Dormir: na beira da cama, no quarto de cima; o +z e o lado pra onde ela senta virada
            home.transform.SetPositionAndRotation(izzyHouse.TransformPoint(new Vector3(-0.42f, Floor2, 3.9f)), izzyHouse.rotation * Quaternion.Euler(0f, 90f, 0f));
            home.radius = 1.2f;
            home.promptHeight = 1.1f;
            home.bed = izzyHouse.Find("Andar de cima/Cama base").GetComponent<Collider>();
            home.pillow = izzyHouse.TransformPoint(new Vector3(-1.0f, Floor2 + 0.6f, 4.72f)); home.feet = izzyHouse.TransformPoint(new Vector3(-1.0f, Floor2 + 0.6f, 3.35f));

            var time = new GameObject("GameTime").AddComponent<GameTime>();
            time.sun = sun;

            var follow = Eye(izzy.transform);
            follow.horizonZone = horizonZone;
            follow.horizonYaw = Mathf.Atan2(pierDir.x, pierDir.z) * Mathf.Rad2Deg;

            // Os 4 gatos da Izzy no quintal (Art/PrototypeV6/cat_v6_build.py). Sem modelo ainda, o gato fica de fora.
            foreach (var n in new[] { "Theo", "Gael", "Heitor", "Graveto" })
                HouseCatAt(n, izzyYard);
            IslandAtlas();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Whiskers.EditorTools.TitleSceneBuilder.List();
            Debug.Log($"[Greybox] Cena salva em {ScenePath}");
        }

        static void DonaCida(Transform house)
        {
            // Dona Cida no portao de casa, do lado de fora da cerca; o fio vermelho se desenrola quando a entrega abre.
            var cida = Character("Dona Cida", Mat("Owner", "#7FA6C9", 0.012f, painted: false), house.TransformPoint(new Vector3(-1.25f, 0f, -D / 2 - 2.15f)), 0.35f, 1.6f);   // ao lado do portao, sem bloquear a entrada
            cida.transform.rotation = house.rotation * Quaternion.Euler(0f, 180f, 0f);
            // modelo v3 (Art/izzy_v3_build.py, CHAR=cida) no lugar da capsula, mesmo esqueleto e idle da Izzy
            var cidaFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/V3/Cida/Cida_V3.fbx");
            if (cidaFbx != null)
            {
                var cbody = cida.transform.Find("Body");
                foreach (Transform c in cbody.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
                var art = (GameObject)PrefabUtility.InstantiatePrefab(cidaFbx, cbody);
                art.name = "Cida_Modelo";
                AttachAnimator(art);
                var cm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/V3/Cida/Cida_V3.mat");
                foreach (var r in art.GetComponentsInChildren<Renderer>()) r.sharedMaterial = cm;
            }
            var tutor = cida.AddComponent<Tutor>();
            tutor.tutorName = "Dona Cida";
            tutor.catName = "Mel";
            var fio = Child(cida.transform, "Fio vermelho"); fio.localPosition = new Vector3(0.62f, 0f, 0.25f);
            var trilha = fio.gameObject.AddComponent<YarnTrail>();
            trilha.ball = Ball(fio, "Novelo", Mat("FioVermelho", "#C23A33", painted: false), new Vector3(0f, 0.15f, 0f), 0.3f).transform;
            trilha.ball.gameObject.SetActive(false);
        }

        static Light Sun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = HexColor("#FFE9C7");
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = HexColor("#9C93A8");
            return sun;
        }

        /// <summary>A Izzy com tudo o que ela leva pra qualquer cena, a lanterna e a interface.</summary>
        static GameObject Player(Vector3 spawn, Material izzyMat, Material hair, float yaw)
        {
            var izzy = Character("Izzy", izzyMat, spawn, 0.35f, 1.7f);
            izzy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // Modelo da Izzy feito no Blender (Art/izzy_v4_build.py); sem ele, fica a capsula cinza.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(IzzyAnimSetup.ModelPath);
            var izzyBody = izzy.transform.Find("Body");
            if (model != null)
            {
                for (int i = izzyBody.childCount - 1; i >= 0; i--) Object.DestroyImmediate(izzyBody.GetChild(i).gameObject);
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
                art.name = "Izzy_Modelo";
                art.transform.SetParent(izzyBody, false);
                AttachAnimator(art);
                IzzyAnimSetup.Dress(art);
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
            cc.height = 1.7f;
            cc.center = new Vector3(0f, cc.height / 2f + cc.skinWidth, 0f);   // a folga da capsula fica embaixo dela: sem isso ela anda 8 cm acima do chao
            cc.radius = 0.35f;
            izzy.AddComponent<Izzy>();
            izzy.AddComponent<Footsteps>();
            KickUp(izzy);
            izzy.AddComponent<PhotoMode>();
            izzy.AddComponent<ViewMode>();
            izzy.AddComponent<Whiskbook>();
            izzy.AddComponent<CareMenu>();
            var inv = izzy.AddComponent<Inventory>();
            izzy.AddComponent<Interactions>();
            izzy.AddComponent<InteractionWheel>();
            inv.carrierModel = CarrierOn(izzy);

            // Interface (UI Toolkit): um painel so; cada sistema monta a sua parte nele.
            var ui = new GameObject("UI").AddComponent<UnityEngine.UIElements.UIDocument>();
            ui.panelSettings = Whiskers.EditorTools.UiSetup.Ensure();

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
            return izzy;
        }

        static TopDownCamera Eye(Transform izzy)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;   // perspectiva de verdade: fundo encolhe, frente ganha presenca (34 achatava a cena)
            cam.clearFlags = CameraClearFlags.Skybox;
            WarmVignette(cam);
            var skyPath = $"{MatDir}/Ceu.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null) { sky = new Material(Shader.Find("Whiskers/Sky")); AssetDatabase.CreateAsset(sky, skyPath); }
            RenderSettings.skybox = sky;
            cam.backgroundColor = HexColor("#BFE3E8");
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<TopDownCamera>();
            follow.veilShader = Shader.Find("Whiskers/Veil");
            follow.target = izzy;
            cam.farClipPlane = 1200f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 420f;
            RenderSettings.fogColor = Color.Lerp(HexColor("#BFE3E8"), Color.white, 0.3f);
            camGo.transform.SetPositionAndRotation(izzy.position + Quaternion.Euler(follow.pitch, 0f, 0f) * Vector3.back * follow.distance, Quaternion.Euler(follow.pitch, 0f, 0f));
            return follow;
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
            if (anim.isHuman && art.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Skirt")))
                art.AddComponent<Skirt>();   // casaco abre com as pernas
            // Ossos Hair_* (Art/izzy_rig_build.py) balancam com mola.
            if (anim.isHuman && art.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("Hair")))
                TuneHair(art.AddComponent<HairSpring>(), anim);
        }

        // Cabelo pesado e macio: acompanha a cabeca, atrasa no tranco, passa do ponto uma vez e assenta.
        public static void TuneHair(HairSpring h, Animator anim)
        {
            h.head = anim.GetBoneTransform(HumanBodyBones.Head);
            h.stiffness = 0.12f; h.tipStiffness = 0.6f; h.damping = 0.34f; h.air = 0.14f; h.fullLength = 0.2f; h.hang = 0.6f; h.cling = 0.3f;
            h.maxAngleRoot = 20f; h.maxAngleTip = 30f; h.maxSpeed = 3f;   // tres ossos por mecha: o limite soma
        }

        // Vinheta quente e suave (luz quente, etapa 4): cantos levemente mais escuros e quentes, como borda de papel.
        // shortcut: pos-processo liga um passo de tela cheia; medir no celular/Switch e desligar la se pesar
        static void WarmVignette(Camera cam)
        {
            const string path = "Assets/Greybox/LuzQuente.asset";
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            if (!profile.TryGet(out UnityEngine.Rendering.Universal.Vignette v)) v = profile.Add<UnityEngine.Rendering.Universal.Vignette>(true);
            v.color.Override(new Color(0.36f, 0.22f, 0.16f));
            v.intensity.Override(0.22f);
            v.smoothness.Override(0.5f);
            // brilho so acima do branco (janela, lampada); a forca de cada periodo fica no Look
            if (!profile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)) bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(false);
            bloom.active = true; bloom.threshold.Override(1.08f); bloom.scatter.Override(0.55f); bloom.clamp.Override(3f); bloom.tint.Override(HexColor("#FFE3B8")); bloom.intensity.Override(0f);
            bloom.downscale.Override(UnityEngine.Rendering.Universal.BloomDownscaleMode.Half); bloom.maxIterations.Override(5);
            if (!profile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments ca)) ca = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(false);
            ca.active = true; ca.saturation.Override(0f); ca.contrast.Override(0f);
            if (!profile.TryGet(out UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights smh)) smh = profile.Add<UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights>(false);
            smh.active = true; smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f)); smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            if (!profile.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dof)) dof = profile.Add<UnityEngine.Rendering.Universal.DepthOfField>(false);
            dof.active = false; dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(60f); dof.gaussianEnd.Override(90f); dof.gaussianMaxRadius.Override(1f); dof.highQualitySampling.Override(false);
            profile.components.RemoveAll(c => c == null);   // a vinheta antiga nunca foi gravada dentro do arquivo: sobrava um vazio
            foreach (var c in profile.components) if (!AssetDatabase.Contains(c)) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            var vol = new GameObject("Luz Quente").AddComponent<UnityEngine.Rendering.Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            vol.gameObject.AddComponent<Look>();
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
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

        // Gato da casa: mesmo modelo/animacao dos gatos de rua, mas so passeia no quintal (HouseCat), nao e' resgatavel.
        static HouseCat HouseCatAt(string name, Bounds yard, string modelName = null)
        {
            modelName ??= name;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CatSetup.Dir}/{modelName}.fbx");
            if (model == null) { Debug.LogWarning($"[Greybox] sem modelo do {modelName} (rodar Art/PrototypeV6/cat_v6_build.py)"); return null; }
            int k = name.Length;
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(yard.center + new Vector3((k % 3 - 1) * 1.2f, 0f, (k % 2 - 0.5f) * 1.4f), Quaternion.Euler(0f, k * 70f, 0f));
            var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
            art.name = name + "_Modelo";
            art.transform.SetParent(root.transform, false);
            var anim = art.GetComponent<Animator>(); if (anim == null) anim = art.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CatSetup.ControllerPath);
            anim.applyRootMotion = false;
            var toon = AssetDatabase.LoadAssetAtPath<Material>(CatSetup.MaterialPath(modelName));
            if (toon != null)
                foreach (var r in art.GetComponentsInChildren<Renderer>()) r.sharedMaterial = toon;
            var tail = art.AddComponent<HairSpring>();
            tail.bonePrefix = "Tail";
            tail.followAnimation = true;
            tail.headRadius = 0f;
            tail.stiffness = 0.25f; tail.wind = 0f; tail.floorRadius = Girth(root.transform, "Tail_2", "Tail_3", "Tail_4");
            var fur = art.AddComponent<HairSpring>();
            fur.bonePrefix = "Fur";
            fur.followAnimation = true;
            fur.headRadius = 0f;
            fur.stiffness = 0.2f; fur.tipStiffness = 0.55f; fur.damping = 0.22f;   // tufo balanca e assenta (22/12: era duro demais)
            fur.gravity = 0.6f; fur.maxAngleRoot = 18f; fur.maxAngleTip = 34f; fur.wind = 0.35f;
            root.AddComponent<CatAnimator>();
            Measure(root);
            var hc = root.AddComponent<HouseCat>();
            hc.yard = yard;
            root.AddComponent<Viewable>().title = name;
            return hc;
        }

        static void Measure(GameObject cat)
        {
            var body = cat.AddComponent<CatBody>();
            body.girth = Girth(cat.transform, "hips", "spine", "chest");
        }

        // Meia largura da malha nesses ossos: o Rei e bem mais largo que a Mel.
        static float Girth(Transform cat, params string[] bones)
        {
            var r = cat.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = r.sharedMesh;
            var weights = mesh.boneWeights;
            var verts = mesh.vertices;
            float max = 0f;
            for (int i = 0; i < verts.Length; i++)
            {
                int b = weights[i].boneIndex0;
                if (bones.Contains(r.bones[b].name))
                    max = Mathf.Max(max, Mathf.Abs(cat.InverseTransformPoint(r.bones[b].TransformPoint(mesh.bindposes[b].MultiplyPoint(verts[i]))).x));
            }
            return max;
        }

        static GameObject Cat(string name, Material m, Vector3 pos, StreetCat.Temperament t)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            // Gato cozy feito no Blender (Art/PrototypeV6/cat_v6_build.py), se existir; senao caixas cinza.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CatSetup.Dir}/{name}.fbx");
            if (model != null)
            {
                var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
                art.name = name + "_Modelo";
                art.transform.SetParent(root.transform, false);
                var anim = art.GetComponent<Animator>(); if (anim == null) anim = art.AddComponent<Animator>();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CatSetup.ControllerPath);
                anim.applyRootMotion = false;
                var toon = AssetDatabase.LoadAssetAtPath<Material>(CatSetup.MaterialPath(name));
                if (toon != null)
                    foreach (var r in art.GetComponentsInChildren<Renderer>()) r.sharedMaterial = toon;
                var tail = art.AddComponent<HairSpring>();
                tail.bonePrefix = "Tail";
                tail.followAnimation = true;
                tail.headRadius = 0f;
                tail.stiffness = 0.25f; tail.wind = 0f; tail.floorRadius = Girth(root.transform, "Tail_2", "Tail_3", "Tail_4");
                var fur = art.AddComponent<HairSpring>();
                fur.bonePrefix = "Fur";
                fur.followAnimation = true;
                fur.headRadius = 0f;
                fur.stiffness = 0.2f; fur.tipStiffness = 0.55f; fur.damping = 0.22f;   // tufo balanca e assenta (22/12: era duro demais)
                fur.gravity = 0.6f; fur.maxAngleRoot = 18f; fur.maxAngleTip = 34f; fur.wind = 0.35f;
                root.AddComponent<CatAnimator>();
                Measure(root);
                var c = root.AddComponent<StreetCat>();
                c.catName = name;
                c.temperament = t;
                root.AddComponent<Viewable>();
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

        static GameObject Tree(Vector3 pos, Material trunk, Material leaf, string model = null, Material leafOverride = null)
        {
            // nunca em cima da calcada: a copa (ou a moita) inteira fica fora dela
            pos = AwayFromStreet(pos, model == "Arbusto" ? 0.8f : 2.3f);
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
            // copias "VC": a copa e o tronco trazem sombra/luz pintadas no vertice (Art/trees_build.py)
            var vcLeaf = WithVertexColor(lm);
            var cards = LeafCards(vcLeaf, model == "Arvore_Pinheiro" ? "Pinho" : "Raminho");
            var vcTrunk = trunk != null ? WithVertexColor(trunk) : null;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("Trunk") ? vcTrunk
                                                                 : m != null && m.name.StartsWith("LeafCard") ? cards : vcLeaf).ToArray();
            if (model == "Arbusto") return t;
            var leafColor = lm.GetColor("_BaseColor");
            bool flowering = model == "Arvore_Florida";
            FallingLeaves(t.transform, pos, leafColor, flowering ? 0.7f : 0.3f);
            FallenLeaves(t.transform, pos, leafColor, hsh, flowering ? 18 : 11);
            treeShade.Add(new Vector3(pos.x, pos.z, 1.9f));
            var col = t.AddComponent<CapsuleCollider>();
            col.radius = 0.3f;
            col.height = 2.4f;
            col.direction = 2;                       // Z local do FBX = vertical no mundo
            col.center = new Vector3(0f, 0f, 1.2f);
            return t;
        }

        static readonly List<Vector3> treeShade = new();
        static IList<Via> streetVias;   // rua + trilha do pier, definidas no Town()

        // Empurra o ponto pra longe da borda da calcada ate ter "need" metros de folga.
        static Vector3 AwayFromStreet(Vector3 pos, float need)
        {
            if (streetVias == null) return pos;
            for (int it = 0; it < 12; it++)
            {
                Via worst = null; float c = float.MaxValue;
                foreach (var v in streetVias) { float d = v.Dist(pos) - v.edge; if (d < c) { c = d; worst = v; } }
                if (worst == null || c >= need) break;
                const float e = 0.05f;
                var g = new Vector3(worst.Dist(pos + Vector3.right * e) - worst.Dist(pos - Vector3.right * e), 0f,
                                    worst.Dist(pos + Vector3.forward * e) - worst.Dist(pos - Vector3.forward * e));
                if (g.sqrMagnitude < 1e-8f) g = Vector3.right;
                pos += g.normalized * (need - c + 0.05f);
            }
            return pos;
        }

        // Coqueiros e palmeiras na areia, inclinados pro mar (o FBX inclina em +X).
        static GameObject Palm(Vector3 pos, Vector3 seaward, bool coqueiro)
        {
            string model = coqueiro ? "Coqueiro" : "Palmeira";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Environment/Trees/{model}.fbx");
            var t = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(t, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            t.name = "Palmeira";
            float yaw = Mathf.Atan2(-seaward.z, seaward.x) * Mathf.Rad2Deg;
            int hsh = Mathf.Abs(Mathf.RoundToInt(pos.x * 7.3f + pos.z * 13.7f));
            t.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw + (hsh % 41 - 20), 0f) * src.transform.rotation);
            t.transform.localScale = src.transform.localScale * (0.85f + hsh % 7 * 0.05f);
            var trunk = WithVertexColor(Mat("TroncoPalma", "#A88A68"));
            var leaves = LeafCards(WithVertexColor(Mat("LeafPalma", "#7FB35C")), "Palma");
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("LeafCard") ? leaves : trunk).ToArray();
            var col = t.AddComponent<CapsuleCollider>();
            col.radius = 0.25f;
            col.height = 3f;
            col.direction = 2;
            col.center = new Vector3(0f, 0f, 1.5f);
            return t;
        }   // (x, z, raio): grama mais rala embaixo da copa

        static Material WithVertexColor(Material m, bool wind = true)
        {
            string path = $"{MatDir}/{m.name} VC.mat";
            var vc = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (vc == null) { vc = new Material(m); AssetDatabase.CreateAsset(vc, path); }
            vc.CopyPropertiesFromMaterial(m);
            vc.shaderKeywords = m.shaderKeywords;
            vc.EnableKeyword("_VERTEX_COLOR");
            vc.SetFloat("_VertexColor", 1f);
            vc.SetFloat("_Wind", wind ? 1f : 0f);
            EditorUtility.SetDirty(vc);
            return vc;
        }

        // Raminhos da copa: mesma cor/vento da folha, textura de raminho recortada pelo alfa, dos dois lados.
        static Material LeafCards(Material vcLeaf, string texName = "Raminho")
        {
            string tex = $"Assets/Art/Textures/{texName}.png";
            if (AssetImporter.GetAtPath(tex) is TextureImporter ti && !ti.mipMapsPreserveCoverage)
            {
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;   // de longe o raminho nao emagrece ate sumir
                ti.alphaTestReferenceValue = 0.45f;
                ti.SaveAndReimport();
            }
            string path = $"{MatDir}/{vcLeaf.name.Replace(" VC", "")} {texName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(vcLeaf); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(vcLeaf);
            m.shaderKeywords = vcLeaf.shaderKeywords;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            m.SetFloat("_Cutoff", 0.45f);
            m.SetFloat("_AlphaClip", 1f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.DisableKeyword("_WORLD_DETAIL");   // as folhas ja estao no raminho
            m.SetFloat("_WorldDetail", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Folha (particula e chao): Particles/Simple Lit recortada, multiplica pela cor do vertice/particula.
        static Material LeafMat()
        {
            string path = $"{MatDir}/Folha.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Folha.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);   // dos dois lados
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // Poucas folhas soltando da copa, girando e balancando ate o chao. A Unity nao simula fora da tela.
        static void FallingLeaves(Transform tree, Vector3 pos, Color c, float rate)
        {
            var go = new GameObject("Folhas caindo");
            go.transform.SetParent(tree, false);
            go.transform.SetPositionAndRotation(pos + Vector3.up * 3.1f, Quaternion.identity);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 7.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.2f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(c * 0.85f, Color.Lerp(c, new Color(0.85f, 0.62f, 0.3f), 0.35f));
            main.maxParticles = 6;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 1.2f;
            sh.radiusThickness = 0.2f;   // so da casca da copa
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.5f, -0.38f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var noise = ps.noise;   // balanco de folha: vai e volta de lado
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.25f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
            rot.y = new ParticleSystem.MinMaxCurve(-1f, 1f);
            rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var size = ps.sizeOverLifetime;   // some no fim (ja perto do chao), sem estalo
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.1f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = LeafMat();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            pr.alignment = ParticleSystemRenderSpace.Local;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        // Folhas ja caidas em volta do tronco: uma malha so por arvore (vira um lote estatico com as outras).
        static void FallenLeaves(Transform tree, Vector3 pos, Color c, int seed, int n)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols = new List<Color>(); var tris = new List<int>();
            var dry = new Color(0.8f, 0.58f, 0.3f);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = Mathf.Sqrt(R(0.12f, 1f)) * 2f + 0.35f;
                var p = new Vector3(Mathf.Cos(a) * d, 0.03f + i * 0.0015f, Mathf.Sin(a) * d);
                var rot = Quaternion.Euler(R(-8f, 8f), R(0f, 360f), R(-8f, 8f));
                float s = R(0.22f, 0.32f) * 0.5f;
                var col = Color.Lerp(c, dry, R(0.35f, 0.9f)) * R(0.9f, 1.15f);   // caida = mais seca
                col.a = 1f;
                int b0 = verts.Count;
                foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                {
                    verts.Add(p + rot * new Vector3(x * s, 0f, z * s));
                    uvs.Add(new Vector2((x + 1) / 2, (z + 1) / 2));
                    cols.Add(col);
                }
                tris.AddRange(new[] { b0, b0 + 2, b0 + 1, b0 + 1, b0 + 2, b0 + 3 });
            }
            var mesh = new Mesh { name = "Folhas caidas" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Folhas caidas");
            go.transform.SetParent(tree, false);
            go.transform.SetPositionAndRotation(new Vector3(pos.x, 0f, pos.z), Quaternion.identity);
            go.transform.localScale = new Vector3(1f / tree.lossyScale.x, 1f / tree.lossyScale.y, 1f / tree.lossyScale.z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = LeafMat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
        const string SandHex = "#EBD9B0";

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
                m.SetFloat("_DetailNormalScale", tex switch { "Tijolo" => 0.45f, "Reboco" => 0.6f, "Madeira" => 0.7f, _ => 1f });   // parede pintada, nao rocha: relevo so sugerido
                m.SetFloat("_DetailSwap", name == "RoadAv" ? 1f : 0f);
                m.SetFloat("_JointShade", tex == "Calcada" ? 1f : 0f);   // so ela traz a altura no alfa
                // cada peca no seu tom (Art/pecas.py). Tabua: sorteia so atravessado, senao ela mudaria de cor no meio
                m.SetTexture("_PieceMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}{tex}_Pecas.png"));
                m.SetVector("_PieceCell", tex switch { "Madeira" or "Assoalho" => new Vector4(0f, 1f), "Deck" => new Vector4(1f, 0f), _ => new Vector4(1f, 1f) });
                m.SetFloat("_WorldDetail", 1f);
                m.EnableKeyword("_WORLD_DETAIL");
            }
            else
            {
                m.SetFloat("_WorldDetail", 0f);
                m.DisableKeyword("_WORLD_DETAIL");
            }
            var (tone, size) = !painted || outline > 0f ? default : PieceFor(name, tex);
            m.SetFloat("_PieceTone", tone); m.SetFloat("_PieceSize", size);
            var (sheen, cut) = SheenFor(name);
            m.SetFloat("_Sheen", sheen); m.SetFloat("_SheenCut", cut);
            // Chao da ilha: grama que vira areia (uv.x = quanto de areia) na beira da praia e na trilha
            if (name is "Ground" or "Road" or "Calcada" or "MeioFio")   // rua e calcada: areia por cima nas pontas da praia
            {
                m.EnableKeyword("_SAND_BLEND");
                m.SetFloat("_SandBlend", 1f);
                m.SetTexture("_SandMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Painted/Areia_Detail.png"));
                m.SetColor("_SandColor", HexColor(SandHex));
                m.SetFloat("_SandScale", 0.5f);   // igual ao material Areia: emenda sem costura
            }
            // Sombra lilas (identidade), mas de parede: a padrao, forte, deixava reboco creme roxo na sombra
            if (name.StartsWith("Wall") || name.StartsWith("Parede") || name.StartsWith("Barra") || name.StartsWith("Vidro") || name is "Caixilho" or "Placa" or "Embasamento" or "FarolBranco" or "ToldoClaro" or "CalcadaLoja")
                m.SetColor("_ShadowColor", HexColor("#CDBCCB"));
            // Pincelada procedural por cima: forte onde nao ha textura de ambiente
            // (moveis, placas), leve onde ha (so quebra a repeticao do tiling).
            // Personagem (quem tem contorno) fica sem: textura ja assada do Blender.
            // ruido do PR #2: so variacao sutil por cima da textura pintada; forte so onde nao ha textura
            m.SetFloat("_PaintStrength", !painted || outline > 0f ? 0f : tex != null ? 0.1f : 0.55f);
            m.SetFloat("_PaintScale", 0.8f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Variacao por peca: quanto o tom muda e, sem mapa de pecas, de quantos em quantos metros. Personagem nunca.
        static (float tone, float size) PieceFor(string name, string tex)
        {
            if (name.StartsWith("Leaf") || name == "Trunk" || name.StartsWith("Trunk ")) return (0.16f, 2.6f);
            if (name is "Vaso" or "Canteiro") return (0.2f, 0.9f);
            return tex switch
            {
                "Telha" => (0.17f, 0f), "Tijolo" => (0.10f, 0f), "Calcada" => (0.10f, 0f), "Caminho" => (0.13f, 0f), "Paralelepipedo" => (0.12f, 0f),
                "Madeira" => (0.09f, 0f), "Assoalho" => (0.08f, 0f), "Deck" => (0.11f, 0f), _ => (0f, 0f),
            };
        }

        // Brilho fosco: so o que e polido de verdade. Parede, madeira, pano, planta, personagem e gato ficam foscos (0).
        static (float sheen, float cut) SheenFor(string name) => name switch
        {
            "Pole" or "FarolFerro" or "IlhaFerro" or "MarFerro" or "IntFerro" => (0.10f, 0.93f),
            "IntMetal" or "IntLatao" or "Latao" or "Prop_Metal" or "Bronze" => (0.22f, 0.93f),
            "Cobre" or "PracaCobre" => (0.14f, 0.92f),
            "FloorTile" or "BarraVet" or "BarraMercado" or "IntLouca" or "Prop_Pote" => (0.12f, 0.95f),
            _ => (0f, 0.93f),
        };

        // Textura de ambiente de cada material (Art/env_textures.py), repetida pelo mundo em escala real.
        // scale = repeticoes por metro (cada textura cobre 1 a 4 m). Sem textura: cor lisa (moveis, gatos, placas).
        // Pedra/madeira/metal: fotos CC0 do Poly Haven (cobblestone_floor_08, grey_stone_path, brown_planks_09,
        // old_planks_02, old_wood_floor, green_metal_rust, corrugated_iron_02) em cinza, pintadas (kuwahara) e
        // centradas em 0.5: so variam o tom da cor da paleta (docs/ferramentas-externas.md, passo 4).
        static (string tex, float scale, float strength) DetailFor(string name)
        {
            if (name is "Pole" or "FarolFerro") return ("Metal", 1.2f, 0.7f);
            if (name is "Ground" or "Grama") return ("Grama", 0.25f, 1f);
            if (name.StartsWith("Road")) return ("Paralelepipedo", 0.3f, 0.75f);
            if (name is "Calcada" or "CalcadaLoja") return ("Calcada", 0.45f, 0.6f);
            if (name is "Embasamento" or "LajeTelhado") return ("Reboco", 0.6f, 0.9f);
            if (name is "BarraVet" or "BarraMercado") return ("Ceramica", 0.9f, 0.7f);
            if (name is "BarraPet" or "BarraCida" || name.StartsWith("Porta") || name.StartsWith("Veneziana")) return ("Madeira", 0.8f, 0.45f);
            if (name is "Counter" or "Shelf" or "Banco" or "MesaCafe") return ("Madeira", 0.7f, 0.55f);
            if (name is "IntCarvalho" or "IntMel" or "IntNogal") return ("Madeira", 0.9f, 0.5f);
            if (name is "IntSalvia" or "IntCreme") return ("Reboco", 1.2f, 0.4f);   // movel pintado a mao
            if (name.StartsWith("IntPano") || name.StartsWith("Tapete") || name is "SofaCasa" or "ColchaIzzy" or "IntPoltrona") return ("Tecido", 1.4f, 0.7f);
            if (name is "IntVime" or "IntSisal") return ("Tecido", 2.2f, 1f);
            if (name == "ChamineTijolo") return ("Tijolo", 0.7f, 0.6f);
            if (name == "MeioFio") return ("Caminho", 0.6f, 0.9f);   // mesma pedra do caminho das casas
            if (name is "Caminho" or "Pedra") return ("Caminho", 0.6f, 0.9f);
            if (name == "Areia") return ("Areia", 0.5f, 1f);
            if (name == "Rocha") return ("Reboco", 0.9f, 0.6f);
            if (name == "Cobre") return ("Patina", 1.6f, 1f);
            if (name == "PedraFonte") return ("Reboco", 0.8f, 0.7f);
            if (name == "PisoPier") return ("Deck", 0.28f, 0.85f);
            if (name is "FarolBranco" or "FarolVermelho") return ("Reboco", 0.7f, 0.8f);
            if (name == "FarolTelhado") return ("Telha", 0.8f, 0.9f);
                        if (name == "Morro") return ("Folhagem", 0.06f, 0.9f);   // de longe: mata
            if (name is "MarMadeira" or "MarEscura") return ("Madeira", 0.6f, 0.6f);   // veleiros; o casco do barco da viagem e pintado
            if (name is "Cerca" or "Caixote") return ("Madeira", 0.8f, 0.7f);
            if (name is "FloorWood" or "FloorTerreo" or "FloorQuarto") return ("Assoalho", 0.5f, 0.8f);
            if (name.StartsWith("CasaMadeira")) return ("Madeira", 0.8f, 0.6f);
            if (name is "ParedeSala" or "ParedeQuarto") return ("Reboco", 0.5f, 0.45f);
            if (name == "FloorTile") return ("Ceramica", 0.55f, 0.7f);
            if (name == "Trunk") return ("Casca", 1f, 0.9f);
            if (name.StartsWith("Leaf")) return ("Folhagem", 0.32f, 0.85f);   // folhas de ~15 cm
            if (name == "Canteiro") return ("Folhas", 0.7f, 0.8f);
            if (name.StartsWith("Roof"))
                return name is "RoofVet" or "RoofFarmacia" or "RoofPetShop" or "RoofLavanderia" or "RoofBarbearia"
                    ? ("Zinco", 0.5f, 0.8f) : ("Telha", 0.5f, 0.9f);
            if (name.StartsWith("WallCasa")) return (new[] { "Madeira", "Reboco", "Tijolo" }[(name[^1] - '0') % 3], 0.5f, 0.5f);
            if (name is "WallFlores" or "WallSorvete") return ("Madeira", 0.5f, 0.7f);   // "Wall" (casa da Izzy) cai no reboco liso da referencia
            if (name is "WallPadaria" or "WallLivraria" or "WallCafe" or "WallBarbearia") return ("Tijolo", 0.6f, 0.5f);
            if (name.StartsWith("Wall")) return ("Reboco", 0.5f, 0.8f);
            return (null, 0f, 0f);
        }

        static Material MatUnlit(string name, string hex)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Whiskers/Glow"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Whiskers/Glow");
            m.SetColor("_BaseColor", HexColor(hex));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color HexColor(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
