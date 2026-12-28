using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Moniteur : activité des ordinateurs, puissance disponible et état de chaque PC monté.</summary>
    internal sealed class MonitorApp : DesktopApp
    {
        private const int Points = 80;
        private static readonly Color Green = new Color32(20, 158, 136, 255), Grid = new Color32(220, 225, 236, 255);

        private readonly List<float> _activity = new List<float>();
        private LineChart _chart;
        private Label _load;
        private Label _compute;
        private Label _memory;
        private Label _watts;
        private Label _temperature;
        private VisualElement _parts;
        private VisualElement _computers;
        private readonly List<(IReadOnlyComputer Computer, Label State)> _states = new List<(IReadOnlyComputer, Label)>();
        private int _chosen;

        public override string Id => "moniteur";
        public override string Title => "Moniteur";
        public override Vector2 Size => new Vector2(1060f, 700f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("moniteur");
            VisualElement left = body.Box("moniteur__gauche");
            VisualElement head = left.Box("atelier__entete");
            head.Text("Activité", "titre-app");
            _load = head.Text("", "moniteur__charge");
            _chart = new LineChart(Green, Grid).With("moniteur__courbe");
            left.Add(_chart);
            VisualElement figures = left.Box("devis");
            _compute = Figure(figures, "Puissance");
            _memory = Figure(figures, "Mémoire IA");
            _watts = Figure(figures, "Consommation");
            _temperature = Figure(figures, "Température");
            left.Text("Tous les ordinateurs allumés travaillent ensemble pour votre IA : leur puissance et leur mémoire s'additionnent.", "note");
            VisualElement right = body.Box("moniteur__droite");
            right.Text("Vos PC", "titre-app");
            _computers = right.Scroll("moniteur__pc").Named("moniteur-pc");
            _parts = right.Scroll("moniteur__pieces");
        }

        private static Label Figure(VisualElement parent, string label)
        {
            VisualElement box = parent.Box("devis__case");
            box.Text(label, "devis__titre");
            return box.Text("", "devis__valeur");
        }

        public override void Refresh()
        {
            IReadOnlyPlayerHardware hardware = Profile.Hardware;
            IReadOnlyComputer chosen = hardware.FindComputer(_chosen) ?? hardware.Current;
            _computers.Clear();
            _states.Clear();
            foreach (IReadOnlyComputer item in hardware.Computers.Where(computer => !computer.IsLoaded))
            {
                Button tile = _computers.Button("", "pc", () => Choose(item.Id)).Named($"moniteur-pc-{item.Id}");
                tile.EnableInClassList("pc--choisi", item == chosen);
                tile.Photo(Context.Art, item.Build.Installed(ComponentCategory.Case).Product, "pc__photo");
                VisualElement text = tile.Box("pc__textes");
                text.pickingMode = PickingMode.Ignore;
                text.Text(HardwareTexts.Name(hardware, item), "pc__nom");
                _states.Add((item, text.Text("", "pc__etat")));
            }
            _compute.text = HardwareTexts.Compute(Profile.Compute);
            _memory.text = $"{Profile.AiMemory}\u00A0Go";
            _parts.Clear();
            if (chosen == null) _parts.Text("Aucun PC pour l'instant. Commandez un boîtier dans la boutique, puis posez-le par terre.", "note");
            if (chosen == null) return;
            IReadOnlyComputerBuild computer = chosen.Build;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem part = computer.Installed(category);
                VisualElement row = _parts.Box("composant");
                row.EnableInClassList("composant--absent", part == null);
                if (part != null) row.Photo(Context.Art, part.Product, "composant__photo");
                else row.Icon(ComputerSheetView.CategoryIcon(category), "composant__ico");
                VisualElement texts = row.Box("composant__textes");
                texts.Text(part?.Product.Name ?? HardwareTexts.Name(category, computer.IsServer), "composant__nom");
                texts.Text(part != null ? HardwareTexts.Specs(part.Product) : HardwareQueries.IsOptional(category) ? "Facultatif" : "Non monté", "composant__detail");
            }
        }

        private void Choose(int computerId)
        {
            _chosen = computerId;
            Refresh();
        }

        public override void Tick()
        {
            foreach ((IReadOnlyComputer item, Label state) in _states)
            {
                state.text = !item.Build.IsRunning ? "Éteint" : $"{HardwareTexts.Compute(item.Build.Compute)}, {EnergyTexts.Degrees(item.Temperature)}";
                state.EnableInClassList("pc__etat--chaud", item.Speed < 1);
            }
            _watts.text = Profile.Energy.ComputerWatts > 0 ? EnergyTexts.Watts(Profile.Energy.ComputerWatts) : "Éteint";
            _temperature.text = EnergyTexts.Degrees(Profile.Energy.ComputerTemperature);
            _compute.text = HardwareTexts.Compute(Profile.Compute); // elle baisse quand le PC chauffe
            bool training = Profile.Lab.IsTraining && Profile.Compute > 0;
            float target = training ? 0.93f : Profile.Compute > 0 ? 0.06f : 0f;
            float last = _activity.Count > 0 ? _activity[_activity.Count - 1] : target;
            float noise = Profile.Compute > 0 ? (Mathf.PerlinNoise(Time.unscaledTime * 1.9f, 3f) - 0.5f) * 0.09f : 0f;
            _activity.Add(Mathf.Clamp01(Mathf.Lerp(last, target, 0.35f) + noise));
            if (_activity.Count > Points) _activity.RemoveAt(0);
            _load.text = $"{Mathf.RoundToInt(_activity[_activity.Count - 1] * 100f)} %";
            _chart.Set(_activity, 1f, Points);
        }
    }
}
