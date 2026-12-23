using UnityEngine;
using UnityEngine.UIElements;

namespace Whiskers
{
    // Ilustracao da tela inicial (fonte: Art/Titulo). Imagens prontas em camadas: a rua, a casa com a Izzy e os gatos,
    // e tres recortes que se mexem devagar. Nada de cena 3D pra animar um menu.
    public static class TitleArt
    {
        const float Ratio = 3584f / 2048f, Widest = 2.4f;
        // recortes vivos, em fracao da imagem (x, y do alto, largura, altura): escritos por Art/Titulo/pintura.py
        static readonly (string sheet, int cols, int rows, Rect at)[] Alive =
        {
            ("Titulo/carinho", 4, 3, new Rect(1488f / 3584f, 1260f / 2048f, 536f / 3584f, 532f / 2048f)),
            ("Titulo/gael", 12, 1, new Rect(2868f / 3584f, 1384f / 2048f, 248f / 3584f, 428f / 2048f)),
            ("Titulo/heitor", 4, 3, new Rect(2760f / 3584f, 576f / 2048f, 444f / 3584f, 456f / 2048f)),
        };

        /// <summary>Onde a imagem fica numa tela de w por h, sem nunca cortar a Izzy nem os gatos.</summary>
        public static Rect Fit(float w, float h)
        {
            float spare = Mathf.Max(0f, w - h * Widest);   // telas alem de 21:9: a sobra fica do lado do titulo
            w -= spare;
            float height = Mathf.Max(h, w / Ratio), width = height * Ratio;
            return new Rect(spare + (w - width) * 0.58f, (h - height) * 0.76f, width, height);
        }

        public static VisualElement Build(VisualElement parent)
        {
            var box = Ui.El("layer title-art", parent);
            var far = Ui.El("title-art__img", box); far.style.backgroundImage = Resources.Load<Texture2D>("Titulo/rua");
            var near = Ui.El("title-art__img", box); near.style.backgroundImage = Resources.Load<Texture2D>("Titulo/casa");
            foreach (var (sheet, cols, rows, at) in Alive)
            {
                var f = Ui.Flipbook(sheet, cols, rows, 12, 6f, "", near);
                f.style.position = Position.Absolute;
                f.style.left = Length.Percent(at.x * 100f); f.style.top = Length.Percent(at.y * 100f); f.style.width = Length.Percent(at.width * 100f); f.style.height = Length.Percent(at.height * 100f);
            }
            var veil = Ui.El("title-art__veil", box); veil.style.backgroundImage = Resources.Load<Texture2D>("Titulo/veu");
            void Place()
            {
                float w = box.layout.width, h = box.layout.height;
                if (!(w > 0f && h > 0f)) return;
                var r = Fit(w, h);
                foreach (var e in new[] { far, near }) { e.style.left = r.x; e.style.top = r.y; e.style.width = r.width; e.style.height = r.height; }
                far.style.left = r.x - 10f; far.style.width = r.width + 20f;   // sobra pro deslize
            }
            box.RegisterCallback<GeometryChangedEvent>(_ => Place());
            // a rua desliza alguns pontos atras da casa; quem pediu menos movimento ve a imagem parada
            box.schedule.Execute(() =>
            {
                bool still = Prefs.Now.reduceMotion || !Prefs.Now.cameraSway || !Ui.Awake;
                far.style.translate = still ? new Translate(0, 0) : new Translate(Mathf.Sin(Time.unscaledTime * 0.25f) * 7f, 0);
            }).Every(33);
            return box;
        }
    }
}
