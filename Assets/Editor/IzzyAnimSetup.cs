using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Configura a Universal Animation Library (Quaternius, CC0) como Humanoid e monta o Animator da Izzy.
    // Qualquer modelo Humanoid (a Izzy do Blender) reaproveita essas animacoes por retarget.
    public static class IzzyAnimSetup
    {
        public const string LibraryPath = "Assets/ThirdParty/Quaternius/UAL/AnimationLibrary_Unity_Standard.fbx";
        public const string ControllerPath = "Assets/Art/Izzy/Izzy.controller";
        /// <summary>Modelo da Izzy em uso no jogo (Art/izzy_v4_build.py). A v3 continua em Assets/Art/V3/Izzy: trocar aqui volta pra ela.</summary>
        public const string ModelPath = "Assets/Art/V4/Izzy/Izzy_V4.fbx";
        public const string IzzyRigPath = "Assets/Art/Izzy/Izzy_Rig.fbx";
        public const string MaterialPath = "Assets/Art/Izzy/Izzy_Cozy.mat";
        const string AlbedoPath = "Assets/Art/Izzy/Textures/Izzy_Albedo.png";
        const string NormalPath = "Assets/Art/Izzy/Textures/Izzy_Normal.png";

        [MenuItem("Whiskers/Setup Animacoes Izzy")]
        public static void Run()
        {
            ConfigureHumanoid(LibraryPath, isLibrary: true);
            if (AssetImporter.GetAtPath(IzzyRigPath) != null) ConfigureHumanoid(IzzyRigPath, isLibrary: false);
            IzzyGaits.Build();
            BuildActions();
            BuildController();
            BuildMaterial();
            Debug.Log("[IzzyAnim] biblioteca Humanoid + controller prontos.");
        }

        static readonly string[] Extra = { "Hair", "Skirt", "Face", "Encaixe" };   // ossos nossos, fora do mapa humano

        /// <summary>Import e materiais da Izzy v4: corpo com contorno, tracos do rosto sem (miudeza com contorno vira rabisco).</summary>
        [MenuItem("Whiskers/Setup Izzy v4")]
        public static void SetupModel() => SetupModel(ModelPath, "Izzy");

        public const string DwellerPath = "Assets/Art/V4/Morador/Morador_V4.fbx";
        [MenuItem("Whiskers/Setup Morador")]
        public static void SetupDweller() => SetupModel(DwellerPath, "Morador");

        static void SetupModel(string model, string who)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(model);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.importBlendShapes = true;
            imp.importBlendShapeNormals = ModelImporterNormals.None;   // o relevo do rosto e miudo: a normal de repouso serve
            imp.maxBonesPerVertex = 4;
            ConfigureHumanoid(model, isLibrary: false);
            string dir = System.IO.Path.GetDirectoryName(model).Replace('\\', '/');
            foreach (var n in new[] { $"{who}_V4", $"{who}_V4_Rosto" })
            {
                string path = $"{dir}/{n}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/V3/Izzy/Izzy_V3.mat")); AssetDatabase.CreateAsset(m, path); }
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/Textures/{who}_Albedo.png"));
                m.SetFloat("_OutlineWidth", n.EndsWith("Rosto") ? 0f : 0.006f);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[IzzyAnim] " + who + " v4 configurado.");
        }

        static readonly float[] Heights = { 0.55f, 0.15f };

        /// <summary>Material certo pra cada parte do modelo, pelo nome que veio do Blender.</summary>
        public static void Dress(GameObject art, string model = ModelPath)
        {
            string dir = System.IO.Path.GetDirectoryName(model).Replace('\\', '/');
            foreach (var r in art.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>($"{dir}/{m.name}.mat") ?? m).ToArray();
            // Troca pela altura dela na tela (x lodBias do perfil; PC = 2). No jogo ela tem ~19%: LOD1. Foto e conversa de perto: LOD0.
            // O ultimo nivel vai ate 0: ela nunca some.
            var skins = art.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
            if (skins.Length < 2) return;
            var group = art.GetComponent<LODGroup>() ?? art.AddComponent<LODGroup>();
            group.SetLODs(skins.Select((r, i) => new LOD(i < Heights.Length && i < skins.Length - 1 ? Heights[i] : 0f, new Renderer[] { r })).ToArray());
            group.RecalculateBounds();
        }

        // Humanoid com avatar proprio; na biblioteca, clipes *_Loop em loop e nomes sem o prefixo "Rig|".
        public static void ConfigureHumanoid(string path, bool isLibrary)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = isLibrary;
            if (!isLibrary) imp.humanDescription = new HumanDescription();   // mapeia do zero: o mapa salvo apontava pra osso que mudou de nome
            imp.SaveAndReimport();
            if (!isLibrary)
            {
                // o mapeamento automatico as vezes pega osso de cabelo como olho/mandibula: osso de mola nunca e corpo
                var hd = imp.humanDescription;
                hd.human = hd.human.Where(h => !System.Array.Exists(Extra, h.boneName.StartsWith)).ToArray();
                imp.humanDescription = hd;
                imp.SaveAndReimport();
                return;
            }

            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Split('|').Last();
                bool loop = c.name.Contains("_Loop") || c.name == "Fixing_Kneeling";
                c.loopTime = loop;
                // Movimento vem do CharacterController: raiz presa na pose (sem deslizar nem girar).
                c.lockRootRotation = c.keepOriginalOrientation = true;
                c.lockRootHeightY = c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        // Material toon da Izzy com as texturas assadas no Blender (Art/izzy_cozy_build.py).
        static void BuildMaterial()
        {
            if (AssetImporter.GetAtPath(NormalPath) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Whiskers/Toon"));
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = Shader.Find("Whiskers/Toon");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            m.SetFloat("_BumpScale", 0.8f);
            m.SetFloat("_OutlineWidth", 0.008f);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
        }

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(LibraryPath).OfType<AnimationClip>().First(c => c.name == name);

        const string ActionsDir = "Assets/Art/Izzy/Acoes";

        // Acoes da Izzy com os gatos: pose base da biblioteca + musculos por cima. A mao direita vai ao alvo por IK
        // (IzzyHands); aqui ficam o corpo, o ritmo e os eventos que o Interactions espera (segundos).
        static readonly (string name, string source, float from, bool moving, float length, (float at, string ev)[] events)[] Actions =
        {
            ("Carinho", "Fixing_Kneeling", 1.2f, false, 4.2f, new[] { (0.75f, "contato"), (3.4f, "solta"), (4.0f, "carinho_fim") }),
            ("Oferecer", "Fixing_Kneeling", 1.2f, false, 2.6f, new[] { (0.45f, "pega"), (1.35f, "oferece") }),
            ("Tratar", "Fixing_Kneeling", 1.2f, true, 5.2f, new[] { (0.6f, "abre"), (1.8f, "aplica"), (3.9f, "faixa"), (4.9f, "tratar_fim") }),
            ("Caixa", "Fixing_Kneeling", 1.2f, false, 2.4f, new[] { (0.4f, "tira") }),
            ("CaixaCostas", "Fixing_Kneeling", 1.2f, false, 1.6f, new[] { (0.25f, "levanta"), (0.95f, "costas") }),
            ("Pegar", "Fixing_Kneeling", 1.2f, false, 1.3f, new[] { (0.6f, "recolhe"), (1.05f, "pegar_fim") }),
            ("Arremesso", "Idle_Loop", 0f, false, 1.2f, new[] { (0.46f, "arremessa"), (1.0f, "arremesso_fim") }),
        };

        // Arremesso por baixo, do jeito que se joga bolinha pra gato: braco vai atras, passa pela coxa e solta na frente.
        static readonly (string muscle, float[] t, float[] v)[] ThrowKeys =
        {
            ("Right Arm Front-Back", new[] { 0f, 0.26f, 0.46f, 0.66f, 1.1f }, new[] { 0.2f, 0.8f, -0.75f, -1.0f, 0.2f }),
            ("Right Arm Down-Up", new[] { 0f, 0.26f, 0.46f, 0.66f, 1.1f }, new[] { -0.55f, -0.6f, -0.25f, 0.15f, -0.55f }),
            ("Right Forearm Stretch", new[] { 0f, 0.26f, 0.46f, 0.66f, 1.1f }, new[] { 0.6f, 0.9f, 0.95f, 0.7f, 0.75f }),
            ("Chest Twist Left-Right", new[] { 0f, 0.26f, 0.5f, 1.1f }, new[] { 0f, 0.35f, -0.3f, 0f }),
            ("Spine Front-Back", new[] { 0f, 0.26f, 0.5f, 1.1f }, new[] { 0f, -0.05f, 0.22f, 0f }),
        };

        // Na biblioteca ela se dobra toda sobre o joelho e o cabelo cobre o gato: aqui a coluna fica em pe, e quem inclina e o IzzyHands.
        static readonly string[] Upright = { "Spine Front-Back", "Chest Front-Back", "UpperChest Front-Back", "Neck Nod Down-Up", "Head Nod Down-Up" };
        const float Straighten = -0.2f;   // passa um pouco do reto: o quadril fica tombado pra frente
        const float KneeLift = 0.045f;    // m: o joelho da biblioteca entra no chao com o corpo da Izzy

        // No Humanoid, mexer na coluna gira o corpo inteiro junto (o centro e a massa). Devolve o quadril, e com ele joelhos e pes, pro lugar da biblioteca.
        static void KeepHips(AnimationClip clip, AnimationClip src, float at)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            var anim = go.GetComponentInChildren<Animator>();
            var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            float scale = anim.humanScale;
            src.SampleAnimation(anim.gameObject, at);
            var pos = hips.position; var rot = hips.rotation;
            clip.SampleAnimation(anim.gameObject, 0f);
            var turn = rot * Quaternion.Inverse(hips.rotation);
            var from = hips.position;
            Object.DestroyImmediate(go);

            EditorCurveBinding B(string n) => EditorCurveBinding.FloatCurve("", typeof(Animator), n);
            var t = "xyz".Select(c => AnimationUtility.GetEditorCurve(clip, B("RootT." + c))).ToArray();
            var q = "xyzw".Select(c => AnimationUtility.GetEditorCurve(clip, B("RootQ." + c))).ToArray();
            var times = q[0].keys.Select(k => k.time).ToArray();
            var nt = t.Select(_ => new AnimationCurve()).ToArray();
            var nq = q.Select(_ => new AnimationCurve()).ToArray();
            foreach (float time in times)
            {
                var body = new Vector3(t[0].Evaluate(time), t[1].Evaluate(time), t[2].Evaluate(time)) * scale;
                var r = turn * new Quaternion(q[0].Evaluate(time), q[1].Evaluate(time), q[2].Evaluate(time), q[3].Evaluate(time)).normalized;
                body = (pos + turn * (body - from) + Vector3.up * KneeLift) / scale;
                for (int i = 0; i < 3; i++) nt[i].AddKey(time, body[i]);
                for (int i = 0; i < 4; i++) nq[i].AddKey(time, r[i]);
            }
            for (int i = 0; i < 3; i++) AnimationUtility.SetEditorCurve(clip, B("RootT." + "xyz"[i]), nt[i]);
            for (int i = 0; i < 4; i++) AnimationUtility.SetEditorCurve(clip, B("RootQ." + "xyzw"[i]), nq[i]);
        }

        static void BuildActions()
        {
            if (!AssetDatabase.IsValidFolder(ActionsDir)) AssetDatabase.CreateFolder("Assets/Art/Izzy", "Acoes");
            foreach (var a in Actions)
            {
                var src = Clip(a.source);
                string path = $"{ActionsDir}/{a.name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
                clip.ClearCurves();
                bool kneel = a.source == "Fixing_Kneeling";
                clip.frameRate = 30f;
                foreach (var b in AnimationUtility.GetCurveBindings(src))
                {
                    if (b.type != typeof(Animator)) continue;
                    var c = AnimationUtility.GetEditorCurve(src, b);
                    if (!a.moving)
                    {
                        float v = c.Evaluate(a.from);
                        c = AnimationCurve.Constant(0f, a.length, v);
                        if (b.propertyName == "Spine Front-Back") c = new AnimationCurve(Enumerable.Range(0, 7).Select(i => new Keyframe(a.length * i / 6f, v + (i % 2 == 0 ? 0f : 0.03f))).ToArray());   // respira
                    }
                    else if (kneel)   // comeca ja ajoelhada: a descida e a transicao
                    {
                        c = new AnimationCurve(c.keys.Where(k => k.time >= a.from && k.time <= 4.1f).Select(k => { k.time -= a.from; return k; }).ToArray());
                    }
                    if (a.name == "Arremesso" && System.Array.Find(ThrowKeys, k => k.muscle == b.propertyName) is { muscle: not null } key)
                    {
                        c = new AnimationCurve(key.t.Zip(key.v, (t, v) => new Keyframe(t, v)).ToArray());
                        for (int i = 0; i < c.length; i++) AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
                        for (int i = 0; i < c.length; i++) AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
                    }
                    // o clipe de base "conserta" algo na altura do rosto: aqui os bracos descansam no joelho, e a mao que age vai por IK
                    if (kneel && (b.propertyName.StartsWith("Left ") || b.propertyName.StartsWith("Right ")) && (b.propertyName.Contains("Arm") || b.propertyName.Contains("Forearm") || b.propertyName.Contains("Hand") || b.propertyName.Contains("Shoulder")))
                        c = AnimationCurve.Constant(0f, a.length, AnimationUtility.GetEditorCurve(Clip("Crouch_Idle_Loop"), b).Evaluate(0f));
                    if (kneel && Upright.Contains(b.propertyName)) c = new AnimationCurve(c.keys.Select(k => { k.value *= Straighten; k.inTangent *= Straighten; k.outTangent *= Straighten; return k; }).ToArray());
                    AnimationUtility.SetEditorCurve(clip, b, c);
                }
                if (kneel) KeepHips(clip, src, a.from);
                var settings = AnimationUtility.GetAnimationClipSettings(src);
                settings.loopTime = false; settings.startTime = 0f; settings.stopTime = a.length;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AnimationUtility.SetAnimationEvents(clip, a.events.Select(e => new AnimationEvent { functionName = "AnimEvent", stringParameter = e.ev, time = e.at, messageOptions = SendMessageOptions.DontRequireReceiver }).ToArray());
                EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
        }

        static void BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Passo", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Caring", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("PickUp", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;

            // Passadas assadas na velocidade do jogo (IzzyGaits). Meio stick = andar elegante (GDD §4.2.2); a 3 m/s, com perna de meio metro, ja e um trote leve.
            var loco = ac.CreateBlendTreeInController("Locomocao", out var locoTree);
            locoTree.blendParameter = "Speed";
            locoTree.useAutomaticThresholds = false;
            locoTree.AddChild(IzzyGaits.Stroll, 1.4f);
            locoTree.AddChild(IzzyGaits.Walk, 3f);
            locoTree.AddChild(IzzyGaits.Run, 5.5f);

            var crouch = ac.CreateBlendTreeInController("Agachada", out var crouchTree);
            crouchTree.blendParameter = "Speed";
            crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(IzzyGaits.Crouch, 1.4f);
            // abaixo da passada mais lenta: a mesma passada, so que devagar
            foreach (var s in new[] { loco, crouch }) { s.speedParameterActive = true; s.speedParameter = "Passo"; }

            var caring = sm.AddState("Cuidando");
            caring.motion = Clip("Fixing_Kneeling");
            var interact = sm.AddState("Interagir");
            interact.motion = Clip("Interact");
            var pick = sm.AddState("PegarGato");
            pick.motion = Clip("PickUp_Table");
            // Parada e estado proprio: numa mesma arvore, o clipe comprido da parada puxaria o ritmo dos passos (e o pe escorregaria).
            var idle = sm.AddState("Parada");
            idle.motion = IzzyGaits.Idle;
            var low = sm.AddState("ParadaAgachada");
            low.motion = IzzyGaits.CrouchIdle;
            sm.defaultState = idle;
            // Conduzidos por codigo (Interactions.Act): entram por CrossFade e ficam no ultimo quadro ate ele mandar sair.
            foreach (var a in Actions) sm.AddState(a.name).motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ActionsDir}/{a.name}.anim");
            // Banco: Sentar leva sozinho pra Sentada; levantar e por codigo.
            var sit = sm.AddState("Sentar"); sit.motion = IzzyGaits.SitDown;
            var seated = sm.AddState("Sentada"); seated.motion = IzzyGaits.Sitting;
            sm.AddState("Levantar").motion = IzzyGaits.StandUp;
            var down = sit.AddTransition(seated); down.hasExitTime = true; down.exitTime = 0.98f; down.duration = 0.15f;
            var layers = ac.layers;
            layers[0].iKPass = true;   // mao no gato (IzzyHands)
            ac.layers = layers;

            foreach (var (still, move) in new[] { (idle, loco), (low, crouch) })
            {
                Link(still, move, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
                Link(move, still, 0.22f).AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
            }
            foreach (var (stand, squat, t) in new[] { (idle, low, 0.28f), (loco, crouch, 0.2f) })
            {
                Link(stand, squat, t).AddCondition(AnimatorConditionMode.If, 0, "Crouch");
                Link(squat, stand, t).AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            }
            foreach (var from in new[] { idle, low, loco, crouch })
                Link(from, caring, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Caring");
            Link(caring, idle, 0.35f).AddCondition(AnimatorConditionMode.IfNot, 0, "Caring");

            // Acoes curtas: de qualquer estado, voltam sozinhas pra locomocao no fim.
            foreach (var (state, trigger) in new[] { (interact, "Interact"), (pick, "PickUp") })
            {
                var t = sm.AddAnyStateTransition(state);
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);
                t.duration = 0.1f;
                t.canTransitionToSelf = false;
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.2f;
            }
            AssetDatabase.SaveAssets();
        }

        static AnimatorStateTransition Link(AnimatorState a, AnimatorState b, float duration)
        {
            var t = a.AddTransition(b);
            t.hasExitTime = false;
            t.duration = duration;
            return t;
        }
    }
}
