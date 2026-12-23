using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Whiskers.EditorTools
{
    // Personagens facetados (Art/V3, Art/V4): a normal chapada abre frestas no contorno toon (cada face empurra pra um lado).
    // Na importacao, guarda no tangente a normal media dos vertices na mesma posicao; o passe de contorno usa ela
    // quando o material tem _OutlineTangent = 1. O tangente acompanha o skinning, entao o contorno segue os ossos.
    // shortcut: sem normal map nesses materiais (o tangente deixa de ser tangente); se um dia precisar de relevo, usar UV3
    class SmoothOutlineNormals : AssetPostprocessor
    {
        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.Contains("/Art/V3/") && !assetPath.Contains("/Art/V4/")) return;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) Smooth(mf.sharedMesh);
            foreach (var sm in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Smooth(sm.sharedMesh);
        }

        static void Smooth(Mesh m)
        {
            if (m == null) return;
            var v = m.vertices; var n = m.normals;
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);
            for (int i = 0; i < v.Length; i++) { sum.TryGetValue(Key(v[i]), out var s); sum[Key(v[i])] = s + n[i]; }
            var t = new Vector4[v.Length];
            for (int i = 0; i < v.Length; i++) { var s = sum[Key(v[i])].normalized; t[i] = new Vector4(s.x, s.y, s.z, 1f); }
            m.tangents = t;
        }
    }
}
