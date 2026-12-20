using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Whiskers
{
    // "Ver" (V / direcional pra baixo): perto da estatua ou de um gato, a camera sai da Izzy com ease, enquadra o
    // alvo e gira devagar em volta (segue o gato se ele andar). Dali: E fotografa esse enquadramento, P posta a
    // ultima foto no Whiskbook, F vira a camera livre (modo foto) ja olhando o alvo, Esc volta.
    // shortcut: a orbita nao desvia de parede/arvore; adicionar teste de colisao se o enquadramento entrar em algo
    public class ViewMode : MonoBehaviour
    {
        public static bool Active { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Active = false;   // Play rapido (sem domain reload): nao herda o modo Ver do Play anterior

        public float orbitDegreesPerSecond = 7f;
        public float blendSeconds = 0.7f;
        public float viewFov = 38f;

        Izzy izzy;
        PhotoMode photo;
        Whiskbook book;
        Camera cam;
        TopDownCamera follow;
        Viewable target, near;
        Ui.Prompt prompt;
        float t, blend, yaw0, fromFov;
        Vector3 focus, fromPos;
        Quaternion fromRot;
        PhotoMode.Photo? shot;

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            photo = GetComponent<PhotoMode>();
            book = GetComponent<Whiskbook>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (!Active)
            {
                near = izzy.Busy ? null : Viewable.Nearest(transform.position);
                bool view = (kb != null && kb.vKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame);
                if (view && near != null) Begin(near);
                return;
            }
            // F: o modo foto assume daqui (ele mesmo congela a Izzy e desliga a camera de seguir)
            if (photo != null && photo.Active) { Active = false; SetIzzyVisible(true); Ui.Show(panel, false); return; }
            if (target == null || !target.Available) { End(); return; }

            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { End(); return; }
            if ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) Snap();
            if (shot.HasValue && ((kb != null && kb.pKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame))) Post();
        }

        void Begin(Viewable v)
        {
            cam = Camera.main;
            if (cam == null) return;
            follow = cam.GetComponent<TopDownCamera>();
            target = v;
            Active = true;
            izzy.Frozen = true;
            if (follow != null) follow.enabled = false;
            fromPos = cam.transform.position; fromRot = cam.transform.rotation; fromFov = cam.fieldOfView;
            focus = v.Focus;
            var back = fromPos - focus; back.y = 0f;
            yaw0 = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;   // comeca do lado de onde a camera ja estava
            t = 0f; blend = 0f; shot = null;
            pitchNow = v.viewPitch; distNow = v.viewDistance;
            var face = v.transform.position - transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);   // a Izzy olha pro alvo
            Ui.Show(panel ?? BuildUi(), true);
            title.text = v.Title;
        }

        float pitchNow, distNow;

        readonly RaycastHit[] hits = new RaycastHit[32];   // reaproveitado (3 casts por quadro)
        float Clearance(Vector3 from, Vector3 dir, float max)
        {
            float dist = max;
            int count = Physics.SphereCastNonAlloc(from, 0.15f, dir, hits, max, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = hits[i];
                if (h.collider.transform.IsChildOf(transform) || h.collider.transform.IsChildOf(target.transform)) continue;
                if (h.distance > 0f) dist = Mathf.Min(dist, Mathf.Max(h.distance - 0.1f, 0.8f));
            }
            return dist;
        }

        Renderer[] izzyRenderers;
        bool izzyShown = true;
        void SetIzzyVisible(bool on)
        {
            if (on == izzyShown) return;
            izzyShown = on;
            izzyRenderers ??= GetComponentsInChildren<Renderer>();
            foreach (var r in izzyRenderers) if (r != null) r.enabled = on;
        }

        void End()
        {
            SetIzzyVisible(true);
            Active = false;
            target = null;
            izzy.Frozen = false;
            if (follow != null) follow.enabled = true;   // volta amortecida pro lugar e FOV dela
            Ui.Show(panel, false);
        }

        void LateUpdate()
        {
            if (!Active || target == null || cam == null) { if (!Active) ShowPrompt(); return; }
            prompt?.Hide();
            float dt = Time.deltaTime;
            t += dt;
            blend = Mathf.MoveTowards(blend, 1f, dt / blendSeconds);
            float e = blend * blend * (3f - 2f * blend);
            focus = Vector3.Lerp(focus, target.Focus, 1f - Mathf.Exp(-4f * dt));   // gato andando: o quadro acompanha macio
            // giro comeca parado e ganha velocidade devagar (ease in)
            float yaw = yaw0 + orbitDegreesPerSecond * (t - 1.5f * (1f - Mathf.Exp(-t / 1.5f)));
            // nao atravessa casinha, placa, fonte: se tem algo no caminho, sobe o angulo pra ver por cima;
            // se nem assim, encosta antes. Angulo muda macio (sem pulo de camera).
            float want = target.viewPitch, dist = target.viewDistance;
            for (int i = 0; i < 3; i++)
            {
                float p = target.viewPitch + i * 18f;
                float d = Clearance(focus, Quaternion.Euler(p, yaw, 0f) * Vector3.back, target.viewDistance);
                if (i == 0 || d > dist + 0.01f) { want = p; dist = d; }
                if (d >= target.viewDistance * 0.85f) break;
            }
            pitchNow = Mathf.Lerp(pitchNow, want, 1f - Mathf.Exp(-3f * dt));
            distNow = Mathf.Lerp(distNow, dist, 1f - Mathf.Exp(-6f * dt));
            var pos = focus + Quaternion.Euler(pitchNow, yaw, 0f) * Vector3.back * distNow;
            SetIzzyVisible(Vector3.Distance(pos, transform.position + Vector3.up * 0.8f) > 1.1f);   // camera colada nela: some
            var rot = Quaternion.LookRotation(focus - pos);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, pos, e), Quaternion.Slerp(fromRot, rot, e));
            cam.fieldOfView = Mathf.Lerp(fromFov, viewFov, e);
            Ui.Show(postHint, shot.HasValue);
        }

        void ShowPrompt()
        {
            prompt ??= new Ui.Prompt();
            if (near == null || izzy.Frozen) { prompt.Hide(); return; }
            prompt.Set(near.Focus + Vector3.up * 0.9f, near.Cat != null || near.GetComponent<HouseCat>() != null ? "pets" : "star", "Ver", true, "V");
        }

        void Snap()
        {
            if (photo == null) return;
            shot = photo.Snap(target.Cat, target.Title);
        }

        void Post()
        {
            if (book != null && shot.HasValue) book.Publish(shot.Value);
            shot = null;
        }

        // ---- interface: nome do alvo em cima, teclas embaixo ----
        VisualElement panel, postHint;
        Label title;

        VisualElement BuildUi()
        {
            panel = Ui.El("layer", Ui.Layer("screens"));
            panel.pickingMode = PickingMode.Ignore;
            var info = Ui.Chip("camera", "", "vf__info", panel);
            title = info.Q<Label>();
            var keys = Ui.El("vf__keys", panel);
            foreach (var (k, label) in new[] { ("E", "Fotografar"), ("P", "Postar"), ("F", "Câmera livre"), ("Esc", "Voltar") })
            {
                var h = Ui.El("chip hint", keys);
                Ui.Key(k, h);
                Ui.Text(label, "", h);
                if (k == "P") postHint = h;
            }
            Ui.Show(panel, false);
            return panel;
        }
    }
}
