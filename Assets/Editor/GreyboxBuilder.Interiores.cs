using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Moveis e produtos dos interiores (Art/interior_build.py -> Assets/Art/Interiores). A cor vem do nome do material.
    public static partial class GreyboxBuilder
    {
        static Dictionary<string, string> interiorColors;
        static Dictionary<string, string> InteriorColors => interiorColors ??= new()
        {
            ["IntCarvalho"] = "#A9714B", ["IntMel"] = "#C99B6D", ["IntNogal"] = "#6B4A3A", ["IntCreme"] = "#F4EEE2", ["IntFerro"] = "#4A4550", ["IntLatao"] = "#D8A94A", ["IntMetal"] = "#B9BDC2", ["IntLouca"] = "#EFE6D6",
            ["IntVermelho"] = "#C9463D", ["IntMostarda"] = "#EEA324", ["IntAzul"] = "#6A9FD4", ["IntVerde"] = "#7FAE72", ["IntLilas"] = "#B48FB5", ["IntRosa"] = "#E3B5C4", ["IntTerracota"] = "#C9746A", ["IntAgua"] = "#8FD0E8",
            ["IntFolha"] = "#8DBF7A", ["IntFolhaEscura"] = "#5B8C57", ["IntLaranja"] = "#E58A3A", ["IntPao"] = "#D29A5C", ["IntSisal"] = "#C8A27A", ["IntVime"] = "#C79A62", ["IntTinta"] = "#4A3530", ["IntSalvia"] = "#8FB3A6",
            ["IntCiano"] = "#A9CBD6", ["IntPreto"] = "#2F2B33", ["IntPanoMostarda"] = "#EEA324", ["IntPanoVinho"] = "#C9463D", ["IntPanoCreme"] = "#EDE3D2", ["IntPanoLilas"] = "#B9A3D6", ["IntPanoMenta"] = "#A8D1C8", ["IntPanoRosa"] = "#C9746A",
            ["IntPoltrona"] = "#EEC27A", ["SofaCasa"] = "#7FA6C9", ["ColchaIzzy"] = "#C9788A", ["TapeteSala"] = "#C05A43", ["TapeteQuarto"] = "#B48FB5",
        };

        static Material InteriorMat(string name)
        {
            if (name == "IntCupula") return MatUnlit("Cupula", "#FFE2A8");
            if (name == "IntVidro")
            {
                string path = $"{MatDir}/IntVidro.mat"; var v = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (v == null) AssetDatabase.CreateAsset(v = new Material(Shader.Find("Whiskers/Glass")), path);
                v.SetFloat("_Alpha", 0.2f); return v;
            }
            var m = Mat(name, InteriorColors[name]);
            m.SetColor("_ShadowColor", HexColor("#CDBFC6"));   // pintura clara nao vira rosa na sombra
            m.SetFloat("_Cull", 0f);                           // folha, pano e borda de pote aparecem dos dois lados
            return m;
        }

        /// <summary>Movel no lugar (local, origem no chao, frente = +Z). block: largura e fundo que barram a Izzy, sempre na altura da cintura (baixo, viraria degrau).</summary>
        static Transform Movel(Transform p, string model, Vector3 at, float yaw = 0f, Vector2? block = null)
        {
            var t = Child(p, model); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Interiores/{model}.fbx"));
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => InteriorMat(m.name)).ToArray();
            g.transform.SetParent(t, false);
            if (block is { } b) { var c = t.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, 0.55f, 0f); c.size = new Vector3(b.x, 1.1f, b.y); }
            return t;
        }

        static void Abajur(Transform p, string model, Vector3 at, float height, float power = 1.5f, Vector2? block = null)
        {
            var t = Movel(p, model, at, 0f, block); t.name = "Abajur";
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // a luz fica dentro da cupula
            PointLight(p, "Luz do abajur", "#FFB566", at + new Vector3(0f, height, 0f), power, 3f);
        }

        // O balcao guarda o ponto de compra: mesma posicao de sempre (a Mapa.Before e a Shop contam a partir do centro dele). Frente pra quem entra (-Z).
        static GameObject Counter(Transform p, string name, string model, Vector3 center, float w, float d)
        {
            var g = Child(p, name); g.localPosition = center;
            var c = g.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(w, 1f, d);
            Movel(g, model, new Vector3(0f, -0.5f, 0f), 180f);
            return g.gameObject;
        }

        // Soleira: na espessura da parede nao ha piso, e a grama aparecia no vao da porta.
        static void Threshold(Transform p) => Part(p, "Soleira", Mat("CasaMadeiraEscura", "#6B4A3A"), new Vector3(0f, 0.035f, -D / 2 + 0.06f), new Vector3(DoorW, 0.06f, 0.36f), false);

        // ---------- lojas (parede do fundo em z 2,3; corredor da porta, x -0.8..0.8 na frente, livre) ----------

        static void FurnishMercado(Transform p)
        {
            Movel(p, "EstanteMercadoG", new Vector3(-1.2f, 0f, 2f), 180f, new Vector2(2.6f, 0.5f));
            Movel(p, "EstanteMercadoP", new Vector3(1.62f, 0f, 2f), 180f, new Vector2(1.72f, 0.5f));
            Movel(p, "MesaPaes", new Vector3(-1.8f, 0f, 0.3f), 180f, new Vector2(1.55f, 0.58f));
            Movel(p, "BancaFrutas", new Vector3(2.33f, 0f, 0.6f), -90f, new Vector2(1.42f, 0.8f));   // embaixo da janela: a primeira coisa que se ve
            Movel(p, "PrateleiraMercado", new Vector3(-1.75f, 2.1f, 2.13f), 180f);
            Movel(p, "QuadroLousa", new Vector3(1.62f, 2.3f, 2.25f), 180f);
            Movel(p, "CantoFeira", new Vector3(-2.1f, 0f, -1.92f), 0f, new Vector2(1.2f, 0.6f));
            Movel(p, "Passadeira", new Vector3(0f, 0.06f, -1.05f)); Threshold(p);
            Sell(Counter(p, "Balcao do caixa", "BalcaoMercado", new Vector3(1.85f, 0.5f, -0.9f), 1.3f, 0.7f), "Mercado", "racao");
        }

        static void FurnishPetShop(Transform p)
        {
            // a parede do norte (-x) e a que fica de frente pra camera: os produtos vao nela
            Movel(p, "EstantePet", new Vector3(-2.52f, 0f, 0.85f), 90f, new Vector2(1.42f, 0.5f));
            Movel(p, "PilhaRacao", new Vector3(-0.75f, 0f, 1.75f), 145f, new Vector2(1.5f, 0.7f));
            Movel(p, "ArvoreGato", new Vector3(1.95f, 0f, 1.6f), 90f, new Vector2(0.92f, 0.9f));
            var balcao = Counter(p, "Balcao", "BalcaoPet", new Vector3(-1.85f, 0.5f, -0.6f), 1.3f, 0.8f);
            Movel(balcao.transform, "Aquario", new Vector3(0.36f, 0.508f, 0f), 90f);
            Care(Sell(balcao, "Pet Shop", "caixa", "racao", "sache", "semente_trigo", "semente_aveia", "semente_milho", "semente_catnip", "bolinha", "ratinho", "varinha", "curativo"), CareMenu.Place.PetShop);
            Movel(p, "BanhoPet", new Vector3(2.05f, 0f, -1.95f), 0f, new Vector2(1.02f, 0.58f));
            Movel(p, "TapetePata", new Vector3(0.35f, 0.06f, 0.1f), -90f);
            Movel(p, "PotesGato", new Vector3(2.5f, 0.06f, 0.55f), -90f);
            Movel(p, "QuadroPet", new Vector3(0.2f, 2.15f, 2.25f), 180f); Threshold(p);
        }

        static void FurnishVet(Transform p)
        {
            Movel(p, "MesaExame", new Vector3(1.2f, 0f, 0.9f), 180f, new Vector2(1.4f, 0.7f));
            Movel(p, "LuminariaExame", new Vector3(1.75f, 0f, 1.5f), 180f, new Vector2(0.34f, 0.34f));
            Movel(p, "ArmarioVet", new Vector3(-1.4f, 0f, 2.03f), 180f, new Vector2(2.2f, 0.47f));
            Movel(p, "BalancaGato", new Vector3(0.2f, 0f, 1.95f), 180f, new Vector2(0.58f, 0.44f));
            Movel(p, "QuadroVet", new Vector3(1.35f, 2.05f, 2.25f), 180f);
            Movel(p, "TapetePata", new Vector3(0.1f, 0.06f, -0.6f)); Threshold(p);
            Care(Sell(Counter(p, "Balcao", "BalcaoVet", new Vector3(-1.85f, 0.5f, -0.9f), 1.3f, 0.7f), "Veterinário", "curativo"), CareMenu.Place.Veterinario);
            for (int k = 0; k < 3; k++) Movel(p, "CadeiraEspera", new Vector3(2.42f, 0f, -1.75f + k * 0.62f), -90f, new Vector2(0.5f, 0.5f));
            Plant(p, new Vector3(2.5f, 0.06f, 1.95f), 1f, true);
            // caixa de transporte da loja: a mesma arte da Izzy, sem o que faz ela funcionar
            var caixa = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsOut}/Caixa.prefab"), p);
            Object.DestroyImmediate(caixa.GetComponent<Carrier>()); caixa.name = "Caixa de transporte da clinica";
            caixa.transform.localPosition = new Vector3(0.85f, 0.91f, 0.95f); caixa.transform.localRotation = Quaternion.Euler(0f, 160f, 0f);
        }
    }
}
