using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>Dessin de l'écran rond d'un watercooling : jauge, texte ou animation, sur un carré de 256 pixels.</summary>
    public sealed class ScreenFaceElement : VisualElement
    {
        private const float Side = 256f, Middle = Side / 2f, Coldest = 20f, Hottest = 95f;
        private static readonly Color[] s_tints =
        {
            new Color32(86, 224, 255, 255), new Color32(74, 136, 255, 255), new Color32(168, 108, 255, 255), new Color32(255, 104, 190, 255),
            new Color32(255, 74, 74, 255), new Color32(255, 158, 54, 255), new Color32(84, 236, 142, 255), new Color32(236, 242, 255, 255)
        };

        private readonly Label _value, _caption;
        private ScreenFace _face;
        private Color _tint;
        private float _share, _time;

        public ScreenFaceElement(Font font)
        {
            pickingMode = PickingMode.Ignore;
            style.width = style.height = Side;
            _value = Text(font, 0f);
            _caption = Text(font, 0f);
            generateVisualContent += Paint;
        }

        public string Value => _value.text;

        public static Color ColorOf(ScreenTint tint) => s_tints[(int)tint];

        private Label Text(Font font, float top)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = 0f;
            label.style.top = top;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0f;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityFontDefinition = FontDefinition.FromFont(font);
            Add(label);
            return label;
        }

        /// <param name="seconds">Temps qui passe, pour les animations.</param>
        public void Show(IReadOnlyComputer computer, IReadOnlyPlayerProfile profile, IReadOnlyWorld world, float seconds)
        {
            _face = computer.ScreenFace;
            _tint = ColorOf(computer.ScreenTint);
            _time = seconds;
            string value = "", caption = "";
            switch (_face)
            {
                case ScreenFace.Temperature:
                    (value, caption) = ($"{computer.Temperature:0}°", "CPU");
                    _share = Mathf.InverseLerp(Coldest, Hottest, (float)computer.Temperature);
                    break;
                case ScreenFace.Compute: (value, caption) = (computer.Build.Compute.ToString(), "TOPS"); break;
                case ScreenFace.Clock:
                    int minutes = Mathf.FloorToInt((float)world.Hour * 60f);
                    (value, caption) = ($"{minutes / 60:00}:{minutes % 60:00}", $"Jour {world.Day}");
                    _share = Mathf.Repeat((float)world.Hour, 12f) / 12f;
                    break;
                case ScreenFace.Model:
                    IReadOnlyAiModel model = profile.Lab.Model;
                    (value, caption) = model == null ? ("IA", "à créer") : (model.Name, model.Version > 0 ? $"version {model.Version}" : "en test");
                    break;
                case ScreenFace.Income: (value, caption) = (profile.Lab.IncomePerMinute.ToString(), "par minute"); break;
            }
            if (_value.text != value) _value.text = value;
            if (_caption.text != caption) _caption.text = caption;
            _value.style.fontSize = value.Length <= 3 ? 92f : value.Length <= 5 ? 66f : value.Length <= 8 ? 44f : value.Length <= 12 ? 32f : 22f;
            _value.style.top = 68f;
            _value.style.height = 100f;
            _value.style.color = Color.white;
            _caption.style.fontSize = 24f;
            _caption.style.top = 164f;
            _caption.style.height = 34f;
            _caption.style.color = _tint;
            MarkDirtyRepaint();
        }

        private void Paint(MeshGenerationContext context)
        {
            Painter2D pen = context.painter2D;
            pen.lineCap = LineCap.Round;
            switch (_face)
            {
                case ScreenFace.Temperature:
                    Arc(pen, 135f, 405f, 14f, Faded(0.18f));
                    Arc(pen, 135f, 135f + 270f * Mathf.Max(0.02f, _share), 14f, _tint);
                    break;
                case ScreenFace.Clock:
                    for (int i = 0; i < 60; i += 5) Arc(pen, i * 6f - 91f, i * 6f - 89f, 12f, Faded(0.45f));
                    Arc(pen, -90f, -90f + 360f * Mathf.Max(0.01f, _share), 5f, _tint);
                    break;
                case ScreenFace.Waves: Waves(pen); break;
                case ScreenFace.Bars: Bars(pen); break;
                case ScreenFace.Eyes: Eyes(pen); break;
                default:
                    Arc(pen, 0f, 360f, 6f, Faded(0.16f));
                    for (int i = 0; i < 3; i++) Arc(pen, _time * 70f + i * 120f, _time * 70f + i * 120f + 58f, 8f, _tint);
                    break;
            }
        }

        private Color Faded(float alpha) => new Color(_tint.r, _tint.g, _tint.b, alpha);

        private static void Arc(Painter2D pen, float from, float to, float width, Color color)
        {
            pen.strokeColor = color;
            pen.lineWidth = width;
            pen.BeginPath();
            pen.Arc(new Vector2(Middle, Middle), 108f, from, to);
            pen.Stroke();
        }

        private void Waves(Painter2D pen)
        {
            for (int wave = 0; wave < 4; wave++)
            {
                pen.strokeColor = Faded(1f - wave * 0.22f);
                pen.lineWidth = 7f - wave;
                pen.BeginPath();
                for (int i = 0; i <= 40; i++)
                {
                    float x = Side * i / 40f, swell = Mathf.Sin(Mathf.PI * i / 40f);
                    var point = new Vector2(x, Middle + Mathf.Sin(i * (0.2f + wave * 0.045f) + _time * (2.4f - wave * 0.5f) + wave) * (52f - wave * 7f) * swell);
                    if (i == 0) pen.MoveTo(point); else pen.LineTo(point);
                }
                pen.Stroke();
            }
        }

        private void Bars(Painter2D pen)
        {
            const int count = 11;
            pen.lineWidth = 11f;
            for (int i = 0; i < count; i++)
            {
                float level = Mathf.PerlinNoise(i * 0.83f, _time * 2.1f) * (0.45f + 0.55f * Mathf.Sin(Mathf.PI * (i + 0.5f) / count)), x = 42f + i * 17.2f;
                pen.strokeColor = Color.Lerp(_tint, Color.white, level * 0.5f);
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, Middle - 8f - level * 74f));
                pen.LineTo(new Vector2(x, Middle + 8f + level * 74f));
                pen.Stroke();
            }
        }

        private void Eyes(Painter2D pen)
        {
            float blink = Mathf.Repeat(_time, 3.7f), open = blink < 0.18f ? Mathf.Abs(blink / 0.09f - 1f) : 1f;
            float aside = Mathf.Round(Mathf.PerlinNoise(_time * 0.35f, 4f) * 2f - 1f) * 14f;
            pen.strokeColor = _tint;
            pen.lineWidth = 34f;
            foreach (float side in new[] { -42f, 42f })
            {
                pen.BeginPath();
                pen.MoveTo(new Vector2(Middle + side + aside, 108f - 20f * open));
                pen.LineTo(new Vector2(Middle + side + aside, 108.5f + 20f * open));
                pen.Stroke();
            }
            pen.lineWidth = 9f;
            pen.BeginPath();
            pen.Arc(new Vector2(Middle + aside * 0.6f, 158f), 26f, 20f, 160f);
            pen.Stroke();
        }
    }
}
