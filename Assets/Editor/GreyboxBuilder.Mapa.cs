using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Whiskers.EditorTools
{
    // O mapa sai da propria cena: chao por onde se anda, vista de cima e pontos (Atlas). Chamado antes de gravar cada cena.
    public static partial class GreyboxBuilder
    {
        const string AtlasDir = "Assets/UI/Resources/Mapa";

        static Atlas.Place Mark(string id, string name, string icon, string about, Vector3 at, float radius = 0f, bool known = false, bool hidden = false) =>
            new() { id = id, name = name, icon = icon, about = about, at = at, radius = radius, known = known, hidden = hidden };

        static void MakeAtlas(string scene, Vector2 center, float size, params Atlas.Place[] places)
        {
            Directory.CreateDirectory(AtlasDir);
            string path = $"{AtlasDir}/{scene}.asset";
            var a = AssetDatabase.LoadAssetAtPath<Atlas>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<Atlas>(); AssetDatabase.CreateAsset(a, path); }
            a.scene = scene; a.center = center; a.size = size; a.places = places.ToList();

            Physics.SyncTransforms();
            var ground = WalkGround(center, size);
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path)) if (old is NavMeshData) Object.DestroyImmediate(old, true);
            ground.name = "Chao " + scene; AssetDatabase.AddObjectToAsset(ground, a); a.ground = ground;

            // o ponto encosta no chao andavel; o que nenhum caminho alcanca avisa aqui, e nao no meio do jogo
            var live = NavMesh.AddNavMeshData(ground);
            foreach (var p in a.places)
                if (NavMesh.SamplePosition(p.at, out var hit, 2f, NavMesh.AllAreas)) p.at = hit.position; else Debug.LogWarning($"[Greybox] {scene}: '{p.id}' fora do chao andavel");
            var trip = new List<Vector3>(); var pier = a.Find(Atlas.Pier);
            foreach (var p in a.places) if (p != pier && !PawTrail.Walkable(pier.at, p.at, trip)) Debug.LogWarning($"[Greybox] {scene}: sem caminho a pe do pier ate '{p.id}'");
            live.Remove();

            a.picture = Portrait(scene, center, size);
            EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
        }

        // Tudo que tem colisor e parede ou chao; as faixas de rua e caminho entram de novo como "rua", mais barata que o gramado.
        static NavMeshData WalkGround(Vector2 center, float size)
        {
            var sources = new List<NavMeshBuildSource>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c.isTrigger || !c.enabled || c is CharacterController || c.gameObject.layer == 2) continue;
                if (c.GetComponentInParent<StreetCat>() != null || c.GetComponentInParent<HouseCat>() != null || c.GetComponentInParent<Izzy>() != null || c.GetComponentInParent<Vessel>() != null) continue;
                if (c.GetComponentInParent<Ferry>() is { } f && c.transform.IsChildOf(f.boat)) continue;
                var s = new NavMeshBuildSource { area = Atlas.Grass, transform = c.transform.localToWorldMatrix, component = c };
                switch (c)
                {
                    case BoxCollider b: s.shape = NavMeshBuildSourceShape.Box; s.transform *= Matrix4x4.Translate(b.center); s.size = b.size; break;
                    case SphereCollider b: s.shape = NavMeshBuildSourceShape.Sphere; s.transform *= Matrix4x4.Translate(b.center); s.size = Vector3.one * b.radius * 2f; break;
                    case CapsuleCollider b:
                        s.shape = NavMeshBuildSourceShape.Capsule; s.size = new Vector3(b.radius * 2f, b.height, b.radius * 2f);
                        s.transform *= Matrix4x4.TRS(b.center, b.direction == 0 ? Quaternion.Euler(0f, 0f, 90f) : b.direction == 2 ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity, Vector3.one); break;
                    case MeshCollider b when b.sharedMesh != null: s.shape = NavMeshBuildSourceShape.Mesh; s.sourceObject = b.sharedMesh; break;
                    default: continue;
                }
                sources.Add(s);
            }
            foreach (var m in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (m.sharedMesh != null && (m.name.StartsWith("Via ") && m.name != "Via Meio-fio" || m.name == "Adro"))
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = m.sharedMesh, transform = m.transform.localToWorldMatrix * Matrix4x4.Translate(Vector3.up * 0.02f), area = Atlas.Street });
            var how = NavMesh.GetSettingsByID(0);   // o corpo da Izzy (CharacterController): se ela passa, a trilha passa
            how.agentRadius = 0.35f; how.agentHeight = 1.6f; how.agentClimb = 0.36f; how.agentSlope = 45f; how.overrideVoxelSize = true; how.voxelSize = 0.07f; how.minRegionArea = 1.5f;
            return NavMeshBuilder.BuildNavMeshData(how, sources, new Bounds(new Vector3(center.x, 5f, center.y), new Vector3(size, 30f, size)), Vector3.zero, Quaternion.identity);
        }

        // Vista de cima, com o norte pra cima, tirada da cena de verdade.
        static Texture2D Portrait(string scene, Vector2 center, float size)
        {
            const int px = 1024; string path = $"{AtlasDir}/{scene}_vista.png";
            var cam = new GameObject("Vista").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = size / 2f; cam.aspect = 1f; cam.nearClipPlane = 1f; cam.farClipPlane = 140f;
            cam.transform.SetPositionAndRotation(new Vector3(center.x, 90f, center.y), Quaternion.Euler(90f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = HexColor("#6FB7C6");
            var rt = new RenderTexture(px * 2, px * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
            var fog = RenderSettings.fog; RenderSettings.fog = false;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                cam.Render(); cam.Render();
                var small = RenderTexture.GetTemporary(px, px, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, small);
                RenderTexture.active = small; var t = new Texture2D(px, px, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, px, px), 0, 0); t.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.ReleaseTemporary(small); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is TextureImporter i && (i.maxTextureSize != px || i.mipmapEnabled || i.wrapMode != TextureWrapMode.Clamp)) { i.maxTextureSize = px; i.mipmapEnabled = false; i.wrapMode = TextureWrapMode.Clamp; i.SaveAndReimport(); }
            }
            RenderSettings.fog = fog; cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); rt.Release(); Object.DestroyImmediate(rt);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // em frente ao balcao, do lado de quem entra
        static Vector3 Before(CareMenu.Place care)
        {
            var shop = Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).First(s => s.offersCare && s.careAt == care).transform; var root = shop;
            while (root.parent != null && root.GetComponent<HouseShell>() == null) root = root.parent;
            return shop.position + root.TransformDirection(Vector3.back) * 1.3f + Vector3.down * (shop.position.y - root.position.y - 0.1f);
        }

        static void IslandAtlas()
        {
            var corner = Object.FindAnyObjectByType<CatCorner>().transform.position; var shop = GameObject.Find("Mercado").transform; var rua = streetVias[0];
            var seek = rua.At(rua.SAtZ(7f)); // o trecho das casas e das lojas: a Mel esta em algum lugar dele, e o centro nao entrega onde
            MakeAtlas(SaveGame.Game, new Vector2(IslandCenter.x + 4f, IslandCenter.z), 2f * RZ + 14f,
                Mark("casa", "Casa da Izzy", "home", "Cama, notebook, baú e o canto dos gatos, para banho e curativo leves.", izzyHouse.TransformPoint(new Vector3(-0.1f, Ground2 + 0.02f, -1.2f)), known: true),
                Mark("cantinho", "Canto dos gatos", "pets", "", corner, known: true, hidden: true),
                Mark("praca", "Praça dos Gatos", "pets", "Os gatos da praça e a estátua do Rei.", plaza + new Vector3(0f, 0f, -3f), known: true),
                Mark("petshop", "Pet shop", "storefront", "Comida, brinquedos, cura leve, caixa de transporte e banho.", Before(CareMenu.Place.PetShop), known: true),
                Mark("mercado", "Mercado", "storefront", "O mercado da ilha.", shop.TransformPoint(new Vector3(0f, 0.1f, -D / 2 + 1.2f)), known: true),
                Mark(Atlas.Pier, "Píer", "location_on", "O barco sai daqui para a floresta e para a cidade, de manhã e à tarde.", Landing(), known: true),
                Mark("rua", "Rua das casas", "flag", "A região da última pista. O lugar certo do gato não aparece no mapa.", seek, 15f, known: true, hidden: true),
                Mark("lago", "Laguinho", "water_drop", "Vitórias-régias e um banco para sentar.", new Vector3(-14.5f, 0f, 30.4f), known: true),
                Mark("pomar", "Pomar", "auto_awesome", "Macieiras e caixotes da colheita.", new Vector3(8.2f, 0f, 27.4f), known: true));
        }

        static Vector3 Landing() { var f = Object.FindAnyObjectByType<Ferry>(); return f.boat.TransformPoint(f.dock.ashore); }

        static void ForestAtlas(Vector3 end, Vector3 nook) => MakeAtlas("Floresta", new Vector2(IslandCenter.x, IslandCenter.z - 3f), 2f * RZ + 12f,
            Mark(Atlas.Pier, "Píer da floresta", "location_on", "O barco volta daqui para a ilha ou segue para a cidade.", Landing()),
            Mark("clareira", "Clareira do norte", "flag", "Onde a trilha principal termina.", end),
            Mark("recanto", "Recanto da trilha", "flag", "O fim do desvio para o oeste.", nook));

        static void CityAtlas()
        {
            var tutor = Object.FindAnyObjectByType<Tutor>().transform;
            MakeAtlas("Cidade", new Vector2(0f, -7f), 76f,
                Mark(Atlas.Pier, "Cais da cidade", "location_on", "O barco volta daqui para a ilha ou segue para a floresta.", Landing()),
                Mark("cida", "Casa da Dona Cida", "home", "Dona Cida atende na porta, de manhã e à tarde.", tutor.position + tutor.forward * 1.2f),
                Mark("veterinario", "Veterinário", "medical_services", "Cuida de doença e de ferimento que não dá para tratar em casa.", Before(CareMenu.Place.Veterinario)));
        }
    }
}
