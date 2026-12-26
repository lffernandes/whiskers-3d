using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Whiskers
{
    // Miudezas do chao (trevo, florzinha, pedrinha): instancing como a grama, sem GameObject por peca.
    // Os lugares sao sorteados pelo construtor (mais perto de muro, calcada e tronco; caminho e canto dos gatos limpos).
    // De longe cada peca encolhe no shader ate sumir (_ShrinkFrom/_ShrinkTo): nada pipoca.
    public class GroundCover : MonoBehaviour
    {
        [Serializable] public struct Kind { public string name; public Mesh mesh; public Material material; public Vector4[] at; }   // x, z, giro, tamanho
        struct Chunk { public Bounds bounds; public int kind; public Matrix4x4[] all; }

        public Kind[] kinds = new Kind[0];
        const float Side = 14f;
        readonly List<Chunk> chunks = new();
        readonly Plane[] planes = new Plane[6];
        RenderParams[] rps;
        float share = 1f, reach;

        void Awake()
        {
            if (QualitySettings.names[QualitySettings.GetQualityLevel()] == "Mobile") share = 0.5f;   // Switch/celular: metade
            rps = Array.ConvertAll(kinds, k => new RenderParams(k.material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer });
            for (int k = 0; k < kinds.Length; k++)
            {
                reach = Mathf.Max(reach, kinds[k].material.GetFloat("_ShrinkTo"));
                var cells = new Dictionary<(int, int), List<Matrix4x4>>();
                foreach (var p in kinds[k].at)
                {
                    var key = (Mathf.FloorToInt(p.x / Side), Mathf.FloorToInt(p.y / Side));
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = new();
                    list.Add(Matrix4x4.TRS(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, p.z, 0f), Vector3.one * p.w));
                }
                foreach (var (key, list) in cells)
                    for (int i = 0; i < list.Count; i += 1023)
                        chunks.Add(new Chunk
                        {
                            kind = k, all = list.GetRange(i, Mathf.Min(1023, list.Count - i)).ToArray(),
                            bounds = new Bounds(new Vector3((key.Item1 + 0.5f) * Side, 0.2f, (key.Item2 + 0.5f) * Side), new Vector3(Side + 1f, 0.8f, Side + 1f)),
                        });
            }
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float amount = share * (Look.Instance != null ? Look.Instance.cover : 1f);
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            foreach (var c in chunks)
            {
                int n = Mathf.CeilToInt(c.all.Length * Mathf.Min(1f, amount));
                if (n == 0 || c.bounds.SqrDistance(cam.transform.position) > reach * reach || !GeometryUtility.TestPlanesAABB(planes, c.bounds)) continue;
                rps[c.kind].worldBounds = c.bounds;
                Graphics.RenderMeshInstanced(rps[c.kind], kinds[c.kind].mesh, 0, c.all, n);
            }
        }
    }
}
