using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Avancement du montage, en haut de l'écran : une case par pièce, la suivante mise en avant. Elle n'apparaît que
    /// devant un PC en chantier, ou quand on tient une pièce pour lui.
    /// </summary>
    internal sealed class AssemblyStripView
    {
        private const long PopMs = 260, RefreshMs = 120, GainMs = 1900;

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerHardware _hardware;
        private readonly VisualElement _strip;
        private readonly VisualElement _steps;
        private readonly Label _title;
        private readonly Label _gain;
        private readonly IVisualElementScheduledItem _hideGain;
        private readonly Dictionary<ComponentCategory, VisualElement> _cells = new Dictionary<ComponentCategory, VisualElement>();
        /// <summary>Un charm se met quand on veut : ce n'est pas une étape du montage.</summary>
        private static readonly ComponentCategory[] Steps = ComputerBuild.BuildOrder.Where(category => category != ComponentCategory.Charm).ToArray();

        private IReadOnlyComputer _shown;
        private int _compute;

        public AssemblyStripView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _hardware = profile.Hardware;
            _strip = root.Q("montage");
            _strip.Clear();
            _title = _strip.Text("", "montage__titre");
            _steps = _strip.Box("montage__pieces");
            foreach (ComponentCategory category in Steps)
            {
                VisualElement cell = _steps.Box("montage__case");
                cell.pickingMode = PickingMode.Ignore;
                cell.Icon(ComputerSheetView.CategoryIcon(category), "montage__ico");
                _cells.Add(category, cell);
            }
            _gain = _strip.Text("", "montage__gain");
            _hideGain = _gain.schedule.Execute(() => _gain.EnableInClassList("montage__gain--visible", false));
            _hideGain.Pause();
            _strip.schedule.Execute(Refresh).Every(RefreshMs);
        }

        /// <summary>PC que l'on regarde s'il est en chantier ; sinon celui qui attend la pièce tenue.</summary>
        private IReadOnlyComputer Current()
        {
            IReadOnlyPlayerHardware hardware = _game.Gateway.WorkOf(_game.Gateway.LocalPlayer).Hardware;
            if (_game.Player.Interactor.Target is MachineView machine && machine.Data != null && (!IsDone(machine.Data) || machine.IsMoving)) return machine.Data;
            if (hardware.Hands == HandsContent.Part) return hardware.Computers.LastOrDefault(computer => computer.Build.CanInstall(hardware.Held.Product).IsAccepted);
            return hardware.Hands == HandsContent.CableEnd ? hardware.EndComputer : null;
        }

        private static bool IsDone(IReadOnlyComputer computer) => computer.Build.IsRunning || computer.Build.FindFaults().Count == 0;

        private void Refresh()
        {
            IReadOnlyComputer computer = Current();
            _strip.EnableInClassList("montage--visible", computer != null);
            if (computer == null) return;
            IReadOnlyComputerBuild build = computer.Build;
            bool isSame = computer == _shown;
            _shown = computer;

            ComponentCategory? next = null;
            int done = 0, needed = 0;
            foreach (ComponentCategory category in Steps)
            {
                bool isIn = IsIn(build, category), isOptional = HardwareQueries.IsOptional(category);
                if (isIn) done++;
                if (isIn || !isOptional) needed++;
                if (!isIn && !isOptional) next ??= category;
                VisualElement cell = _cells[category];
                if (isIn && isSame && !cell.ClassListContains("montage__case--faite")) Pop(cell);
                cell.EnableInClassList("montage__case--faite", isIn);
                cell.EnableInClassList("montage__case--facultative", !isIn && isOptional);
            }
            foreach (KeyValuePair<ComponentCategory, VisualElement> cell in _cells) cell.Value.EnableInClassList("montage__case--suivante", cell.Key == next);
            _title.text = next == null ? build.NextCable != null ? "Branchez les câbles de l'alimentation" : "Tout est en place" : $"{done} sur {needed}, ensuite {HardwareTexts.WithArticle(next.Value, build.IsServer)}";

            int gained = build.Compute - _compute;
            _compute = build.Compute;
            if (!isSame || gained <= 0) return;
            _gain.text = "+" + HardwareTexts.Compute(gained);
            _gain.EnableInClassList("montage__gain--visible", true);
            _hideGain.ExecuteLater(GainMs);
        }

        /// <summary>Un câble mural ne compte qu'une fois branché au mur.</summary>
        private static bool IsIn(IReadOnlyComputerBuild build, ComponentCategory category) =>
            build.Installed(category) != null && (!ComputerBuild.IsCord(category) || build.PluggedInto(category) != null);

        private static void Pop(VisualElement cell)
        {
            cell.AddToClassList("montage__case--saute");
            cell.schedule.Execute(() => cell.RemoveFromClassList("montage__case--saute")).ExecuteLater(PopMs);
        }
    }
}
