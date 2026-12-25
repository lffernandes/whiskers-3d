using System.Collections.Generic;
using UnityEngine;

namespace Whiskers
{
    // Passos da Izzy: o som sai quando o pe da animacao encosta no chao, e o tipo vem do material embaixo dela
    // (grama/terra, pedra/rua, areia, madeira das casas e do pier). Clips em Resources/Passos/. Rua e calcada soltam poeira; areia espalha.
    [RequireComponent(typeof(Izzy))]
    public class Footsteps : MonoBehaviour
    {
        public enum Surface { Pedra, Grama, Madeira, Areia }

        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Volume de cada piso: Pedra, Grama, Madeira, Areia.")]
        public float[] loudness = { 0.45f, 0.85f, 0.4f, 0.75f };
        public ParticleSystem dust, sand, grains;
        [Tooltip("Altura (m) acima do pe parado que conta como pe no ar.")]
        public float liftThreshold = 0.025f;

        Izzy izzy;
        Transform[] feet = new Transform[2];
        float[] rest = new float[2];
        bool[] up = new bool[2];
        float lastStep, distAcc;
        Vector3 lastPos;
        float lastYaw;
        bool crouched, ran;
        readonly List<AudioClip>[] clips = new List<AudioClip>[4];

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            for (int i = 0; i < 4; i++) clips[i] = new List<AudioClip>(Resources.LoadAll<AudioClip>($"Passos/{(Surface)i}"));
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
            Cloth();
            if (speed < 0.3f)
            {
                // parou com um pe no ar: ele ainda pousa, mais leve
                if ((up[0] || up[1]) && distAcc > 0f) Step(speed, 0.5f);
                up[0] = up[1] = false; distAcc = 0f;
                return;
            }

            if (feet[0] != null && feet[1] != null)
            {
                distAcc = 1f;
                for (int i = 0; i < 2; i++)
                {
                    float h = feet[i].position.y - transform.position.y - rest[i];
                    // correndo, o pe pousa sem baixar tanto quanto parado: o limite de pouso acompanha
                    if (h > liftThreshold * 2f) up[i] = true;
                    else if (up[i] && h < liftThreshold * Mathf.Lerp(0.5f, 1.5f, Mathf.InverseLerp(3f, 5.5f, speed))) { up[i] = false; Step(speed, 1f, feet[i]); }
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

        // Roupa quando abaixa, levanta ou arranca correndo; sola quando gira no lugar.
        void Cloth()
        {
            float yaw = transform.eulerAngles.y, turn = Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) / Mathf.Max(Time.deltaTime, 1e-4f);
            lastYaw = yaw;
            bool run = izzy.IsRunning && izzy.Velocity.sqrMagnitude > 4f;
            if (izzy.IsCrouching != crouched || run && !ran) Sound.Play("roupa", 0.22f, gap: 0.7f);
            crouched = izzy.IsCrouching; ran = run;
            if (turn > 260f && izzy.Velocity.sqrMagnitude < 1f) Sound.Play("giro", 0.18f, gap: 0.6f);
        }

        void Step(float speed, float weight = 1f, Transform foot = null)
        {
            if (Time.time - lastStep < 0.16f) return;   // os dois pes no chao ao mesmo tempo nao viram dois passos
            lastStep = Time.time;
            var floor = Under(transform.position, out var material);
            float loud = izzy.IsCrouching ? 0.35f : izzy.IsRunning ? 1.25f : 1f;
            Sound.Play(StepName[(int)floor], clips[(int)floor], volume * loudness[(int)floor] * loud * weight, izzy.IsRunning ? 1.03f : izzy.IsCrouching ? 0.96f : 1f);
            if (!izzy.IsCrouching && !Prefs.Now.reduceMotion) Kick(floor, material, foot != null ? foot.position : transform.position);
        }

        // O que o pe levanta do chao: poeira na rua e na calcada, graos e um sopro de areia na praia. Piso de loja nao tem poeira.
        void Kick(Surface floor, string material, Vector3 at)
        {
            if (dust == null || floor is not (Surface.Pedra or Surface.Areia) || material.StartsWith("Floor")) return;
            bool run = izzy.IsRunning;
            at.y = transform.position.y + 0.03f;
            var back = -izzy.Velocity.normalized;
            if (floor == Surface.Pedra) { Puff(dust, run ? 7 : 4, at, back * (run ? 0.6f : 0.3f) + Vector3.up * 0.28f, 0.28f); return; }
            Puff(sand, run ? 5 : 3, at, back * 0.35f + Vector3.up * 0.25f, 0.25f);
            Puff(grains, run ? 20 : 11, at, back * (run ? 1.2f : 0.7f) + Vector3.up * (run ? 1.8f : 1.35f), 0.75f);
        }
        static void Puff(ParticleSystem p, int n, Vector3 at, Vector3 push, float spread)
        {
            // material sem luz propria: o periodo do dia escurece por aqui (senao a poeira brilhava de noite)
            var sun = GameTime.Instance != null ? GameTime.Instance.sun : null;
            float day = sun == null ? 1f : Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.15f, 0.9f, sun.intensity));
            var c = p.main.startColor.colorMax; var e = new ParticleSystem.EmitParams { position = at, startColor = new Color(c.r * day, c.g * day, c.b * day, c.a) };
            for (int i = 0; i < n; i++)
            {
                e.position = at + new Vector3(Random.Range(-0.05f, 0.05f), 0f, Random.Range(-0.05f, 0.05f));
                e.velocity = push * Random.Range(0.6f, 1.2f) + new Vector3(Random.Range(-spread, spread), 0f, Random.Range(-spread, spread));
                p.Emit(e, 1);
            }
        }

        static readonly string[] StepName = { "passo_pedra", "passo_grama", "passo_madeira", "passo_areia" };

        /// <summary>Piso embaixo deste ponto.</summary>
        public static Surface Under(Vector3 p) => Under(p, out _);
        public static Surface Under(Vector3 p, out string material)
        {
            material = "";
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return Surface.Pedra;
            var r = hit.collider.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return Surface.Pedra;
            material = r.sharedMaterial.name;
            // chao, rua e calcada viram areia aos poucos chegando na praia: o peso vai na uv (GreyboxBuilder.Ribbon e Island)
            if (material is "Ground" or "Road" or "Calcada" or "MeioFio" && hit.collider is MeshCollider && hit.textureCoord.x > 0.5f) return Surface.Areia;
            return Of(material);
        }

        public static Surface Of(string material)
        {
            if (material.StartsWith("Floor") && !material.Contains("Tile") || material.Contains("Pier") || material.Contains("Deck")
                || material.Contains("Madeira") || material.Contains("Tabua") || material.StartsWith("Casco"))
                return Surface.Madeira;
            if (material is "Ground" or "Grama" or "Canteiro" or "Morro" || material.StartsWith("Rug"))
                return Surface.Grama;
            return material == "Areia" ? Surface.Areia : Surface.Pedra;
        }
    }
}
