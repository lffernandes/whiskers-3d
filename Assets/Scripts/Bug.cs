using UnityEngine;

namespace Whiskers
{
    // Borboletinha que o gato caca (HouseCat). Montada em codigo (corpo + 2 asas batendo), voa bamboleando em volta
    // de um ponto; no bote ela escapa pra perto (o gato tenta de novo) ou vai embora de vez e some.
    public class Bug : MonoBehaviour
    {
        static Material[] mats;
        static readonly string[] Colors = { "#F6D25C", "#FFFFFF", "#F4A15A", "#B9D7F2" };

        Vector3 anchor, vel;
        float groundY, seed, leaveAt = -1f;
        Transform wingL, wingR;

        public Vector3 Ground => new(transform.position.x, groundY, transform.position.z);

        public static Bug Spawn(Vector3 groundPos)
        {
            if (mats == null)
            {
                var sh = Shader.Find("Whiskers/Toon");
                mats = new Material[Colors.Length + 1];
                for (int i = 0; i <= Colors.Length; i++)
                {
                    ColorUtility.TryParseHtmlString(i < Colors.Length ? Colors[i] : "#3A3138", out var c);
                    mats[i] = new Material(sh); mats[i].SetColor("_BaseColor", c);
                }
            }
            var go = new GameObject("Borboleta");
            var b = go.AddComponent<Bug>();
            b.groundY = groundPos.y;
            b.anchor = groundPos + Vector3.up * 0.45f;
            b.seed = Random.value * 100f;
            go.transform.position = b.anchor;
            var wing = mats[Random.Range(0, Colors.Length)];
            Piece(go.transform, mats[Colors.Length], Vector3.zero, new Vector3(0.025f, 0.025f, 0.09f));
            b.wingL = new GameObject("AsaE").transform; b.wingL.SetParent(go.transform, false);
            b.wingR = new GameObject("AsaD").transform; b.wingR.SetParent(go.transform, false);
            Piece(b.wingL, wing, new Vector3(-0.055f, 0f, 0f), new Vector3(0.1f, 0.008f, 0.09f));
            Piece(b.wingR, wing, new Vector3(0.055f, 0f, 0f), new Vector3(0.1f, 0.008f, 0.09f));
            return b;
        }

        static void Piece(Transform parent, Material m, Vector3 pos, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
        }

        // Escapa do bote: pra perto (outra tentativa) ou embora de vez.
        public void Flee(Vector3 from, bool forGood)
        {
            var away = transform.position - from; away.y = 0f;
            away = (away.sqrMagnitude < 1e-4f ? Random.insideUnitSphere : away).normalized;
            away = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * away;
            if (forGood) { anchor += away * 6f + Vector3.up * 2.5f; leaveAt = Time.time + 6f; }
            else anchor = new Vector3(transform.position.x, groundY + 0.45f, transform.position.z) + away * Random.Range(1.0f, 1.6f);
            vel = away * 3f + Vector3.up * 2f;   // arrancada pra cima
        }

        public void Leave()
        {
            anchor += Vector3.up * 3f + Random.insideUnitSphere * 3f;
            if (leaveAt < 0f) leaveAt = Time.time + 3f;
        }

        void Update()
        {
            float t = Time.time + seed;
            // bamboleio em volta do ponto (ruido), mola amortecida puxando pra ele
            var wobble = new Vector3(Mathf.PerlinNoise(t * 0.9f, 0f) - 0.5f, (Mathf.PerlinNoise(0f, t * 1.3f) - 0.5f) * 0.6f, Mathf.PerlinNoise(t * 0.9f, 7f) - 0.5f) * 0.9f;
            vel += ((anchor + wobble) - transform.position) * 6f * Time.deltaTime;
            vel *= Mathf.Exp(-2.5f * Time.deltaTime);
            transform.position += vel * Time.deltaTime;
            if (transform.position.y < groundY + 0.12f) transform.position = new Vector3(transform.position.x, groundY + 0.12f, transform.position.z);
            var flat = new Vector3(vel.x, 0f, vel.z);
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 8f * Time.deltaTime);
            float flap = Mathf.Sin(t * 28f) * 55f;
            wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
            wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
            if (leaveAt > 0f && Time.time > leaveAt) Destroy(gameObject);
        }
    }
}
