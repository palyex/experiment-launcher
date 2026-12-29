using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce que montre l'écran d'un client pendant qu'on installe son PC.</summary>
    public sealed class CustomerScreenElement : VisualElement
    {
        public const int Width = 1024, Height = 576;

        /// <summary>Part du démarrage où l'IA commence à se copier, puis où elle dit bonjour.</summary>
        private const float CopyFrom = 0.22f, HelloFrom = 0.92f;
        private const float Margin = 72f, BarTop = 436f, BarHeight = 14f;
        private static readonly Color Night = new Color32(13, 27, 38, 255), Lagoon = new Color32(22, 128, 140, 255), Sun = new Color32(255, 190, 92, 255), Paper = new Color32(246, 242, 232, 255);
        private static readonly string[] Tasks = { "Copie du modèle", "Réglage de la mémoire", "Premiers essais", "Tout est prêt" };

        private readonly Label _headline, _detail, _percent;
        private InstallStep _step;
        private float _boot, _time;

        public CustomerScreenElement(Font title, Font text)
        {
            pickingMode = PickingMode.Ignore;
            style.width = Width;
            style.height = Height;
            _headline = Text(title);
            _detail = Text(text);
            _percent = Text(title);
            generateVisualContent += Paint;
        }

        public string Headline => _headline.text;

        /// <summary>Lumière que cette image jette autour de l'écran.</summary>
        public Color Glow => IsHello ? Sun : _step == InstallStep.Wait && _boot > CopyFrom ? Lagoon : new Color(0.55f, 0.7f, 0.85f);
        public float GlowForce => IsHello ? 0.9f : _step == InstallStep.Wait ? 0.5f : 0.12f;

        private bool IsHello => _step == InstallStep.Done || _step == InstallStep.Wait && _boot >= HelloFrom;

        private Label Text(Font font)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0f;
            label.style.unityFontDefinition = FontDefinition.FromFont(font);
            Add(label);
            return label;
        }

        private static void Put(Label label, string text, float left, float top, float width, float size, Color color, TextAnchor align)
        {
            if (label.text != text) label.text = text;
            label.style.left = left;
            label.style.top = top;
            label.style.width = width;
            label.style.fontSize = size;
            label.style.color = color;
            label.style.unityTextAlign = align;
        }

        public void Show(InstallStep step, float boot, string model, string customer, float seconds)
        {
            _step = step;
            _boot = boot;
            _time = seconds;
            const float full = Width - 2f * Margin;
            if (IsHello)
            {
                Put(_headline, $"Bonjour {customer}", Margin, 196f, full, 92f, Night, TextAnchor.UpperLeft);
                Put(_detail, $"{model} est prête à vous aider.", Margin, 318f, full, 36f, Night, TextAnchor.UpperLeft);
                Put(_percent, "", 0f, 0f, 0f, 36f, Night, TextAnchor.UpperLeft);
            }
            else if (step == InstallStep.Wait && boot >= CopyFrom)
            {
                float share = Mathf.InverseLerp(CopyFrom, HelloFrom, boot);
                Put(_headline, $"Installation de {model}", Margin, 236f, full, 62f, Paper, TextAnchor.UpperLeft);
                Put(_detail, Tasks[Mathf.Min(Tasks.Length - 1, Mathf.FloorToInt(share * Tasks.Length))], Margin, BarTop - 62f, full * 0.7f, 32f, new Color(Paper.r, Paper.g, Paper.b, 0.78f), TextAnchor.UpperLeft);
                Put(_percent, $"{Mathf.RoundToInt(share * 100f)}\u00A0%", Width - Margin - 200f, BarTop - 66f, 200f, 36f, Paper, TextAnchor.UpperRight);
            }
            else if (step == InstallStep.Wait)
            {
                Put(_headline, "Démarrage", 0f, 372f, Width, 34f, Paper, TextAnchor.UpperCenter);
                Put(_detail, "", 0f, 0f, 0f, 32f, Paper, TextAnchor.UpperLeft);
                Put(_percent, "", 0f, 0f, 0f, 32f, Paper, TextAnchor.UpperLeft);
            }
            else
            {
                Put(_headline, "Aucun signal", 0f, 246f, Width, 44f, new Color(0.72f, 0.78f, 0.84f), TextAnchor.UpperCenter);
                Put(_detail, step == InstallStep.Place ? "Aucun ordinateur trouvé" : step == InstallStep.Connect ? "Vérifiez les câbles" : "Allumez l'ordinateur", 0f, 306f, Width, 28f, new Color(0.5f, 0.56f, 0.62f), TextAnchor.UpperCenter);
                Put(_percent, "", 0f, 0f, 0f, 28f, Paper, TextAnchor.UpperLeft);
            }
            MarkDirtyRepaint();
        }

        private void Paint(MeshGenerationContext context)
        {
            Painter2D pen = context.painter2D;
            if (IsHello)
            {
                Fill(pen, 0f, 0f, Width, Height, Sun);
                // Un soleil au bord de l'eau : la carte postale du premier jour.
                pen.fillColor = new Color32(255, 222, 150, 255);
                pen.BeginPath();
                pen.Arc(new Vector2(812f, 330f), 120f, 0f, 360f);
                pen.Fill();
                Wave(pen, 414f, 13f, 0f, new Color32(48, 160, 164, 255));
                Wave(pen, 470f, 10f, 2.1f, new Color32(24, 122, 136, 255));
            }
            else if (_step == InstallStep.Wait && _boot >= CopyFrom)
            {
                Fill(pen, 0f, 0f, Width, Height, Night);
                Network(pen);
                float full = Width - 2f * Margin, share = Mathf.InverseLerp(CopyFrom, HelloFrom, _boot);
                Bar(pen, full, new Color(1f, 1f, 1f, 0.13f));
                Bar(pen, Mathf.Max(BarHeight, full * share), Sun);
            }
            else if (_step == InstallStep.Wait)
            {
                pen.lineWidth = 9f;
                pen.lineCap = LineCap.Round;
                pen.strokeColor = Sun;
                pen.BeginPath();
                pen.Arc(new Vector2(Width / 2f, 270f), 46f, _time * 260f, _time * 260f + 90f + 60f * Mathf.Sin(_time * 3f));
                pen.Stroke();
            }
        }

        private static void Fill(Painter2D pen, float x, float y, float width, float height, Color color)
        {
            pen.fillColor = color;
            pen.BeginPath();
            pen.MoveTo(new Vector2(x, y));
            pen.LineTo(new Vector2(x + width, y));
            pen.LineTo(new Vector2(x + width, y + height));
            pen.LineTo(new Vector2(x, y + height));
            pen.ClosePath();
            pen.Fill();
        }

        private static void Bar(Painter2D pen, float width, Color color)
        {
            pen.strokeColor = color;
            pen.lineWidth = BarHeight;
            pen.lineCap = LineCap.Round;
            pen.BeginPath();
            pen.MoveTo(new Vector2(Margin + BarHeight / 2f, BarTop));
            pen.LineTo(new Vector2(Margin + Mathf.Max(BarHeight / 2f + 0.1f, width - BarHeight / 2f), BarTop));
            pen.Stroke();
        }

        private void Wave(Painter2D pen, float top, float height, float shift, Color color)
        {
            pen.fillColor = color;
            pen.BeginPath();
            pen.MoveTo(new Vector2(0f, Height));
            for (int i = 0; i <= 32; i++) pen.LineTo(new Vector2(Width * i / 32f, top + Mathf.Sin(i * 0.62f + _time * 1.3f + shift) * height));
            pen.LineTo(new Vector2(Width, Height));
            pen.ClosePath();
            pen.Fill();
        }

        /// <summary>Un petit réseau de neurones, dont les liens s'allument à mesure que l'IA arrive.</summary>
        private void Network(Painter2D pen)
        {
            int[] layers = { 4, 6, 6, 3 };
            float share = Mathf.InverseLerp(CopyFrom, HelloFrom, _boot);
            Vector2 At(int layer, int i) => new Vector2(Margin + 14f + layer * 132f, 124f + (i - (layers[layer] - 1) / 2f) * 28f);
            pen.lineWidth = 1.6f;
            for (int layer = 0; layer < layers.Length - 1; layer++)
                for (int a = 0; a < layers[layer]; a++)
                    for (int b = 0; b < layers[layer + 1]; b++)
                    {
                        float reached = Mathf.Clamp01(share * 3.4f - layer - 0.05f * ((a * 5 + b * 3) % 7));
                        float beat = 0.5f + 0.5f * Mathf.Sin(_time * 5f + a * 1.7f + b * 2.3f + layer);
                        pen.strokeColor = Color.Lerp(new Color(1f, 1f, 1f, 0.06f), new Color(Lagoon.r, Lagoon.g, Lagoon.b, 0.3f + 0.6f * beat), reached);
                        pen.BeginPath();
                        pen.MoveTo(At(layer, a));
                        pen.LineTo(At(layer + 1, b));
                        pen.Stroke();
                    }
            for (int layer = 0; layer < layers.Length; layer++)
                for (int i = 0; i < layers[layer]; i++)
                {
                    pen.fillColor = share * 3.4f + 0.4f > layer ? Sun : new Color(0.3f, 0.4f, 0.47f);
                    pen.BeginPath();
                    pen.Arc(At(layer, i), 6.5f, 0f, 360f);
                    pen.Fill();
                }
        }
    }
}
