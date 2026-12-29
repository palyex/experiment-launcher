using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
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
        private readonly LevelRing _experience;
        private readonly VisualElement _objective;
        private readonly Label _objectiveTitle;
        private readonly Label _objectiveDetail;
        private readonly VisualElement _crosshair;
        private readonly VisualElement _prompt;
        private readonly Label _promptAction;
        private readonly Label _promptObject;
        private readonly VisualElement _primary;
        private readonly VisualElement _secondary;
        private readonly Label _secondaryAction;
        private readonly VisualElement _tertiary;
        private readonly Label _tertiaryAction;
        private readonly VisualElement _hands, _keys;
        private readonly Label _handsText;
        private readonly VisualElement _handsKeys;
        private readonly Label _income;
        private Interactable _target;
        private string _handsState;
        private readonly IVisualElementScheduledItem _hideVariation;
        private readonly VisualElement _power;
        private readonly VisualElement _heat;
        private readonly Label _watts;
        private readonly Label _temperature;
        private readonly Label _hour, _outdoor;
        private readonly VisualElement _weather;

        public HudView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _profile = profile;
            _panel = root.Q("hud");
            _hands = root.Q("en-main");
            _handsText = root.Q<Label>("en-main-texte");
            _handsKeys = root.Q("en-main-touches");
            _keys = root.Q("raccourcis");
            _income = root.Q<Label>("revenu");
            _primary = root.Q("invite-principale");
            _secondary = root.Q("invite-seconde");
            _secondaryAction = root.Q<Label>("invite-seconde-action");
            root.Q<Label>("invite-seconde-touche").text = game.Player.Input.SecondaryKeyName;
            _tertiary = root.Q("invite-troisieme");
            _tertiaryAction = root.Q<Label>("invite-troisieme-action");
            root.Q<Label>("invite-troisieme-touche").text = game.Player.Input.TurnKeyName;
            root.Q<Label>("raccourci-tablette").text = game.Player.Input.TabletKeyName;
            root.Q<Label>("raccourci-amis").text = game.Player.Input.FriendsKeyName;
            _money = root.Q<Label>("argent");
            _variation = root.Q<Label>("variation");
            _level = root.Q<Label>("niveau");
            _experience = new LevelRing().With("solde__arc");
            root.Q("anneau").Insert(0, _experience);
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
            _hour = root.Q<Label>("heure-valeur");
            _outdoor = root.Q<Label>("dehors-valeur");
            _weather = root.Q("meteo-icone");
            _heat = root.Q("chaleur");
            _watts = root.Q<Label>("courant-valeur");
            _temperature = root.Q<Label>("chaleur-valeur");
            ShowSurroundings();
            _place.schedule.Execute(ShowSurroundings).Every(PlaceRefreshMs);
            root.Q<Label>("invite-touche").text = game.Player.Input.InteractKeyName;
            _money.text = profile.Wallet.Balance.ToString();
            Refresh();

            game.Preferences.Changed += Refresh;
            game.Gateway.MoneyChanged += OnMoneyChanged;
            game.Gateway.DeviceChanged += OnDeviceChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Gateway.LabChanged += OnLabChanged;
            game.Gateway.ProgressChanged += OnProgressChanged;
            game.Player.Interactor.TargetChanged += OnTargetChanged;
        }

        public void Dispose()
        {
            _game.Preferences.Changed -= Refresh;
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.LabChanged -= OnLabChanged;
            _game.Gateway.ProgressChanged -= OnProgressChanged;
            _game.Player.Interactor.TargetChanged -= OnTargetChanged;
        }

        /// <summary>Chez soi, chez un autre joueur ou dans la rue.</summary>
        private string PlaceName()
        {
            Vector3 here = _game.Player.transform.position;
            if (_game.Space.Contains(here)) return _game.Space.DisplayName;
            if (_game.Shop.Inside.Contains(here + Vector3.up)) return "Fil Rouge";
            if (_game.Pets.Inside.Contains(here + Vector3.up)) return "Patte Douce";
            return _game.Homes != null && Multiplayer.Current != null && _game.Homes.TryFindAt(here, out PlayerId owner) ? $"Chez {Multiplayer.Current.Game.NameOf(owner)}" : _game.Region.Region == RegionCatalog.Of(_profile.Progress.Premises).Region ? "Dehors" : RegionTexts.Name(_game.Region.Region);
        }

        public void SetVisible(bool visible) => _panel.Show(visible);

        private void OnMoneyChanged(MoneyChanged change)
        {
            if (change.Player != _game.Gateway.LocalPlayer) return;

            Money amount = change.Transaction.Amount;
            _money.text = change.Transaction.BalanceAfter.ToString();
            if (change.Transaction.Reason == TransactionReason.AiRevenue) return; // chaque seconde : le gain par minute suffit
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
            _place.text = PlaceName();
            _watts.text = energy.HasPower ? $"{EnergyTexts.Watts(energy.WattsUsed)} sur {EnergyTexts.Watts(energy.Capacity)}" : "Courant coupé";
            _power.EnableInClassList("mesure--alerte", energy.IsOverloaded || !energy.HasPower);
            bool slowed = energy.ComputerSpeed < 1;
            _temperature.text = slowed ? $"PC à {EnergyTexts.Degrees(energy.ComputerTemperature)}" : EnergyTexts.Degrees(energy.RoomTemperature);
            _heat.EnableInClassList("mesure--alerte", slowed);
            _hour.text = WorldTexts.Hour(_game.Gateway.World);
            bool isCold = RegionCatalog.Get(_game.Region.Region).IsCold; // le temps qu'il fait là où l'on est
            WorldTexts.ShowIcon(_weather, _game.Gateway.World, isCold);
            _outdoor.text = EnergyTexts.Degrees(WorldTexts.Temperature(_game.Gateway.World, _game.Region.Region));
            Money income = _profile.Lab.IncomePerMinute;
            _income.text = income.IsPositive ? $"+{income} par min" : "";
            _income.Show(income.IsPositive);
            ShowHands();
            RefreshPrompt();
        }

        private void Refresh()
        {
            IReadOnlyPlayerProgress progress = _profile.Progress;
            _level.text = progress.Level.ToString();
            _experience.Set((progress.Experience - progress.ExperienceForLevel) / (double)(progress.ExperienceForNextLevel - progress.ExperienceForLevel));

            Objective next = Objectives.For(_profile).FirstOrDefault(objective => !objective.IsDone);
            _objective.Show(next.Title != null && _game.Preferences.ShowsObjective);
            _objectiveTitle.text = next.Title;
            _objectiveDetail.text = next.Detail;
            _keys.Show(_game.Preferences.ShowsKeys);
            RefreshPrompt();
        }

        private void RefreshPrompt()
        {
            if (_target == null) return;
            _prompt.EnableInClassList("invite--montage", _target is MachineView machine && !machine.IsClosed);
            string second = _target.SecondaryText;
            _primary.Show(_target.IsAvailable);
            _secondary.Show(second != null);
            string third = _target.TertiaryText;
            _tertiary.Show(third != null);
            _tertiaryAction.text = third ?? "";
            _promptAction.text = _target.ActionText;
            _promptObject.text = _target.DisplayName;
            _secondaryAction.text = second ?? "";
        }

        /// <summary>Ce que le joueur tient, et ce qu'il peut en faire là où il regarde.</summary>
        private void ShowHands()
        {
            Work work = _game.Gateway.WorkOf(_game.Gateway.LocalPlayer);
            IReadOnlyPlayerHardware hardware = work.Hardware;
            HandsContent hands = hardware.Hands;
            bool isShown = hands != HandsContent.Empty && !hardware.IsOnForklift;
            _hands.Show(isShown);
            if (!isShown)
            {
                _handsState = null;
                return;
            }
            PlacementState place = _game.Player.Placement.State;
            int empty = hardware.CarriedBoxes.Count;
            string content = hands == HandsContent.Part ? hardware.Held.Product.Name
                : hands == HandsContent.Computer ? HardwareTexts.Name(hardware, hardware.CarriedMachine)
                : hands == HandsContent.Device ? _game.Space.TryGetDevice(hardware.CarriedDevice, out DeviceView device) ? device.DisplayName : ""
                : hands == HandsContent.CableEnd ? $"{HardwareTexts.Name(hardware.EndCord)}, encore {_game.SpaceOf(work.Owner).Machines.Find(hardware.EndComputer.Id).LengthLeft:0.0}\u00A0m"
                : hands == HandsContent.EmptyBoxes ? empty == 1 ? "1 carton plié" : $"{empty} cartons pliés"
                : hardware.CarriedCount == 1 ? "1 carton" : $"{hardware.CarriedCount} cartons";
            bool isStrip = hands == HandsContent.Part && hardware.Held.Product.Category == ComponentCategory.PowerStrip, findsWall = _game.Player.Placement.FindsWallSocket;
            string state = content + place + (hands == HandsContent.Computer && IsAtCustomer(hardware.CarriedMachine)) + (isStrip && findsWall) + (hands == HandsContent.CableEnd && _target != null && _target.IsAvailable);
            if (state == _handsState) return;
            _handsState = state;
            _handsText.text = content;
            _handsKeys.Clear();
            PlayerInputReader input = _game.Player.Input;
            if (hands == HandsContent.CableEnd)
            {
                _handsKeys.Text(hardware.EndCord == ComponentCategory.PowerCord ? "Visez une prise ou une multiprise" : "Visez la box internet", "en-main__consigne");
                if (_target == null || !_target.IsAvailable) Key(input.InteractKeyName, "lâcher");
                return;
            }
            switch (place)
            {
                case PlacementState.Valid:
                    if (isStrip) _handsKeys.Text(findsWall ? "Se branche au mur" : "Aucune prise libre assez près", findsWall ? "en-main__consigne" : "en-main__alerte");
                    Key(input.InteractKeyName, "poser ici");
                    Key(input.TurnKeyName, "tourner");
                    break;
                case PlacementState.Blocked:
                    _handsKeys.Text("Pas la place ici", "en-main__alerte");
                    Key(input.TurnKeyName, "tourner");
                    break;
                case PlacementState.Outside when hands == HandsContent.Computer && IsAtCustomer(hardware.CarriedMachine): _handsKeys.Text("À installer chez ce client", "en-main__consigne"); break;
                case PlacementState.Outside: _handsKeys.Text(hands == HandsContent.EmptyBoxes ? "Le bac est devant chez vous" : "Rentrez chez vous pour poser", "en-main__alerte"); break;
            }
        }

        /// <summary>Vrai tout près d'un client qui attend ce PC.</summary>
        private bool IsAtCustomer(IReadOnlyComputer carried)
        {
            Vector3 here = _game.Player.transform.position;
            foreach (CustomerView customer in _game.Customers)
                if (carried != null && (customer.transform.position - here).sqrMagnitude < 144f && _profile.Orders.Find(customer.CustomerId) is IReadOnlyPcOrder order && order.IsAccepted && order.Check(carried.Build) == RejectionReason.None) return true;
            return false;
        }

        private void Key(string key, string action)
        {
            _handsKeys.Text(key, "touche");
            _handsKeys.Text(action, "en-main__action");
        }
    }
}
