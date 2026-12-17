using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Whiskers
{
    // Modo Camera Fotografica (GDD §8.1 passo 4, §12 sistema 12, §15.2).
    // F entra/sai; mouse ou stick direito mira; scroll ou LB/RB dao zoom; clique ou E tira a foto.
    // Nota 0-100 = enquadramento + tamanho do gato na foto + estabilidade; obstruido corta a nota.
    public class PhotoMode : MonoBehaviour
    {
        public struct Photo { public Texture2D image; public string catName; public int score; public StreetCat cat; public bool catHealthy; }
        public static readonly List<Photo> Album = new List<Photo>();
        public const int GoodPhoto = 60;

        // Album e' static: zera a cada Play mesmo com domain reload desligado.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAlbum() => Album.Clear();

        public float eyeHeight = 1.5f;
        public float aimSensitivity = 0.12f;
        public float padSensitivity = 90f;
        public float minFov = 20f, maxFov = 60f;
        public float zoomStep = 5f;

        public bool Active { get; private set; }
        public int LiveScore { get; private set; }
        public StreetCat LiveCat { get; private set; }

        Izzy izzy;
        Camera cam;
        TopDownCamera follow;
        float yaw, pitch, fov = 45f, stillTime, savedFov;
        Photo? lastShot;
        float lastShotUntil;

        void Awake() => izzy = GetComponent<Izzy>();

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;

            bool toggle = (kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool exit = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            var phone = GetComponent<Whiskbook>();
            var care = GetComponent<CareMenu>();
            if ((toggle || (Active && exit)) && (phone == null || !phone.Open) && (care == null || !care.IsOpen)) SetActive(!Active);
            if (!Active) return;

            Vector2 look = Vector2.zero;
            if (mouse != null) look += mouse.delta.ReadValue() * aimSensitivity;
            if (pad != null) look += pad.rightStick.ReadValue() * padSensitivity * Time.deltaTime;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -30f, 60f);

            float zoom = 0f;
            // Escala do scroll varia (120 por "clique" no Windows antigo, ~1 normalizado no Input System novo):
            // usa so o sinal, 5 graus de FOV por clique da rodinha.
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(wheel) > 0.01f) zoom -= Mathf.Sign(wheel) * zoomStep;
            // Gatilhos ja sao correr/agachar na Izzy; zoom no gamepad fica nos ombros.
            if (pad != null) zoom += ((pad.leftShoulder.isPressed ? 1f : 0f) - (pad.rightShoulder.isPressed ? 1f : 0f)) * 40f * Time.deltaTime;
            fov = Mathf.Clamp(fov + zoom, minFov, maxFov);

            // Estabilidade: tempo desde o ultimo movimento de mira/zoom.
            stillTime = look.sqrMagnitude > 0.01f || Mathf.Abs(zoom) > 0.01f ? 0f : stillTime + Time.deltaTime;

            PlaceCamera();
            (LiveCat, LiveScore) = Evaluate();

            bool shoot = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (shoot) Shoot();
        }

        public void SetActive(bool on)
        {
            cam = Camera.main;
            if (cam == null) return;
            follow = cam.GetComponent<TopDownCamera>();
            Active = on;
            izzy.Frozen = on;
            if (follow != null) follow.enabled = !on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            // Camera fica na altura dos olhos da Izzy: esconde o corpo dela pra nao aparecer na foto.
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !on;
            if (on)
            {
                savedFov = cam.fieldOfView;
                yaw = transform.eulerAngles.y;
                pitch = 20f;
                fov = 45f;
                stillTime = 0f;
                PlaceCamera();
            }
            else cam.fieldOfView = savedFov;
        }

        void PlaceCamera()
        {
            cam.transform.SetPositionAndRotation(transform.position + Vector3.up * (izzy.IsCrouching ? eyeHeight * 0.6f : eyeHeight), Quaternion.Euler(pitch, yaw, 0f));
            cam.fieldOfView = fov;
        }

        (StreetCat, int) Evaluate()
        {
            StreetCat best = null;
            int bestScore = 0;
            foreach (var c in FindObjectsByType<StreetCat>())
            {
                int s = Score(c);
                if (s > bestScore) { best = c; bestScore = s; }
            }
            return (best, bestScore);
        }

        int Score(StreetCat c)
        {
            Vector3 center = c.transform.position + Vector3.up * 0.25f;
            Vector3 vp = cam.WorldToViewportPoint(center);
            if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return 0;

            // Zera a 0.45 do centro: gato encostado na borda (cortado) nao pode virar foto boa.
            float centering = 1f - Mathf.Clamp01(Vector2.Distance(vp, new Vector2(0.5f, 0.5f)) / 0.45f);

            // Fracao da altura da foto ocupada pelo gato (~0.5 m de corpo); ideal entre 25% e 60%.
            float top = cam.WorldToViewportPoint(c.transform.position + Vector3.up * 0.5f).y;
            float bottom = cam.WorldToViewportPoint(c.transform.position).y;
            float frac = Mathf.Abs(top - bottom);
            float size = frac < 0.25f ? frac / 0.25f : frac > 0.6f ? Mathf.Max(0f, 1f - (frac - 0.6f) / 0.4f) : 1f;

            float steady = Mathf.Clamp01(stillTime / 0.5f);
            // Tremida tira ate 40% da nota (GDD §15.3: Energia baixa vai mexer aqui depois).
            float score = 100f * (0.5f * centering + 0.5f * size) * (0.6f + 0.4f * steady);

            // Gato nao tem collider: qualquer acerto antes dele e' obstrucao.
            Vector3 from = cam.transform.position;
            if (Physics.Raycast(from, center - from, Vector3.Distance(from, center) - 0.1f)) score *= 0.3f;
            return Mathf.RoundToInt(score);
        }

        public void Shoot()
        {
            const int W = 640, H = 360;
            var rt = RenderTexture.GetTemporary(W, H, 24);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);

            var photo = new Photo { image = tex, catName = LiveCat != null ? LiveCat.catName : null, score = LiveCat != null ? LiveScore : 0, cat = LiveCat, catHealthy = LiveCat != null && LiveCat.Healthy };
            Album.Add(photo);
            lastShot = photo;
            lastShotUntil = Time.unscaledTime + 3f;

            // shortcut: PNG solto pra conferir a foto fora do jogo; vira parte do save quando o save existir.
            string dir = Path.Combine(Application.persistentDataPath, "Photos");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"foto_{Album.Count:D3}.png"), tex.EncodeToPNG());
            Debug.Log($"[Photo] #{Album.Count} gato={photo.catName ?? "nenhum"} nota={photo.score}");
        }

        void OnGUI()
        {
            if (Active)
            {
                // Visor: cantos do quadro + nota ao vivo (verde = foto boa).
                float w = Screen.width, h = Screen.height, m = 40f, l = 40f;
                GUI.color = LiveScore >= GoodPhoto ? new Color(0.45f, 0.8f, 0.4f) : Color.white;
                foreach (var (x, y, dx, dy) in new[] { (m, m, 1, 1), (w - m, m, -1, 1), (m, h - m, 1, -1), (w - m, h - m, -1, -1) })
                {
                    GUI.DrawTexture(new Rect(dx > 0 ? x : x - l, y - 2f, l, 3f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x - 1f, dy > 0 ? y : y - l, 3f, l), Texture2D.whiteTexture);
                }
                GUI.DrawTexture(new Rect(w / 2f - 6f, h / 2f - 1f, 12f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w / 2f - 1f, h / 2f - 6f, 2f, 12f), Texture2D.whiteTexture);
                string label = LiveCat != null ? $"{LiveCat.catName}  nota {LiveScore}" : "nenhum gato no quadro";
                GUI.Label(new Rect(m, h - m - 28f, 400f, 24f), label);
                GUI.Label(new Rect(w - m - 300f, h - m - 28f, 300f, 24f), "[clique/E] foto  [scroll] zoom  [F] sair");
                GUI.color = Color.white;
            }

            if (lastShot.HasValue && Time.unscaledTime < lastShotUntil)
            {
                var p = lastShot.Value;
                var r = new Rect(Screen.width - 260f, 20f, 240f, 135f);
                GUI.DrawTexture(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 30f), Texture2D.whiteTexture);
                GUI.DrawTexture(r, p.image);
                GUI.color = Color.black;
                GUI.Label(new Rect(r.x, r.yMax + 2f, r.width, 22f), p.catName == null ? "sem gato" : $"{p.catName}: {p.score}{(p.score >= GoodPhoto ? "  foto boa!" : "")}");
                GUI.color = Color.white;
            }
        }
    }
}
