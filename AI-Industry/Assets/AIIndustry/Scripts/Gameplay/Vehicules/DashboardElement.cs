using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.Gameplay
{
    /// <summary>Dessin des compteurs (régime, vitesse, rapport, voyants) et de l'écran central (heure, temps, cap, coffre).</summary>
    public sealed class DashboardElement : VisualElement
    {
        private const float CentreTop = 520f, CentreHeight = 500f, From = 140f, To = 400f;
        private static readonly Color Coral = new Color32(255, 122, 107, 255), Ice = new Color32(214, 226, 255, 255), Dim = new Color(0.72f, 0.79f, 1f, 0.2f), Quiet = new Color(0.78f, 0.84f, 1f, 0.62f), Amber = new Color32(255, 190, 84, 255), Ink = new Color32(9, 11, 20, 255), Slab = new Color32(24, 30, 52, 255);
        private static readonly string[] Winds = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        private readonly Label _speed, _gear, _hint, _clock, _weather, _place, _heading, _load, _loadHint;
        private readonly List<(Label Text, float Share, bool IsSpeed)> _marks = new List<(Label, float, bool)>();
        private readonly float _height, _centreWidth;
        private VehicleView _vehicle;
        private IReadOnlyPlayerProfile _profile;
        private IReadOnlyWorld _world;
        private float _top = 100f;

        public DashboardElement(Font font, Vector2 shapes)
        {
            pickingMode = PickingMode.Ignore;
            style.width = style.height = Dashboard.Pixels;
            _height = Mathf.Min(512f, Dashboard.Pixels / shapes.x);
            _centreWidth = Mathf.Min(Dashboard.Pixels, CentreHeight * shapes.y);

            float middle = _height / 2f;
            _speed = Text(font, 128f, Color.white, new Rect(362f, middle - 96f, 300f, 130f));
            Text(font, 28f, Quiet, new Rect(362f, middle + 26f, 300f, 36f)).text = "km/h";
            _gear = Text(font, 52f, Coral, new Rect(462f, middle + 70f, 100f, 60f));
            _hint = Text(font, 25f, Amber, new Rect(262f, 12f, 500f, 34f));
            for (int i = 0; i < 9; i++) _marks.Add((Text(font, 24f, Quiet, Rect.zero), i / 8f, true));
            for (int i = 0; i < 8; i++) _marks.Add((Text(font, 24f, Quiet, Rect.zero), i / 7f, false));

            float w = _centreWidth;
            _clock = Text(font, 118f, Color.white, new Rect(40f, CentreTop + 22f, w * 0.6f, 130f), TextAnchor.MiddleLeft);
            _weather = Text(font, 34f, Ice, new Rect(44f, CentreTop + 146f, w * 0.6f, 44f), TextAnchor.MiddleLeft);
            _heading = Text(font, 58f, Color.white, new Rect(w - 238f, CentreTop + 68f, 190f, 70f));
            _place = Text(font, 28f, Quiet, new Rect(w - 268f, CentreTop + 206f, 250f, 36f));
            _loadHint = Text(font, 30f, Quiet, new Rect(68f, CentreTop + 318f, w - 136f, 40f), TextAnchor.MiddleLeft);
            _load = Text(font, 40f, Color.white, new Rect(68f, CentreTop + 312f, w - 136f, 50f), TextAnchor.MiddleRight);
            generateVisualContent += Paint;
        }

        public Rect ClusterArea => new Rect(0f, 0f, Dashboard.Pixels, _height);
        public Rect CentreArea => new Rect(0f, CentreTop, _centreWidth, CentreHeight);
        public string Speed => _speed.text;

        private Vector2 SpeedCentre => new Vector2(812f, _height / 2f + 18f);
        private Vector2 EngineCentre => new Vector2(212f, _height / 2f + 18f);
        private float Radius => _height / 2f - 34f;

        private Label Text(Font font, float size, Color color, Rect place, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            Move(label, place);
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0f;
            label.style.unityTextAlign = anchor;
            label.style.unityFontDefinition = FontDefinition.FromFont(font);
            label.style.fontSize = size;
            label.style.color = color;
            Add(label);
            return label;
        }

        private static void Move(VisualElement item, Rect place)
        {
            item.style.left = place.x;
            item.style.top = place.y;
            item.style.width = place.width;
            item.style.height = place.height;
        }

        /// <param name="topSpeed">Vitesse la plus haute du véhicule, en km/h : le cadran va un peu plus loin.</param>
        public void Bind(VehicleView vehicle, IReadOnlyPlayerProfile profile, IReadOnlyWorld world, float topSpeed)
        {
            _vehicle = vehicle;
            _profile = profile;
            _world = world;
            _top = Mathf.Ceil((topSpeed + 8f) / 40f) * 40f;
            foreach ((Label text, float share, bool isSpeed) in _marks)
            {
                Vector2 at = (isSpeed ? SpeedCentre : EngineCentre) + Direction(Mathf.Lerp(From, To, share)) * (Radius - 48f);
                Move(text, new Rect(at.x - 40f, at.y - 17f, 80f, 34f));
                text.text = isSpeed ? (_top * share).ToString("0") : (share * 7f).ToString("0");
            }
        }

        public void Show()
        {
            Set(_speed, Mathf.RoundToInt(Mathf.Abs(_vehicle.Speed) * 3.6f).ToString());
            Set(_gear, _vehicle.GearName);
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            int space = _profile.Garage.Out?.Definition.Space ?? 0;
            Set(_hint, _vehicle.IsBraked ? "Frein à main" : _vehicle.IsSliding ? "Perte d'adhérence" : _vehicle.SnowUnder > 0.35f ? "Route enneigée" : "");
            int minutes = Mathf.FloorToInt((float)_world.Hour * 60f);
            Set(_clock, $"{minutes / 60:00}:{minutes % 60:00}");
            Set(_weather, $"{_vehicle.OutsideTemperature:0} °C dehors, jour {_world.Day}");
            Set(_heading, Winds[Mathf.RoundToInt(Mathf.Repeat(_vehicle.transform.eulerAngles.y, 360f) / 45f) % 8]);
            Set(_place, _vehicle.IsOnSnow ? "Montagne" : "Ville");
            Set(_loadHint, hardware.LoadedSpace == 0 ? "Coffre vide" : "Coffre");
            Set(_load, $"{hardware.LoadedSpace} / {space}");
            MarkDirtyRepaint();
        }

        private static void Set(Label label, string text)
        {
            if (label.text != text) label.text = text;
        }

        private static Vector2 Direction(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        private void Paint(MeshGenerationContext context)
        {
            if (_vehicle == null) return;
            Painter2D pen = context.painter2D;
            pen.lineCap = LineCap.Butt;
            Fill(pen, ClusterArea, 0f, Ink);
            Dial(pen, EngineCentre, _vehicle.Rpm, 7, 6f / 7f);
            Dial(pen, SpeedCentre, Mathf.Clamp01(Mathf.Abs(_vehicle.Speed) * 3.6f / _top), 8, 1f);
            if (_vehicle.AreLightsOn) Beam(pen, new Vector2(362f, _height - 36f));

            Fill(pen, CentreArea, 0f, Ink);
            Fill(pen, new Rect(40f, CentreTop + 282f, _centreWidth - 80f, 178f), 26f, Slab);
            Compass(pen, new Vector2(_centreWidth - 143f, CentreTop + 104f));
            int space = _profile.Garage.Out?.Definition.Space ?? 0, taken = _profile.Hardware.LoadedSpace;
            float width = (_centreWidth - 136f + 8f) / Mathf.Max(1, space);
            for (int i = 0; i < space; i++) Fill(pen, new Rect(68f + i * width, CentreTop + 384f, width - 8f, 40f), 10f, i < taken ? Coral : Dim);
        }

        private void Dial(Painter2D pen, Vector2 centre, float share, int steps, float danger)
        {
            Arc(pen, centre, Radius, From, To, 14f, Dim);
            if (danger < 1f) Arc(pen, centre, Radius, Mathf.Lerp(From, To, danger), To, 14f, new Color(1f, 0.3f, 0.26f, 0.55f));
            float angle = Mathf.Lerp(From, To, Mathf.Clamp01(share));
            if (share > 0.004f) Arc(pen, centre, Radius, From, angle, 14f, Coral);
            for (int i = 0; i <= steps * 5; i++)
            {
                bool isLong = i % 5 == 0;
                Vector2 along = Direction(Mathf.Lerp(From, To, i / (steps * 5f)));
                Line(pen, centre + along * (Radius - 14f), centre + along * (Radius - (isLong ? 30f : 21f)), isLong ? 4f : 2f, isLong ? Ice : Quiet);
            }
            Vector2 needle = Direction(angle);
            Line(pen, centre + needle * 34f, centre + needle * (Radius + 7f), 7f, Color.white);
            Arc(pen, centre, 30f, 0f, 360f, 5f, Dim);
        }

        private void Compass(Painter2D pen, Vector2 centre)
        {
            Arc(pen, centre, 82f, 0f, 360f, 5f, Dim);
            float north = -_vehicle.transform.eulerAngles.y - 90f;
            for (int i = 0; i < 24; i++)
            {
                Vector2 along = Direction(north + i * 15f);
                Line(pen, centre + along * 72f, centre + along * (i % 6 == 0 ? 58f : 65f), i % 6 == 0 ? 5f : 2f, i == 0 ? Coral : Quiet);
            }
        }

        /// <summary>Voyant des feux.</summary>
        private static void Beam(Painter2D pen, Vector2 at)
        {
            Color lit = new Color32(96, 224, 140, 255);
            Arc(pen, at, 11f, -90f, 90f, 5f, lit);
            for (int i = -1; i <= 1; i++) Line(pen, at + new Vector2(-10f, i * 9f), at + new Vector2(-30f, i * 9f + 5f), 4f, lit);
        }

        private static void Line(Painter2D pen, Vector2 from, Vector2 to, float width, Color color)
        {
            pen.strokeColor = color;
            pen.lineWidth = width;
            pen.BeginPath();
            pen.MoveTo(from);
            pen.LineTo(to);
            pen.Stroke();
        }

        private static void Arc(Painter2D pen, Vector2 centre, float radius, float from, float to, float width, Color color)
        {
            pen.strokeColor = color;
            pen.lineWidth = width;
            pen.BeginPath();
            pen.Arc(centre, radius, from, to);
            pen.Stroke();
        }

        private static void Fill(Painter2D pen, Rect area, float corner, Color color)
        {
            pen.fillColor = color;
            pen.BeginPath();
            pen.MoveTo(new Vector2(area.x + corner, area.y));
            pen.ArcTo(new Vector2(area.xMax, area.y), new Vector2(area.xMax, area.yMax), corner);
            pen.ArcTo(new Vector2(area.xMax, area.yMax), new Vector2(area.x, area.yMax), corner);
            pen.ArcTo(new Vector2(area.x, area.yMax), new Vector2(area.x, area.y), corner);
            pen.ArcTo(new Vector2(area.x, area.y), new Vector2(area.xMax, area.y), corner);
            pen.ClosePath();
            pen.Fill();
        }
    }
}
