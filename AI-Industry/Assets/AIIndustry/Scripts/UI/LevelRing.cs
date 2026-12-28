using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Anneau de progression autour du niveau du joueur. Il se remplit en douceur.</summary>
    internal sealed class LevelRing : VisualElement
    {
        private const float Thickness = 6f, Ease = 0.14f;
        private static readonly Color Track = new Color(1f, 1f, 1f, 0.2f), Fill = new Color32(255, 186, 84, 255);

        private readonly IVisualElementScheduledItem _animation;
        private float _target, _shown;

        public LevelRing()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            _animation = schedule.Execute(Animate).Every(16);
            _animation.Pause();
        }

        public void Set(double ratio)
        {
            float target = Mathf.Clamp01((float)ratio);
            if (target < _shown) _shown = 0f; // nouveau niveau : l'anneau repart de rien
            _target = target;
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
            Vector2 center = contentRect.center;
            float radius = Mathf.Min(contentRect.width, contentRect.height) / 2f - Thickness / 2f;
            if (radius < 4f) return;
            Painter2D painter = context.painter2D;
            painter.lineWidth = Thickness;
            painter.lineCap = LineCap.Round;
            Arc(painter, center, radius, 1f, Track);
            if (_shown > 0f) Arc(painter, center, radius, _shown, Fill);
        }

        private static void Arc(Painter2D painter, Vector2 center, float radius, float ratio, Color color)
        {
            painter.strokeColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(-90f), Angle.Degrees(-90f + 360f * ratio));
            painter.Stroke();
        }
    }
}
