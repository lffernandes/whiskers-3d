using UnityEngine;

namespace Whiskers
{
    // Passos da Izzy: o som sai quando o pe da animacao encosta no chao, e o tipo vem do material embaixo dela
    // (grama/terra, pedra/rua, madeira das casas e do pier). Clips em Resources/Passos/{Grama,Pedra,Madeira}.
    [RequireComponent(typeof(Izzy))]
    public class Footsteps : MonoBehaviour
    {
        public enum Surface { Pedra, Grama, Madeira }

        [Range(0f, 1f)] public float volume = 0.4f;
        [Tooltip("Altura (m) acima do pe parado que conta como pe no ar.")]
        public float liftThreshold = 0.025f;

        Izzy izzy;
        AudioSource source;
        Transform[] feet = new Transform[2];
        float[] rest = new float[2];
        bool[] up = new bool[2];
        float lastStep, distAcc;
        Vector3 lastPos;
        int lastClip = -1;
        AudioClip[][] clips;

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // passo da propria personagem: sem atenuar pela camera
            clips = new AudioClip[3][];
            for (int i = 0; i < 3; i++) clips[i] = Resources.LoadAll<AudioClip>($"Passos/{(Surface)i}");
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                feet[0] = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                feet[1] = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            lastPos = transform.position;
        }

        void Start()
        {
            for (int i = 0; i < 2; i++) if (feet[i] != null) rest[i] = feet[i].position.y - transform.position.y;
        }

        void Update()
        {
            var v = izzy.Velocity; v.y = 0f;
            float speed = v.magnitude;
            var moved = transform.position - lastPos; moved.y = 0f;
            lastPos = transform.position;
            if (speed < 0.3f) { up[0] = up[1] = false; distAcc = 0f; return; }

            if (feet[0] != null && feet[1] != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    float h = feet[i].position.y - transform.position.y - rest[i];
                    if (h > liftThreshold) up[i] = true;
                    else if (up[i] && h < liftThreshold * 0.5f) { up[i] = false; Step(speed); }
                }
            }
            else
            {
                // modelo sem esqueleto humano: um passo a cada passada
                distAcc += moved.magnitude;
                float stride = izzy.IsRunning ? 1.1f : 0.7f;
                if (distAcc >= stride) { distAcc -= stride; Step(speed); }
            }
        }

        void Step(float speed)
        {
            if (Time.time - lastStep < 0.16f) return;   // os dois pes no chao ao mesmo tempo nao viram dois passos
            lastStep = Time.time;
            var set = clips[(int)Under()];
            if (set.Length == 0) return;
            int k = Random.Range(0, set.Length);
            if (set.Length > 1 && k == lastClip) k = (k + 1) % set.Length;   // nunca o mesmo passo duas vezes seguidas
            lastClip = k;
            float loud = izzy.IsCrouching ? 0.35f : izzy.IsRunning ? 1.25f : 1f;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(set[k], volume * loud * Prefs.Now.effects / 100f);
        }

        Surface Under()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out var hit, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return Surface.Pedra;
            var r = hit.collider.GetComponent<Renderer>();
            return r != null && r.sharedMaterial != null ? Of(r.sharedMaterial.name) : Surface.Pedra;
        }

        public static Surface Of(string material)
        {
            if (material.StartsWith("Floor") && !material.Contains("Tile") || material.Contains("Pier") || material.Contains("Deck")
                || material.Contains("Madeira") || material.Contains("Tabua") || material.StartsWith("Casco"))
                return Surface.Madeira;
            if (material is "Ground" or "Grama" or "Canteiro" or "Morro" or "Areia" || material.StartsWith("Rug"))
                return Surface.Grama;
            return Surface.Pedra;
        }
    }
}
