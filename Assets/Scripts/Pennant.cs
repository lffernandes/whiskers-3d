using UnityEngine;

namespace Whiskers
{
    // Bandeira: balanca presa pela borda, no mesmo vento das plantas. Vai no pai; mexe nos filhos de nome "Bandeir...".
    public class Pennant : MonoBehaviour
    {
        public Vector3 hinge = Vector3.up * 0.11f;   // do meio do pano ate onde ele prende (local do pano)
        public Vector3 axis = Vector3.forward;       // em volta do que gira (local do pano)
        public float rest = 6f, swing = 14f;         // graus: inclinacao da brisa e balanco

        /// <summary>Pano de varal: o eixo da peca ja e a borda de cima, e o fio corre em x.</summary>
        public void Hang() { hinge = Vector3.zero; axis = Vector3.right; rest = 4f; swing = 9f; }

        Transform[] cloth; Vector3[] at; Quaternion[] rot;

        void Start()
        {
            cloth = System.Array.FindAll(GetComponentsInChildren<Transform>(), t => t.name.StartsWith("Bandeir") && t != transform);
            at = System.Array.ConvertAll(cloth, t => t.localPosition); rot = System.Array.ConvertAll(cloth, t => t.localRotation);
        }

        void Update()
        {
            for (int i = 0; i < cloth.Length; i++)
            {
                float ph = i * 0.9f;
                var turn = Quaternion.AngleAxis((rest + swing * Mathf.Sin(Wind.Clock * 1.9f + ph) + 0.35f * swing * Mathf.Sin(Wind.Clock * 5.3f + ph * 2f)) * Wind.Low, axis);
                cloth[i].SetLocalPositionAndRotation(at[i] + rot[i] * (hinge - turn * hinge), rot[i] * turn);
            }
        }
    }
}
