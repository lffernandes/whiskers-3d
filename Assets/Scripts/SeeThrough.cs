using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Pecas que clareiam juntas, como uma camada so: arvore, construcao fechada, telhado e paredes que saem da frente da Izzy.
    // O Veil desenha antes a profundidade do grupo, e so a face mais perto da camera se mistura com o fundo.
    public sealed class SeeThrough
    {
        /// <summary>Dado pela TopDownCamera (Whiskers/Veil).</summary>
        public static Shader VeilShader;
        static readonly int SeeId = Shader.PropertyToID("_See");
        static readonly Material[] veils = new Material[2];
        static MaterialPropertyBlock block;

        readonly Renderer[] rs;
        readonly bool behind;
        Material[][] opaque, clear;
        float see;

        /// <summary>behind: parede do fundo. Desenha antes da frente da casa, senao so apareceria quando ela terminasse de sumir.</summary>
        public SeeThrough(Renderer[] rs, bool behind = false) { this.rs = rs; this.behind = behind; }

        /// <summary>0 = inteiro, 1 = invisivel (nem desenha). Chamar todo quadro enquanto estiver entre os dois.</summary>
        public void Set(float value)
        {
            if (value != see)
            {
                if (see <= 0f) Prepare();
                foreach (var r in rs)
                {
                    if (r == null) continue;   // saindo do Play a cena some antes
                    r.forceRenderingOff = value > 0.999f;
                    r.GetPropertyBlock(block ??= new MaterialPropertyBlock());
                    block.SetFloat(SeeId, value);
                    r.SetPropertyBlock(block);
                }
                if (see <= 0f) Use(clear);
                else if (value <= 0f) Use(opaque);
                see = value;
            }
            if (see > 0f && see <= 0.999f) Veil();
        }

        void Use(Material[][] all) { for (int i = 0; i < rs.Length; i++) if (rs[i] != null) rs[i].sharedMaterials = all[i]; }

        // Copiado a cada vez que comeca: a decoracao da casa troca cor e textura do material com o jogo rodando.
        void Prepare()
        {
            opaque = System.Array.ConvertAll(rs, r => r != null ? r.sharedMaterials : null);
            clear ??= System.Array.ConvertAll(opaque, ms => ms != null ? new Material[ms.Length] : null);
            for (int i = 0; i < rs.Length; i++)
                for (int k = 0; opaque[i] != null && k < opaque[i].Length; k++) clear[i][k] = ClearOf(opaque[i][k]);
        }

        static readonly System.Collections.Generic.Dictionary<(Material, bool), Material> copies = new();
        Material ClearOf(Material m)
        {
            if (m == null || m.shader.name is not ("Whiskers/Toon" or "Whiskers/Glow" or "Whiskers/Sign")) return m;
            if (!copies.TryGetValue((m, behind), out var t) || t == null) copies[(m, behind)] = t = new Material(m) { name = m.name + " (translucido)" };
            t.CopyPropertiesFromMaterial(m);
            t.renderQueue = (int)RenderQueue.Transparent + (behind ? 20 : 50) + (m.shader.name == "Whiskers/Sign" ? 5 : 0);   // depois do Veil; a letra depois da placa
            t.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            t.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            return t;
        }

        void Veil()
        {
            if (VeilShader == null) return;
            ref var veil = ref veils[behind ? 0 : 1];
            if (veil == null) veil = new Material(VeilShader) { renderQueue = (int)RenderQueue.Transparent + (behind ? 10 : 40) };
            var rp = new RenderParams(veil);
            for (int n = 0; n < rs.Length; n++)
            {
                var r = rs[n];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || !r.TryGetComponent<MeshFilter>(out var mf)) continue;
                bool batch = r.isPartOfStaticBatch;   // no lote a malha ja esta em coordenadas do mundo
                int first = batch ? ((MeshRenderer)r).subMeshStartIndex : 0;
                for (int i = 0; i < opaque[n].Length; i++)
                    Graphics.RenderMesh(rp, mf.sharedMesh, first + i, batch ? Matrix4x4.identity : r.localToWorldMatrix);
            }
        }
    }
}
