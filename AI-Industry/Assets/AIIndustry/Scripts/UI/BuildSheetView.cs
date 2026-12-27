using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Fiche de la machine, visible quand on regarde l'établi : ce qui est monté, ce qui manque,
    /// et tout ce qui l'empêche de démarrer.
    /// </summary>
    internal sealed class BuildSheetView
    {
        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly VisualElement _panel;
        private readonly Label _state;
        private readonly Label _power;
        private readonly Label _faults;
        private readonly Dictionary<ComponentCategory, Label> _parts = new Dictionary<ComponentCategory, Label>();

        public BuildSheetView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _profile = profile;
            _panel = root.Q("fiche");
            _state = root.Q<Label>("fiche-etat");
            _power = root.Q<Label>("fiche-puissance");
            _faults = root.Q<Label>("fiche-problemes");

            VisualElement list = root.Q("fiche-pieces");
            foreach (ComponentCategory category in System.Enum.GetValues(typeof(ComponentCategory)))
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("fiche__piece");
                var name = new Label(HardwareTexts.Name(category)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("fiche__nom");
                var value = new Label { name = $"fiche-{category}", pickingMode = PickingMode.Ignore };
                row.Add(name);
                row.Add(value);
                list.Add(row);
                _parts.Add(category, value);
            }

            game.Player.Interactor.TargetChanged += OnTargetChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
        }

        public void Dispose()
        {
            _game.Player.Interactor.TargetChanged -= OnTargetChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnTargetChanged(Interactable target)
        {
            bool visible = target is WorkbenchInteractable;
            _panel.EnableInClassList("fiche--visible", visible);
            if (visible) Show();
        }

        private void OnHardwareChanged(HardwareChanged change) => Show();

        private void Show()
        {
            IReadOnlyComputerBuild computer = _profile.Hardware.Computer;
            IReadOnlyList<RejectionReason> faults = computer.FindFaults();
            foreach (KeyValuePair<ComponentCategory, Label> part in _parts)
            {
                IReadOnlyHardwareItem item = computer.Installed(part.Key);
                part.Value.text = item != null ? item.Product.Name : "À monter";
                if (item == null && part.Key == ComponentCategory.GraphicsCard && !faults.Contains(RejectionReason.NoDisplay)) part.Value.text = "Facultative";
                part.Value.EnableInClassList("fiche__valeur--absente", item == null);
            }

            _state.text = computer.IsRunning ? "En marche" : faults.Count == 0 ? "Prête à démarrer" : "Incomplète";
            _state.EnableInClassList("fiche__etat--prete", computer.IsRunning || faults.Count == 0);
            IReadOnlyHardwareItem supply = computer.Installed(ComponentCategory.PowerSupply);
            _power.text = supply != null ? $"{computer.WattsUsed} W sur {supply.Product.Capacity} W" : $"{computer.WattsUsed} W";

            // Les pièces absentes se lisent déjà dans la liste : on n'explique que le reste.
            var texts = new List<string>();
            foreach (RejectionReason fault in faults)
                if (!RejectionTexts.IsMissingPart(fault)) texts.Add(RejectionTexts.For(fault));
            _faults.text = string.Join("\n", texts);
            _faults.EnableInClassList("fiche__problemes--visible", texts.Count > 0);
        }
    }
}
