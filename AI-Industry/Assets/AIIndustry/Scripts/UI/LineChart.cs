using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Courbe simple : une ligne, un léger remplissage et trois repères horizontaux.</summary>
    internal sealed class LineChart : VisualElement
    {
        private readonly List<float> _values = new List<float>();
        private readonly Color _line;
        private float _max = 1f;
        private int _capacity;

        public LineChart(Color line)
        {
            _line = line;
            generateVisualContent += Draw;
        }

        /// <summary>« capacity » : nombre de points sur toute la largeur ; la courbe avance de gauche à droite.</summary>
        public void Set(IEnumerable<float> values, float max, int capacity = 0)
        {
            _values.Clear();
            _values.AddRange(values);
            _max = Mathf.Max(max, 0.0001f);
            _capacity = Math.Max(capacity, _values.Count);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect area = contentRect;
            if (area.width < 2f || area.height < 2f) return;
            Painter2D painter = context.painter2D;
            painter.lineWidth = 1f;
            Color ink = resolvedStyle.color; // le texte du thème, à peine visible
            painter.strokeColor = new Color(ink.r, ink.g, ink.b, 0.12f);
            for (int i = 0; i <= 3; i++)
            {
                float y = Mathf.Round(area.height * i / 3f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(0f, y));
                painter.LineTo(new Vector2(area.width, y));
                painter.Stroke();
            }
            if (_values.Count < 2) return;

            Vector2 At(int i) => new Vector2(area.width * i / (_capacity - 1), area.height - 2f - (area.height - 6f) * Mathf.Clamp01(_values[i] / _max));
            painter.fillColor = new Color(_line.r, _line.g, _line.b, 0.14f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(0f, area.height));
            for (int i = 0; i < _values.Count; i++) painter.LineTo(At(i));
            painter.LineTo(new Vector2(At(_values.Count - 1).x, area.height));
            painter.ClosePath();
            painter.Fill();
            painter.lineWidth = 2.5f;
            painter.lineJoin = LineJoin.Round;
            painter.strokeColor = _line;
            painter.BeginPath();
            painter.MoveTo(At(0));
            for (int i = 1; i < _values.Count; i++) painter.LineTo(At(i));
            painter.Stroke();
        }
    }
}
