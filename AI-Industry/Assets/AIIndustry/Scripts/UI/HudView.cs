using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Argent, niveau, objectif, viseur et invite d'interaction.</summary>
    internal sealed class HudView
    {
        private const long VariationDurationMs = 1600;
        private const long PlaceRefreshMs = 200;

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly VisualElement _panel;
        private readonly Label _money;
        private readonly Label _variation;
        private readonly Label _place;
        private readonly Label _level;
        private readonly VisualElement _experience;
        private readonly VisualElement _objective;
        private readonly Label _objectiveTitle;
        private readonly Label _objectiveDetail;
        private readonly VisualElement _crosshair;
        private readonly VisualElement _prompt;
        private readonly Label _promptAction;
        private readonly Label _promptObject;
        private readonly Label _carried;
        private readonly IVisualElementScheduledItem _hideVariation;
        private readonly VisualElement _power;
        private readonly VisualElement _heat;
        private readonly Label _watts;
        private readonly Label _temperature;

        private Interactable _target;

        public HudView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _profile = profile;
            _panel = root.Q("hud");
            _carried = root.Q<Label>("en-main");
            _money = root.Q<Label>("argent");
            _variation = root.Q<Label>("variation");
            _level = root.Q<Label>("niveau");
            _experience = root.Q("experience");
            _objective = root.Q("objectif");
            _objectiveTitle = root.Q<Label>("objectif-titre");
            _objectiveDetail = root.Q<Label>("objectif-detail");
            _crosshair = root.Q("viseur");
            _prompt = root.Q("invite");
            _promptAction = root.Q<Label>("invite-action");
            _promptObject = root.Q<Label>("invite-objet");
            _hideVariation = _variation.schedule.Execute(() => _variation.EnableInClassList("solde__variation--visible", false));
            _hideVariation.Pause();

            _place = root.Q<Label>("lieu");
            _power = root.Q("courant");
            _heat = root.Q("chaleur");
            _watts = root.Q<Label>("courant-valeur");
            _temperature = root.Q<Label>("chaleur-valeur");
            ShowSurroundings();
            _place.schedule.Execute(ShowSurroundings).Every(PlaceRefreshMs);
            root.Q<Label>("invite-touche").text = game.Player.Input.InteractKeyName;
            _money.text = profile.Wallet.Balance.ToString();
            Refresh();

            game.Gateway.MoneyChanged += OnMoneyChanged;
            game.Gateway.DeviceChanged += OnDeviceChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Gateway.LabChanged += OnLabChanged;
            game.Gateway.ProgressChanged += OnProgressChanged;
            game.Player.Interactor.TargetChanged += OnTargetChanged;
        }

        public void Dispose()
        {
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.LabChanged -= OnLabChanged;
            _game.Gateway.ProgressChanged -= OnProgressChanged;
            _game.Player.Interactor.TargetChanged -= OnTargetChanged;
        }

        public void SetVisible(bool visible) => _panel.Show(visible);

        private void OnMoneyChanged(MoneyChanged change)
        {
            if (change.Player != _game.Gateway.LocalPlayer) return;

            Money amount = change.Transaction.Amount;
            _money.text = change.Transaction.BalanceAfter.ToString();
            _variation.text = amount.IsPositive ? $"+{amount}" : amount.ToString();
            _variation.EnableInClassList("solde__variation--gain", amount.IsPositive);
            _variation.EnableInClassList("solde__variation--perte", amount.IsNegative);
            _variation.EnableInClassList("solde__variation--visible", true);
            _hideVariation.ExecuteLater(VariationDurationMs);
        }

        private void OnTargetChanged(Interactable target)
        {
            _target = target;
            _crosshair.EnableInClassList("viseur--actif", target != null);
            _prompt.EnableInClassList("invite--visible", target != null);
            RefreshPrompt();
        }

        // « Allumer » devient « Éteindre » sans que le joueur ait à détourner le regard.
        private void OnDeviceChanged(DeviceChanged change) => Refresh();
        private void OnHardwareChanged(HardwareChanged change) => Refresh();
        private void OnLabChanged(LabChanged change) => Refresh();
        private void OnProgressChanged(ProgressChanged change) => Refresh();

        /// <summary>Lieu, courant et chaleur : ils changent sans événement, on les relit régulièrement.</summary>
        private void ShowSurroundings()
        {
            IReadOnlyPlayerEnergy energy = _profile.Energy;
            _place.text = _game.Space.Contains(_game.Player.transform.position) ? _game.Space.DisplayName : "Dehors";
            _watts.text = energy.HasPower ? $"{EnergyTexts.Watts(energy.WattsUsed)} sur {EnergyTexts.Watts(energy.Capacity)}" : "Courant coupé";
            _power.EnableInClassList("mesure--alerte", energy.IsOverloaded || !energy.HasPower);
            bool slowed = energy.ComputerSpeed < 1;
            _temperature.text = slowed ? $"PC {EnergyTexts.Degrees(energy.ComputerTemperature)}" : EnergyTexts.Degrees(energy.RoomTemperature);
            _heat.EnableInClassList("mesure--alerte", slowed);
        }

        private void Refresh()
        {
            IReadOnlyPlayerProgress progress = _profile.Progress;
            _level.text = $"Niveau {progress.Level}";
            _experience.Fill((progress.Experience - progress.ExperienceForLevel) / (double)(progress.ExperienceForNextLevel - progress.ExperienceForLevel));

            int count = _profile.Hardware.CarriedCount;
            _carried.text = count == 0 ? "" : $"{count} colis dans les bras. Déballez-les sur l'établi.";
            _carried.Show(count > 0);

            Objective next = Objectives.For(_profile).FirstOrDefault(objective => !objective.IsDone);
            _objective.Show(next.Title != null);
            _objectiveTitle.text = next.Title;
            _objectiveDetail.text = next.Detail;
            RefreshPrompt();
        }

        private void RefreshPrompt()
        {
            if (_target == null) return;
            _promptAction.text = _target.ActionText;
            _promptObject.text = _target.DisplayName;
        }
    }
}
