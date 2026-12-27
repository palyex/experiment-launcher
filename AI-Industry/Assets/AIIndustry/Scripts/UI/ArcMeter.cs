using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Compteur en arc de cercle, avec un repère pour une valeur attendue.</summary>
    internal sealed class ArcMeter : VisualElement
    {
        private const float Start = 150f, Sweep = 240f, Thickness = 22f, Ease = 0.25f;
        private const long FrameMs = 16;
        private static readonly Color Track = new Color32(228, 232, 242, 255), Mark = new Color32(24, 30, 48, 255);

        private readonly IVisualElementScheduledItem _animation;
        private float _target;
        private float _shown;
        private float _mark = -1f;
        private Color _color = Color.black;

        public ArcMeter()
        {
            generateVisualContent += Draw;
            _animation = schedule.Execute(Animate).Every(FrameMs);
            _animation.Pause();
        }

        /// <summary>« ratio » et « mark » vont de 0 à 1 ; un repère négatif est caché.</summary>
        public void Set(float ratio, Color color, float mark = -1f)
        {
            _target = Mathf.Clamp01(ratio);
            _color = color;
            _mark = Mathf.Min(mark, 1f);
            _animation.Resume();
        }

        private void Animate()
        {
            _shown = Mathf.Abs(_target - _shown) < 0.002f ? _target : Mathf.Lerp(_shown, _target, Ease);
            if (_shown == _target) _animation.Pause();
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float radius = Mathf.Min(contentRect.width / 2f, contentRect.height / (1f + Mathf.Sin(30f * Mathf.Deg2Rad))) - Thickness / 2f - 6f;
            if (radius < 10f) return;
            var center = new Vector2(contentRect.width / 2f, radius + Thickness / 2f + 6f);
            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            painter.lineWidth = Thickness;
            Arc(painter, center, radius, 1f, Track);
            if (_shown > 0f) Arc(painter, center, radius, _shown, _color);
            if (_mark < 0f) return;
            float angle = (Start + Sweep * _mark) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            painter.lineWidth = 3f;
            painter.strokeColor = Mark;
            painter.BeginPath();
            painter.MoveTo(center + direction * (radius - Thickness / 2f - 4f));
            painter.LineTo(center + direction * (radius + Thickness / 2f + 4f));
            painter.Stroke();
        }

        private static void Arc(Painter2D painter, Vector2 center, float radius, float ratio, Color color)
        {
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(Start), Angle.Degrees(Start + Math.Max(0.1f, Sweep * ratio)));
            painter.Stroke();
        }
    }
}
