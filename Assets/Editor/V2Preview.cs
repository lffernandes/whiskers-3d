using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Teste do estilo v2 (Izzy + gata Mel em Art/V2): configura import e materiais e, no Play, troca a Izzy
    // e poe a Mel v2 limpa e suja ao lado, sem mexer na cena salva.
    // shortcut: andaime de teste; apagar quando o v2 virar o modelo oficial (ou for descartado)
    public static class V2Preview
    {
        const string Dir = "Assets/Art/V2";
        const string IzzyFbx = Dir + "/Izzy/Izzy_V2.fbx";
        const string MelFbx = Dir + "/Cats/Mel.fbx";

        [MenuItem("Whiskers/V2 Preview Setup")]
        public static void Setup()
        {
            IzzyAnimSetup.ConfigureHumanoid(IzzyFbx, isLibrary: false);
            var imp = (ModelImporter)AssetImporter.GetAtPath(MelFbx);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips) { c.name = c.takeName.Split('|').Last(); c.loopTime = true; }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Mat(Dir + "/Izzy/Izzy_V2.mat", "Assets/Art/Izzy/Izzy_Cozy.mat", Dir + "/Izzy/Textures/Izzy_Albedo.png", Dir + "/Izzy/Textures/Izzy_Normal.png");
            Mat(Dir + "/Cats/Mel_V2.mat", CatSetup.MaterialPath("Mel"), Dir + "/Cats/Textures/Mel_Albedo.png", Dir + "/Cats/Textures/Mel_Normal.png");
            Mat(Dir + "/Cats/Mel_V2_Sujo.mat", CatSetup.MaterialPath("Mel"), Dir + "/Cats/Textures/Mel_Albedo_Sujo.png", Dir + "/Cats/Textures/Mel_Normal.png");
            foreach (var h in Hairs)
            {
                var d = $"{Dir}/Izzy/Cabelos/{h}/Izzy_{h}";
                IzzyAnimSetup.ConfigureHumanoid(d + ".fbx", isLibrary: false);
                Mat(d + ".mat", "Assets/Art/Izzy/Izzy_Cozy.mat", d + "_Albedo.png", d + "_Normal.png", hair: true);
            }
            AssetDatabase.SaveAssets();
        }

        static readonly string[] Hairs = { "rabo", "chanel", "coques", "longo" };

        // Com o jogo rodando: troca o penteado da Izzy v2 na hora.
        [MenuItem("Whiskers/Izzy cabelo: rabo")] static void HairRabo() => Debug.Log("[V2] " + SwapHair("rabo"));
        [MenuItem("Whiskers/Izzy cabelo: chanel")] static void HairChanel() => Debug.Log("[V2] " + SwapHair("chanel"));
        [MenuItem("Whiskers/Izzy cabelo: coques")] static void HairCoques() => Debug.Log("[V2] " + SwapHair("coques"));
        [MenuItem("Whiskers/Izzy cabelo: longo")] static void HairLongo() => Debug.Log("[V2] " + SwapHair("longo"));
        [MenuItem("Whiskers/Izzy cabelo: rabo", true)] [MenuItem("Whiskers/Izzy cabelo: chanel", true)] [MenuItem("Whiskers/Izzy cabelo: coques", true)] [MenuItem("Whiskers/Izzy cabelo: longo", true)]
        static bool HairValid() => Application.isPlaying;

        public static string SwapHair(string h)
        {
            if (!Application.isPlaying) return "fora do Play";
            var d = $"{Dir}/Izzy/Cabelos/{h}/Izzy_{h}";
            SwapIzzy(d + ".fbx", d + ".mat");
            return "cabelo " + h;
        }

        static void SwapIzzy(string fbx, string matPath)
        {
            var izzy = GameObject.Find("Izzy");
            var body = izzy.transform.Find("Body");
            var old = body.Find("Izzy_Modelo");
            var prev = body.Find("Izzy_Modelo_V2");
            if (prev != null) Object.Destroy(prev.gameObject);
            var art = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), body, false);
            art.name = "Izzy_Modelo_V2";
            if (old != null)
            {
                art.transform.localPosition = old.localPosition;
                art.transform.localScale = old.localScale;
                old.gameObject.SetActive(false);
            }
            GreyboxBuilder.AttachAnimator(art);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            foreach (var r in art.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            // as referencias do Izzy.cs (Animator do visual) apontam pro modelo antigo: copia o Animator novo
            var iz = izzy.GetComponent<Izzy>();
            var f = typeof(Izzy).GetField("anim", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (f != null && f.FieldType == typeof(Animator)) f.SetValue(iz, art.GetComponent<Animator>());
        }

        static void Mat(string path, string from, string albedo, string normal, bool hair = false)
        {
            if (AssetImporter.GetAtPath(normal) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            AssetDatabase.DeleteAsset(path);
            var m = new Material(AssetDatabase.LoadAssetAtPath<Material>(from));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            if (hair) { m.SetFloat("_Hair", 1f); m.EnableKeyword("_HAIR"); }   // brilho de cabelo pela mascara na cor por vertice
            AssetDatabase.CreateAsset(m, path);
        }

        // Izzy v3 (pacote de identidade v2: facetada, fosca, olho de ponto). Art/izzy_v3_build.py gera o FBX.
        const string IzzyV3 = "Assets/Art/V3/Izzy/Izzy_V3";
        [MenuItem("Whiskers/Izzy v3 Setup")]
        public static string SetupV3()
        {
            foreach (var n in new[] { "Izzy", "Cida" })
            {
                var d = $"Assets/Art/V3/{n}/{n}_V3";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(d + ".fbx") == null) continue;
                IzzyAnimSetup.ConfigureHumanoid(d + ".fbx", isLibrary: false);
                AssetDatabase.DeleteAsset(d + ".mat");
                var m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Izzy/Izzy_Cozy.mat"));
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/V3/{n}/Textures/{n}_Albedo.png"));
                m.SetTexture("_BumpMap", null);       // o tangente guarda a normal do contorno (SmoothOutlineNormals)
                m.SetFloat("_OutlineTangent", 1f);
                m.SetFloat("_WcAmount", 0f);          // personagem nitida, sem aquarela
                m.SetFloat("_RimStrength", 0.4f);     // borda de luz destaca do cenario pintado
                m.SetFloat("_Hair", 0f); m.DisableKeyword("_HAIR");   // sem faixa de brilho de cabelo
                AssetDatabase.CreateAsset(m, d + ".mat");
            }
            AssetDatabase.SaveAssets();
            return "v3 pronta";
        }

        [MenuItem("Whiskers/Ver Izzy v3 (no Play)")]
        static void SpawnV3Menu() => Debug.Log("[V3] " + SpawnV3());
        public static string SpawnV3()
        {
            if (!Application.isPlaying) return "fora do Play";
            SwapIzzy(IzzyV3 + ".fbx", IzzyV3 + ".mat");
            return "Izzy v3";
        }

        // Menu pra testar jogando: com o jogo rodando, Whiskers > Ver estilo v2.
        [MenuItem("Whiskers/Ver estilo v2 (no Play)")]
        static void SpawnMenu() => Debug.Log("[V2] " + Spawn());

        [MenuItem("Whiskers/Ver estilo v2 (no Play)", true)]
        static bool SpawnMenuValid() => Application.isPlaying && GameObject.Find("Izzy_Modelo_V2") == null;

        // No Play: Izzy v2 no lugar da v1 e duas Mel v2 (limpa e suja) na frente dela.
        public static string Spawn()
        {
            if (!Application.isPlaying) return "fora do Play";
            SwapIzzy(IzzyFbx, Dir + "/Izzy/Izzy_V2.mat");
            var izzy = GameObject.Find("Izzy");

            var ctl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CatSetup.ControllerPath);
            var melFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MelFbx);
            string[] names = { "Mel v2", "Mel v2 suja" };
            string[] mats = { Dir + "/Cats/Mel_V2.mat", Dir + "/Cats/Mel_V2_Sujo.mat" };
            var origin = izzy.transform.position + izzy.transform.forward * 1.6f;
            for (int i = 0; i < 2; i++)
            {
                var root = new GameObject(names[i]);
                root.transform.position = origin + izzy.transform.right * (i == 0 ? -0.55f : 0.55f);
                root.transform.rotation = Quaternion.LookRotation(izzy.transform.forward);
                var cat = (GameObject)Object.Instantiate(melFbx, root.transform, false);
                var tail = cat.AddComponent<HairSpring>();
                tail.bonePrefix = "Tail"; tail.followAnimation = true; tail.headRadius = 0f; tail.stiffness = 0.25f; tail.wind = 0f;
                var a = cat.GetComponent<Animator>() ?? cat.AddComponent<Animator>();
                a.runtimeAnimatorController = ctl;
                var m = AssetDatabase.LoadAssetAtPath<Material>(mats[i]);
                foreach (var r in cat.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
                var v = root.AddComponent<Viewable>();
                v.title = names[i];
                // mesmo cerebro dos gatos da praca: anda, senta, deita, rola, caca inseto
                a.applyRootMotion = false;
                root.AddComponent<CatAnimator>();
                root.AddComponent<HouseCat>().yard = new Bounds(origin, new Vector3(6f, 2f, 6f));
            }
            return "ok v2";
        }
    }
}
