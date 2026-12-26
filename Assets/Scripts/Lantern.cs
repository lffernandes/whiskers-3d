using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Lanterna da Izzy (GDD §9.2 Trilha 2): vai na mao esquerda e ilumina pra onde ela olha.
    // Tocar o botao acende e apaga (na mochila, ja tira e acende); segurar guarda. Mouse ou analogico direito apontam; sem
    // apontar, o facho vai na frente dela. Durante uma acao, no barco e deitada a lanterna espera na mochila e volta sozinha.
    [DefaultExecutionOrder(610)]   // depois das maos (600): o cabo sai dos ossos ja no lugar
    public class Lantern : MonoBehaviour
    {
        [Header("Bateria (o gasto se ajusta so aqui)")]
        [Tooltip("Segundos acesa com a bateria cheia. O GDD nao define: valor provisorio.")]
        public float batterySeconds = 90f;
        public float lowBattery = 20f;
        [Header("Facho")]
        public float intensity = 22f;
        public float range = 13f;
        [Tooltip("Ate onde o braco aponta sem virar o corpo (graus).")]
        public float sideAngle = 55f;
        [Tooltip("Inclinacao do facho: solto, e os limites pra cima e pra baixo (graus).")]
        public float restPitch = -4f, upPitch = 12f, downPitch = -32f;

        public float Battery { get; private set; } = 100f;
        /// <summary>Tirada da mochila.</summary>
        public bool Out { get; private set; }
        public bool On { get; private set; }
        public bool Low => Battery < lowBattery;
        /// <summary>Carga por extenso: a cor da barra nunca conta sozinha.</summary>
        public string Charge => Battery <= 0f ? "Vazia" : Low ? $"Fraca {Mathf.CeilToInt(Battery)}%" : $"{Mathf.CeilToInt(Battery)}%";
        /// <summary>Iluminando de verdade agora.</summary>
        public bool Lit => On && drawn >= 1f;
        public Light Beam => beam;

        const float HoldTime = 0.45f, DrawTime = 0.75f, Radius = 0.0185f;
        const string Empty = "A bateria da lanterna acabou. Ela recarrega quando a Izzy dorme à noite.";

        Izzy izzy; IzzyHands hands;
        Inventory Bag => bag != null ? bag : bag = GetComponent<Inventory>();
        Inventory bag;
        GameObject model; Light beam; Renderer glow;
        Func<Vector3> grip, way;
        bool warned, swallow = true, occludes = true;
        float pressedAt, drawn, power, exposure = 1f;
        float yaw, yawSpeed, pitch, pitchSpeed, aimUntil;
        bool aiming;
        Vector3 aim;   // no mundo

        void Awake()
        {
            izzy = GetComponent<Izzy>();
            grip = Grip; way = Way;
            pitch = restPitch;
            occludes = GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset rp || rp.supportsAdditionalLightShadows;
        }

        void OnEnable() => GameTime.PeriodChanged += OnPeriod;
        void OnDisable() { GameTime.PeriodChanged -= OnPeriod; if (izzy != null) izzy.Face = null; }

        // Dormiu e o dia virou: bateria carregada de novo.
        void OnPeriod(GameTime.Period p)
        {
            if (p == GameTime.Period.Manha && GameTime.Instance != null && GameTime.Instance.Turned) { Battery = 100f; warned = false; }   // abrir o jogo salvo de manha nao recarrega
        }

        public void Write(SaveData d) { d.battery = Battery; d.lanternOut = Out; }
        public void Read(SaveData d) { Battery = Mathf.Clamp(d.battery, 0f, 100f); warned = Low; On = false; Out = d.lanternOut && Bag.Has("lanterna"); }

        /// <summary>Acende ou apaga. Sem carga fica apagada e diz por que.</summary>
        public void Set(bool on)
        {
            if (on && !Bag.Has("lanterna")) return;
            if (on && Battery <= 0f) { Say(Empty); return; }
            if (on) Out = true;
            On = on;
        }

        /// <summary>Tira da mochila ou guarda (guardada fica sempre apagada).</summary>
        public void Carry(bool take) { Out = take && Bag.Has("lanterna"); if (!Out) On = false; }

        /// <summary>Gasta a bateria por este tempo acesa.</summary>
        public void Spend(float seconds)
        {
            Battery = Mathf.Max(0f, Battery - 100f / batterySeconds * seconds);
            if (Battery <= 0f) { On = false; Say(Empty); }
            else if (Low && !warned) { warned = true; Say("A bateria da lanterna está fraca."); }
        }

        void Update()
        {
            if (hands == null) hands = GetComponentInChildren<IzzyHands>();
            bool free = !Menus.Open && !Loading.Busy && !izzy.Frozen;
            Buttons(free);

            // quem precisa da mao passa na frente; ela volta quando a acao acaba
            bool want = Out && !izzy.Acting && izzy.Led == null && !izzy.Lying && hands != null;
            drawn = Mathf.MoveTowards(drawn, want ? 1f : 0f, Time.deltaTime / DrawTime * (izzy.Acting ? 2f : 1f));
            if (hands != null)
            {
                if (drawn > 0f) { if (!hands.Carry(grip, way)) drawn = 0f; }
                else hands.Uncarry(grip);
            }
            Look(free && want);
            if (Lit && free) Spend(Time.deltaTime);
        }

        void Buttons(bool free)
        {
            if (!free) { swallow = true; return; }
            if (Controls.Lantern.WasPressedThisFrame())
            {
                swallow = !Out; pressedAt = Time.time;
                if (!Bag.Has("lanterna")) Say("A Izzy ainda não pegou a lanterna. Ela está na mesa da sala, em casa.");
                else if (!Out) { Set(true); if (On) Sound.Ui("ui_item"); }
            }
            if (swallow) return;
            if (Controls.Lantern.IsPressed()) { if (Time.time - pressedAt > HoldTime) { swallow = true; Carry(false); Sound.Ui("ui_item"); } }
            else { swallow = true; Set(!On); Sound.Ui("ui_item"); }
        }

        // Pra onde ela olha: mouse ou analogico direito por cima; andando sem apontar, volta pra frente aos poucos.
        void Look(bool free)
        {
            var cam = Camera.main;
            bool still = izzy.Velocity.sqrMagnitude < 0.04f;
            var forward = transform.forward;
            if (free && cam != null)
            {
                var stick = Controls.UsingPad ? Controls.Look.ReadValue<Vector2>() : Vector2.zero;
                var mouse = Controls.UsingPad ? null : Mouse.current;
                if (stick.magnitude > 0.35f) { Aim(Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * new Vector3(stick.x, 0f, stick.y).normalized + Vector3.up * Mathf.Tan(restPitch * Mathf.Deg2Rad)); aimUntil = Time.time + 1.2f; }
                else if (mouse != null)
                {
                    if (mouse.delta.ReadValue().sqrMagnitude > 0.5f) aimUntil = Time.time + 2.5f;
                    if (aimUntil > Time.time)
                    {
                        var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                        bool ground = new Plane(Vector3.up, transform.position).Raycast(ray, out float t) && t < 60f;
                        var to = ground ? ray.GetPoint(t) - (transform.position + Vector3.up * 0.75f) : Vector3.ProjectOnPlane(ray.direction, Vector3.up).normalized;
                        if (new Vector2(to.x, to.z).sqrMagnitude > 0.16f) Aim(to);   // em cima dela mesma: fica como estava
                    }
                }
                if (still && aiming) aimUntil = Mathf.Max(aimUntil, Time.time + 0.2f);   // parada, continua olhando pra la
            }
            aiming = free && aimUntil > Time.time;

            float side = 0f, tilt = restPitch;
            izzy.Face = null;
            if (aiming)
            {
                var flat = new Vector3(aim.x, 0f, aim.z);
                side = Vector3.SignedAngle(forward, flat, Vector3.up);
                tilt = Mathf.Clamp(Mathf.Atan2(aim.y, flat.magnitude) * Mathf.Rad2Deg, downPitch, upPitch);
                // longe demais pro braco: parada, o corpo vira junto; andando, o caminho manda
                if (still && Mathf.Abs(side) > sideAngle) turning = true;
                if (!still || Mathf.Abs(side) < 10f) turning = false;
                if (turning) izzy.Face = flat;
                else if (!still && Mathf.Abs(side) > 120f) side = 0f;
            }
            else
            {
                turning = false;
                if (izzy.Heading is { } h) side = Mathf.Clamp(Vector3.SignedAngle(forward, h, Vector3.up) * 0.5f, -30f, 30f);   // na curva o facho vai antes do corpo
            }
            yaw = Mathf.SmoothDamp(yaw, Mathf.Clamp(side, -sideAngle, sideAngle), ref yawSpeed, 0.09f);
            pitch = Mathf.SmoothDamp(pitch, tilt, ref pitchSpeed, 0.12f);
            if (hands != null) hands.glance = aiming && drawn > 0.5f ? glance ??= () => hands.LeftShoulder + Vector3.up * 0.25f + Direction * 4f : null;
        }
        bool turning;
        Func<Vector3> glance;
        void Aim(Vector3 to) { aim = to; aiming = true; }

        /// <summary>Direcao do facho no mundo.</summary>
        public Vector3 Direction => Quaternion.Euler(-pitch, transform.eulerAngles.y + yaw, 0f) * Vector3.forward;

        // ---- a mao: primeiro busca a lanterna do lado da mochila, depois traz pra frente
        float Forth => Ease.InOut(Mathf.Clamp01((drawn - 0.5f) / 0.5f));
        Vector3 Grip()
        {
            var turn = Quaternion.Euler(0f, transform.eulerAngles.y + yaw * 0.6f, 0f);
            var front = hands.LeftShoulder + turn * new Vector3(-0.02f, -0.30f, 0.21f);
            var side = hands.LeftShoulder + transform.rotation * new Vector3(-0.10f, -0.36f, -0.10f);
            return Vector3.Lerp(side, front, Forth);
        }
        Vector3 Way() => Vector3.Slerp(transform.rotation * new Vector3(-0.1f, -0.9f, 0.4f).normalized, Direction, Forth);

        void LateUpdate()
        {
            Show();
            Chip();
        }

        void Show()
        {
            bool visible = drawn > 0.5f;
            if (visible && model == null)
            {
                model = Props.Spawn("Lanterna", transform);
                if (model == null) return;
                beam = model.GetComponentInChildren<Light>(true);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true)) if (r.name == "Brilho") glow = r;
                beam.range = range;
            }
            if (model == null) return;
            if (model.activeSelf != visible) model.SetActive(visible);
            power = visible ? Mathf.MoveTowards(power, Lit ? 1f : 0f, Time.deltaTime * (Lit ? 7f : Battery <= 0f ? 1.1f : 7f)) : 0f;   // sem carga ela morre devagar
            if (!visible) return;
            var at = hands.LeftGrip(Radius);
            model.transform.SetPositionAndRotation(at.position, at.rotation);

            beam.enabled = glow.enabled = power > 0.01f;
            if (!beam.enabled) return;
            // colada na parede o vidro nao pode sair do outro lado
            var dir = model.transform.forward;
            var lens = model.transform.TransformPoint(0f, 0f, 0.13f);
            var inside = transform.position + Vector3.up * (lens.y - transform.position.y);
            if (Physics.Linecast(inside, lens, out var wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) lens = wall.point - (lens - inside).normalized * 0.06f;
            beam.transform.position = lens;
            // de perto a luz abre menos, como o olho faz: sem isso a parede a um palmo virava uma mancha branca
            float far = Physics.Raycast(lens, dir, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : range;
            exposure = Mathf.Lerp(exposure, Mathf.Clamp(Mathf.Pow(far / 5f, 1.5f), 0.2f, 1f), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (!occludes) beam.range = Mathf.Min(range, far + 0.8f);   // qualidade sem sombra de luz extra (Switch 1): o facho acaba no que ele encontra
            float flicker = Low && Lit && !Prefs.Now.reduceMotion && Mathf.PerlinNoise(Time.time * 6f, 0f) < 0.35f ? 0.4f : 1f;
            beam.intensity = intensity * exposure * power * flicker;
        }

        void Say(string text)
        {
            var phone = GetComponent<Whiskbook>();
            if (phone != null) phone.Notify(text, "flashlight_off");
        }

        // Indicador abaixo do dinheiro: na mao, ou a noite com a carga incompleta. Tecla, acesa ou nao (icone), barra e palavra.
        VisualElement chip, icon, fill, bar; Label charge;

        void Chip()
        {
            if (chip == null)
            {
                chip = Ui.El("chip lamp", Ui.Corner("hud-tr"));
                Ui.Key("Lantern", chip);
                icon = Ui.Icon("flashlight", "", chip);
                bar = Ui.Bar("", chip, out fill);
                charge = Ui.Text("", "", chip);
            }
            bool night = GameTime.Instance != null && GameTime.Instance.LightsOn;
            Ui.Show(chip, Bag.Has("lanterna") && (Out || night && Battery < 100f));
            Ui.SetIcon(icon, On ? "flashlight" : "flashlight_off");
            chip.EnableInClassList("chip--honey", On);
            bar.EnableInClassList("bar--terracotta", Low); bar.EnableInClassList("bar--leaf", !Low);
            if (charge.text != Charge) charge.text = Charge;
            Ui.Fill(fill, Battery / 100f);
        }
    }
}
