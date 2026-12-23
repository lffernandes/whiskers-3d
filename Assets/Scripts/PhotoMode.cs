using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Modo Camera Fotografica (GDD §8.1 passo 4, §12 sistema 12, §15.2).
    // F entra/sai; mouse ou stick direito mira; scroll ou LB/RB dao zoom; clique ou E tira a foto.
    // Nota 0-100 = enquadramento + tamanho do gato na foto + estabilidade; obstruido corta a nota.
    public class PhotoMode : MonoBehaviour
    {
        public struct Photo { public int file; public Texture2D image; public string subject; public string catName; public int score; public StreetCat cat; public bool catHealthy; }
        public static readonly List<Photo> Album = new List<Photo>();
        public const int GoodPhoto = 60;

        // Album e' static: zera a cada Play mesmo com domain reload desligado.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetAlbum() { foreach (var p in Album) if (p.image != null) Destroy(p.image); Album.Clear(); Taken = 0; }
        // Album guarda as ultimas MaxAlbum fotos na RAM (~0,7 MB cada); a que sai e liberada se nao foi publicada (auditoria item 5).
        public const int MaxAlbum = 60;
        public static int Taken { get; private set; }   // conta fotos tiradas (o album para em MaxAlbum, o contador nao)

        // As fotos ficam em PNG fora do save.json; o save guarda so o numero de cada uma.
        static string FileOf(int n) => Path.Combine(Application.persistentDataPath, "Photos", $"foto_{n:D3}.png");

        /// <summary>Foto pelo numero: a do album, ou lida do disco. Nulo se o arquivo sumiu.</summary>
        public static Texture2D ImageOf(int file)
        {
            foreach (var p in Album) if (p.file == file) return p.image;
            if (file <= 0 || !File.Exists(FileOf(file))) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (tex.LoadImage(File.ReadAllBytes(FileOf(file)))) return tex;
            Destroy(tex);
            return null;
        }

        public static void Write(SaveData d)
        {
            d.photosTaken = Taken;
            foreach (var p in Album) d.album.Add(new SaveData.Photo { file = p.file, score = p.score, subject = p.subject, cat = p.catName, healthy = p.catHealthy });
        }

        public static void Read(SaveData d)
        {
            Taken = d.photosTaken;
            foreach (var p in d.album)
            {
                var image = ImageOf(p.file);
                // JsonUtility grava texto nulo como vazio; aqui nulo quer dizer "sem gato"
                if (image != null) Album.Add(new Photo { file = p.file, image = image, score = p.score, subject = OrNull(p.subject), catName = OrNull(p.cat), catHealthy = p.healthy });
            }
        }

        static string OrNull(string s) => string.IsNullOrEmpty(s) ? null : s;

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
        float yaw, pitch, fov = 45f, stillTime;
        float blend = 1f;                     // entrada: da vista de cima pra altura dos olhos com ease (0..1)
        Vector3 fromPos; Quaternion fromRot; float fromFov;
        const float BlendSeconds = 0.45f;
        Photo? lastShot;
        float lastShotUntil;

        void Awake() => izzy = GetComponent<Izzy>();

        void Update()
        {
            var mouse = Mouse.current;
            bool toggle = Controls.Photo.WasPressedThisFrame(), exit = Controls.Cancel.WasPressedThisFrame();
            // F no modo Ver passa pra foto; fora disso so abre com ninguem segurando a Izzy
            if (Active ? (toggle || exit) : toggle && (!izzy.Busy || ViewMode.Active)) SetActive(!Active);
            if (!Active) return;

            Vector2 look = Vector2.zero;
            if (mouse != null) look += mouse.delta.ReadValue() * aimSensitivity;
            if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * padSensitivity * Time.deltaTime;
            look *= Prefs.Now.sensitivity / 100f;
            if (Prefs.Now.invertY) look.y = -look.y;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -30f, 60f);

            float zoom = 0f;
            // Escala do scroll varia (120 por "clique" no Windows antigo, ~1 normalizado no Input System novo):
            // usa so o sinal, 5 graus de FOV por clique da rodinha.
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(wheel) > 0.01f) zoom -= Mathf.Sign(wheel) * zoomStep;
            zoom += ((Controls.ZoomOut.IsPressed() ? 1f : 0f) - (Controls.ZoomIn.IsPressed() ? 1f : 0f)) * 40f * Time.deltaTime;
            fov = Mathf.Clamp(fov + zoom, minFov, maxFov);

            // Estabilidade: tempo desde o ultimo movimento de mira/zoom.
            stillTime = look.sqrMagnitude > 0.01f || Mathf.Abs(zoom) > 0.01f ? 0f : stillTime + Time.deltaTime;

            PlaceCamera();
            (LiveCat, LiveScore) = Evaluate();

            bool shoot = (mouse != null && mouse.leftButton.wasPressedThisFrame) || Controls.Shoot.WasPressedThisFrame();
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
            UnityEngine.Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            // Camera fica na altura dos olhos da Izzy: esconde o corpo dela pra nao aparecer na foto.
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !on;
            if (on)
            {
                yaw = transform.eulerAngles.y;
                pitch = 20f;
                fov = 45f;
                stillTime = 0f;
                fromPos = cam.transform.position; fromRot = cam.transform.rotation; fromFov = cam.fieldOfView;
                blend = 0f;
                PlaceCamera();
            }
            // saida: a TopDownCamera volta sozinha pro lugar e pro FOV dela com amortecimento (sem corte seco)
        }

        void PlaceCamera()
        {
            var pos = transform.position + Vector3.up * (izzy.IsCrouching ? eyeHeight * 0.6f : eyeHeight);
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            blend = Mathf.MoveTowards(blend, 1f, Time.deltaTime / BlendSeconds);
            float e = blend * blend * (3f - 2f * blend);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, pos, e), Quaternion.Slerp(fromRot, rot, e));
            cam.fieldOfView = Mathf.Lerp(fromFov, fov, e);
        }

        (StreetCat, int) Evaluate()
        {
            StreetCat best = null;
            int bestScore = 0;
            foreach (var c in FindObjectsByType<StreetCat>())
            {
                if (c.CurrentState == StreetCat.State.Captured) continue;   // na caixa nao vale foto: tem que soltar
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

        // Foto do enquadramento atual da camera principal (acao Ver): mesma nota e album do modo foto.
        public Photo Snap(StreetCat cat, string subject = null)
        {
            pendingSubject = subject;
            cam = Camera.main;
            LiveCat = cat;
            LiveScore = cat != null ? Score(cat) : 0;
            Shoot();
            return lastShot.Value;
        }

        string pendingSubject;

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

            var photo = new Photo { file = Taken + 1, subject = pendingSubject, image = tex, catName = LiveCat != null ? LiveCat.catName : null, score = LiveCat != null ? LiveScore : 0, cat = LiveCat, catHealthy = LiveCat != null && LiveCat.Healthy };
            pendingSubject = null;
            Album.Add(photo);
            Taken++;
            if (Album.Count > MaxAlbum)
            {
                var old = Album[0].image;
                Album.RemoveAt(0);
                var book = GetComponent<Whiskbook>();
                if (old != null && (book == null || !book.Published(old))) Destroy(old);
            }
            lastShot = photo;
            lastShotUntil = Time.unscaledTime + 3f;

            Directory.CreateDirectory(Path.GetDirectoryName(FileOf(photo.file)));
            File.WriteAllBytes(FileOf(photo.file), tex.EncodeToPNG());
            Debug.Log($"[Photo] #{Taken} gato={photo.catName ?? "nenhum"} nota={photo.score}");
        }

        // Visor (cantos do quadro, mira, nota ao vivo; verde = foto boa) e a polaroid da ultima foto.
        VisualElement finder, info, polaroid, polaroidImage;
        Label infoText, polaroidText;

        void BuildUi()
        {
            finder = Ui.El("layer", Ui.Layer("screens"));
            finder.pickingMode = PickingMode.Ignore;
            foreach (var (h, v) in new[] { ("left", "top"), ("right", "top"), ("left", "bottom"), ("right", "bottom") })
            {
                var c = Ui.El("vf__corner", finder);
                // Cada canto desenha so os dois lados que formam o "L".
                if (h == "left") { c.style.left = 40; c.style.borderLeftWidth = 5; } else { c.style.right = 40; c.style.borderRightWidth = 5; }
                if (v == "top") { c.style.top = 40; c.style.borderTopWidth = 5; } else { c.style.bottom = 40; c.style.borderBottomWidth = 5; }
            }
            Ui.El("vf__cross", finder);
            info = Ui.Chip("photo_camera", "", "vf__info", finder);
            infoText = info.Q<Label>();
            var keys = Ui.El("vf__keys", finder);
            foreach (var (k, label) in new[] { ("Shoot", "Foto"), ("ZoomIn", "Aproximar"), ("ZoomOut", "Afastar"), ("Cancel", "Voltar") })
            {
                var h = Ui.El("chip hint", keys);
                Ui.Key(k, h);
                Ui.Text(label, "", h);
            }
            Ui.Show(finder, false);

            polaroid = Ui.El("polaroid", Ui.Layer("toasts"));
            polaroid.pickingMode = PickingMode.Ignore;
            polaroidImage = Ui.El("photo", polaroid);
            polaroidText = Ui.Text("", "strong", polaroid);
            Ui.Show(polaroid, false);
        }

        void LateUpdate()
        {
            if (finder == null) BuildUi();
            Ui.Show(finder, Active);
            if (Active)
            {
                finder.EnableInClassList("vf--good", LiveScore >= GoodPhoto);
                info.EnableInClassList("chip--leaf", LiveScore >= GoodPhoto);
                infoText.text = LiveCat != null ? $"{LiveCat.catName} · nota {LiveScore}" : "Nenhum gato no quadro";
            }
            bool showShot = lastShot.HasValue && Time.unscaledTime < lastShotUntil;
            Ui.Show(polaroid, showShot);
            if (showShot)
            {
                var p = lastShot.Value;
                polaroidImage.style.backgroundImage = p.image;
                polaroidText.text = p.catName == null ? (p.subject ?? "Sem gato") : $"{p.catName} · nota {p.score}{(p.score >= GoodPhoto ? "  foto boa!" : "")}";
            }
        }
    }
}
