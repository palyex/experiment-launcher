using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Argent, nom du lieu, viseur et invite d'interaction.</summary>
    internal sealed class HudView
    {
        private const long VariationDurationMs = 1600;
        private const long PlaceRefreshMs = 200;

        private readonly LocalGame _game;
        private readonly Label _money;
        private readonly Label _variation;
        private readonly VisualElement _crosshair;
        private readonly VisualElement _prompt;
        private readonly Label _promptAction;
        private readonly Label _promptObject;
        private readonly IVisualElementScheduledItem _hideVariation;

        private readonly IReadOnlyPlayerProfile _profile;
        private readonly Label _carried;
        private readonly Label _place;

        private Interactable _target;

        public HudView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _profile = profile;
            _carried = root.Q<Label>("en-main");
            _money = root.Q<Label>("argent");
            _variation = root.Q<Label>("variation");
            _crosshair = root.Q("viseur");
            _prompt = root.Q("invite");
            _promptAction = root.Q<Label>("invite-action");
            _promptObject = root.Q<Label>("invite-objet");
            _hideVariation = _variation.schedule.Execute(() => _variation.EnableInClassList("solde__variation--visible", false));
            _hideVariation.Pause();

            _place = root.Q<Label>("lieu");
            ShowPlace();
            _place.schedule.Execute(ShowPlace).Every(PlaceRefreshMs);
            root.Q<Label>("invite-touche").text = game.Player.Input.InteractKeyName;
            _money.text = profile.Wallet.Balance.ToString();
            ShowCarried();

            game.Gateway.MoneyChanged += OnMoneyChanged;
            game.Gateway.DeviceChanged += OnDeviceChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Player.Interactor.TargetChanged += OnTargetChanged;
        }

        public void Dispose()
        {
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Player.Interactor.TargetChanged -= OnTargetChanged;
        }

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
        private void OnDeviceChanged(DeviceChanged change) => RefreshPrompt();

        private void OnHardwareChanged(HardwareChanged change)
        {
            ShowCarried();
            RefreshPrompt();
        }

        private void ShowPlace() => _place.text = _game.Space.Contains(_game.Player.transform.position) ? _game.Space.DisplayName : "Dehors";

        private void ShowCarried()
        {
            IReadOnlyHardwareItem item = _profile.Hardware.Carried;
            _carried.text = item != null ? $"En main : {item.Product.Name}" : "";
        }

        private void RefreshPrompt()
        {
            if (_target == null) return;
            _promptAction.text = _target.ActionText;
            _promptObject.text = _target.DisplayName;
        }
    }
}
