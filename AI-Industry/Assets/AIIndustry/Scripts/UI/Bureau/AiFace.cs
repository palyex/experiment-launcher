using System;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Visage de l'IA, dessiné trait par trait : un corps de couleur, une visière sombre et un regard allumé.
    /// Vivant, il respire, cligne des yeux, suit la souris et bouge la bouche quand il parle.
    /// </summary>
    internal sealed class AiFace : VisualElement
    {
        private const int Points = 72;
        private const float BlinkEvery = 3.6f, BlinkSeconds = 0.16f;
        private static readonly Color Glass = new Color(0.035f, 0.045f, 0.085f);

        private readonly bool _isAlive;
        private AiLook _look;
        private Vector2 _gaze, _aim;
        private float _talkUntil;

        /// <param name="isAlive">Faux pour une vignette immobile.</param>
        public AiFace(string classes, bool isAlive)
        {
            _isAlive = isAlive;
            this.With(classes);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            if (isAlive) schedule.Execute(Animate).Every(33);
        }

        public AiLook Look
        {
            get => _look;
            set
            {
                if (_look.Equals(value)) return;
                _look = value;
                MarkDirtyRepaint();
            }
        }

        /// <summary>Pendant l'entraînement, son regard va et vient.</summary>
        public bool IsThinking { get; set; }

        public void Talk(float seconds) => _talkUntil = Time.unscaledTime + seconds;

        /// <summary>Regarde vers ce point de l'écran.</summary>
        public void LookAt(Vector2 point)
        {
            Vector2 away = point - worldBound.center;
            _aim = Vector2.ClampMagnitude(away / Mathf.Max(1f, worldBound.width), 1f);
        }

        public static Color32 ColorOf(AiTint tint)
        {
            switch (tint)
            {
                case AiTint.Blue: return new Color32(64, 112, 255, 255);
                case AiTint.Violet: return new Color32(138, 92, 246, 255);
                case AiTint.Pink: return new Color32(244, 96, 164, 255);
                case AiTint.Red: return new Color32(232, 52, 62, 255);
                case AiTint.Orange: return new Color32(250, 132, 44, 255);
                case AiTint.Yellow: return new Color32(250, 200, 52, 255);
                case AiTint.Green: return new Color32(52, 190, 112, 255);
                case AiTint.Turquoise: return new Color32(38, 190, 204, 255);
                case AiTint.White: return new Color32(236, 240, 248, 255);
                default: return new Color32(58, 64, 82, 255);
            }
        }

        private void Animate()
        {
            if (panel == null || resolvedStyle.width < 1f) return;
            Vector2 goal = IsThinking ? new Vector2(Mathf.Sin(Time.unscaledTime * 2.2f), -0.25f) : _aim;
            _gaze = Vector2.Lerp(_gaze, goal, 0.2f);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect area = contentRect;
            float size = Mathf.Min(area.width, area.height);
            if (size < 4f) return;
            Painter2D painter = context.painter2D;
            float time = _isAlive ? Time.unscaledTime : 0f, radius = size * 0.33f;
            float pace = _look.Mood == AiMood.Lively ? 3.4f : _look.Mood == AiMood.Dreamy ? 0.9f : 1.7f;
            Vector2 center = area.center + Vector2.up * (Mathf.Sin(time * pace) * size * 0.012f);
            Color color = ColorOf(_look.Tint), light = Color.Lerp(color, Color.white, 0.62f), shade = Color.Lerp(color, Color.black, 0.34f);

            DrawAura(painter, center, radius, time, color, light, false);
            for (int i = 4; i >= 1; i--) Body(painter, center, radius * (1f + i * 0.055f), time, new Color(color.r, color.g, color.b, 0.075f));
            // Trois tons décalés vers le haut : l'ombre dessous, la couleur, puis l'éclat.
            Body(painter, center + Vector2.up * radius * 0.05f, radius, time, shade);
            Body(painter, center, radius * 0.985f, time, color);
            Body(painter, center - new Vector2(radius * 0.05f, radius * 0.09f), radius * 0.86f, time, new Color(light.r, light.g, light.b, 0.24f));
            DrawFace(painter, center + _gaze * radius * 0.05f, radius, time, light);
            DrawAura(painter, center, radius, time, color, light, true);
        }

        private void DrawFace(Painter2D painter, Vector2 center, float radius, float time, Color light)
        {
            center.y += radius * (_look.Shape == AiShape.Drop ? 0.12f : 0f);
            float width = radius * 0.7f, height = radius * 0.47f;
            Rounded(painter, center, width, height, 4.2f, Glass);
            // Reflet de la vitre
            painter.fillColor = new Color(1f, 1f, 1f, 0.07f);
            painter.BeginPath();
            painter.MoveTo(center + new Vector2(-width * 0.62f, -height * 0.94f));
            painter.LineTo(center + new Vector2(-width * 0.2f, -height * 0.98f));
            painter.LineTo(center + new Vector2(-width * 0.56f, height * 0.94f));
            painter.LineTo(center + new Vector2(-width * 0.86f, height * 0.72f));
            painter.ClosePath();
            painter.Fill();

            float phase = time % BlinkEvery, open = _isAlive && phase < BlinkSeconds ? Mathf.Abs(phase / BlinkSeconds * 2f - 1f) : 1f;
            Vector2 eyes = center + new Vector2(_gaze.x * width * 0.16f, _gaze.y * height * 0.18f - height * 0.13f);
            float gap = width * 0.42f, eye = radius * 0.125f;
            Color glow = new Color(light.r, light.g, light.b, 0.2f);
            if (_look.Eyes == AiEyes.Visor)
            {
                float sweep = _isAlive ? Mathf.Sin(time * 1.6f) * width * 0.24f : 0f;
                Bar(painter, eyes, width * 0.62f, eye * 0.95f, glow);
                Bar(painter, eyes, width * 0.6f, eye * 0.4f, light);
                Bar(painter, eyes + Vector2.right * sweep, width * 0.16f, eye * 0.62f * Mathf.Max(0.3f, open), Color.white);
            }
            else
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 at = eyes + Vector2.right * side * gap;
                    Rounded(painter, at, eye * 1.75f, eye * 1.95f, 2f, glow);
                    Eye(painter, at, eye, Mathf.Max(0.12f, open), light);
                }
            DrawMouth(painter, center + new Vector2(_gaze.x * width * 0.1f, height * 0.56f), radius, time, light);
        }

        private void Eye(Painter2D painter, Vector2 at, float size, float open, Color light)
        {
            switch (_look.Eyes)
            {
                case AiEyes.Round: Rounded(painter, at, size, size * open, 2f, light); break;
                case AiEyes.Square: Rounded(painter, at, size * 0.95f, size * 0.95f * open, 9f, light); break;
                case AiEyes.Happy:
                    Curve(painter, at + new Vector2(-size, size * 0.45f), at + new Vector2(0f, -size * 1.35f * open), at + new Vector2(size, size * 0.45f), size * 0.55f, light);
                    break;
                case AiEyes.Star:
                    painter.fillColor = light;
                    painter.BeginPath();
                    for (int i = 0; i < 8; i++)
                    {
                        float reach = i % 2 == 0 ? size * 1.5f : size * 0.5f, angle = i * Mathf.PI / 4f;
                        Vector2 point = at + new Vector2(Mathf.Sin(angle) * reach, Mathf.Cos(angle) * reach * open);
                        if (i == 0) painter.MoveTo(point);
                        else painter.LineTo(point);
                    }
                    painter.ClosePath();
                    painter.Fill();
                    break;
                default: Rounded(painter, at, size * 0.62f, size * 1.4f * open, 3f, light); break;
            }
        }

        private void DrawMouth(Painter2D painter, Vector2 at, float radius, float time, Color light)
        {
            float width = radius * 0.13f, line = radius * 0.05f;
            if (Time.unscaledTime < _talkUntil)
            {
                Rounded(painter, at, width * 0.75f, line + radius * 0.07f * Mathf.PerlinNoise(time * 9f, 0.4f), 2.4f, light);
                return;
            }
            switch (_look.Mood)
            {
                case AiMood.Serious: Curve(painter, at + Vector2.left * width * 0.8f, at, at + Vector2.right * width * 0.8f, line, light); break;
                case AiMood.Joker: Curve(painter, at + Vector2.left * width, at + new Vector2(width * 0.3f, radius * 0.13f), at + new Vector2(width, -radius * 0.05f), line, light); break;
                case AiMood.Dreamy: Rounded(painter, at, line * 1.05f, line * 1.05f, 2f, light); break;
                case AiMood.Lively:
                    painter.fillColor = light;
                    painter.BeginPath();
                    painter.MoveTo(at + new Vector2(-width, -radius * 0.03f));
                    painter.QuadraticCurveTo(at + new Vector2(0f, radius * 0.2f), at + new Vector2(width, -radius * 0.03f));
                    painter.ClosePath();
                    painter.Fill();
                    break;
                default: Curve(painter, at + Vector2.left * width, at + Vector2.up * radius * 0.1f, at + Vector2.right * width, line, light); break;
            }
        }

        /// <param name="isFront">Vrai pour ce qui passe devant le corps : la moitié avant de l'anneau et des satellites.</param>
        private void DrawAura(Painter2D painter, Vector2 center, float radius, float time, Color color, Color light, bool isFront)
        {
            switch (_look.Aura)
            {
                case AiAura.Ring:
                    painter.lineWidth = radius * 0.075f;
                    painter.lineCap = LineCap.Round;
                    painter.strokeColor = light;
                    painter.BeginPath();
                    for (int i = 0; i <= 40; i++)
                    {
                        float angle = (isFront ? 0f : Mathf.PI) + Mathf.PI * i / 40f;
                        Vector2 point = center + Tilt(new Vector2(Mathf.Cos(angle) * radius * 1.38f, Mathf.Sin(angle) * radius * 0.3f), -0.24f + 0.05f * Mathf.Sin(time));
                        if (i == 0) painter.MoveTo(point);
                        else painter.LineTo(point);
                    }
                    painter.Stroke();
                    break;
                case AiAura.Orbit:
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = time * 1.3f + i * Mathf.PI * 2f / 3f + 0.6f, depth = Mathf.Sin(angle);
                        if (depth > 0f != isFront) continue;
                        Vector2 at = center + Tilt(new Vector2(Mathf.Cos(angle) * radius * 1.32f, depth * radius * 0.42f), 0.3f);
                        Rounded(painter, at, radius * 0.17f * (1f + depth * 0.25f), radius * 0.17f * (1f + depth * 0.25f), 2f, new Color(light.r, light.g, light.b, 0.22f));
                        Rounded(painter, at, radius * 0.095f * (1f + depth * 0.25f), radius * 0.095f * (1f + depth * 0.25f), 2f, light);
                    }
                    break;
                case AiAura.Waves when !isFront:
                    for (int i = 0; i < 3; i++)
                    {
                        float t = Mathf.Repeat(time * 0.35f + i / 3f + 0.12f, 1f);
                        painter.lineWidth = radius * 0.035f;
                        painter.strokeColor = new Color(light.r, light.g, light.b, (1f - t) * 0.7f);
                        Outline(painter, center, radius * (1.04f + t * 0.42f), time);
                        painter.Stroke();
                    }
                    break;
                case AiAura.Sparks when isFront:
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i * 2.399f + 0.4f, twinkle = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(time * 1.5f + i * 1.9f)), reach = radius * 0.13f * twinkle;
                        Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * (1.2f + 0.16f * (i % 3));
                        painter.fillColor = light;
                        painter.BeginPath();
                        painter.MoveTo(at + Vector2.up * reach);
                        painter.QuadraticCurveTo(at, at + Vector2.right * reach);
                        painter.QuadraticCurveTo(at, at + Vector2.down * reach);
                        painter.QuadraticCurveTo(at, at + Vector2.left * reach);
                        painter.QuadraticCurveTo(at, at + Vector2.up * reach);
                        painter.Fill();
                    }
                    break;
            }
        }

        // ---------- Traits ----------

        private static Vector2 Tilt(Vector2 point, float angle) => new Vector2(point.x * Mathf.Cos(angle) - point.y * Mathf.Sin(angle), point.x * Mathf.Sin(angle) + point.y * Mathf.Cos(angle));

        private void Body(Painter2D painter, Vector2 center, float radius, float time, Color color)
        {
            painter.fillColor = color;
            Outline(painter, center, radius, time);
            painter.Fill();
        }

        private void Outline(Painter2D painter, Vector2 center, float radius, float time)
        {
            painter.BeginPath();
            for (int i = 0; i < Points; i++)
            {
                float angle = i * Mathf.PI * 2f / Points;
                Vector2 point = center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius * Reach(angle, time);
                if (i == 0) painter.MoveTo(point);
                else painter.LineTo(point);
            }
            painter.ClosePath();
        }

        /// <summary>Distance du bord dans cette direction ; 0 est en haut.</summary>
        private float Reach(float angle, float time)
        {
            switch (_look.Shape)
            {
                case AiShape.Square: return Super(angle, 4.5f) * 0.93f;
                case AiShape.Hexagon:
                {
                    float side = Mathf.Repeat(angle, Mathf.PI / 3f) - Mathf.PI / 6f;
                    return Mathf.Min(0.93f / Mathf.Cos(side), 1.02f);
                }
                case AiShape.Drop:
                {
                    float top = Mathf.Max(0f, Mathf.Cos(angle));
                    return 0.96f + 0.34f * Mathf.Pow(top, 9f);
                }
                case AiShape.Flower: return 0.97f + 0.065f * Mathf.Cos(8f * angle);
                case AiShape.Pebble: return 1f + 0.045f * Mathf.Sin(2f * angle + time * 0.9f) + 0.035f * Mathf.Sin(3f * angle - time * 0.7f + 1f);
                default: return 1f;
            }
        }

        private static float Super(float angle, float power) => Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Sin(angle)), power) + Mathf.Pow(Mathf.Abs(Mathf.Cos(angle)), power), -1f / power);

        /// <summary>Ellipse (power = 2) ou rectangle aux coins arrondis (plus grand).</summary>
        private static void Rounded(Painter2D painter, Vector2 center, float halfWidth, float halfHeight, float power, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            for (int i = 0; i < 40; i++)
            {
                float angle = i * Mathf.PI * 2f / 40f, reach = Super(angle, power);
                Vector2 point = center + new Vector2(Mathf.Sin(angle) * halfWidth, Mathf.Cos(angle) * halfHeight) * reach;
                if (i == 0) painter.MoveTo(point);
                else painter.LineTo(point);
            }
            painter.ClosePath();
            painter.Fill();
        }

        private static void Bar(Painter2D painter, Vector2 center, float halfWidth, float halfHeight, Color color) => Curve(painter, center + Vector2.left * halfWidth, center, center + Vector2.right * halfWidth, halfHeight * 2f, color);

        private static void Curve(Painter2D painter, Vector2 from, Vector2 bend, Vector2 to, float width, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(from);
            painter.QuadraticCurveTo(bend, to);
            painter.Stroke();
        }
    }
}
