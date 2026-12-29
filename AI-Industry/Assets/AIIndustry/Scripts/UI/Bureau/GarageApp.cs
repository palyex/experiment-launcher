using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Véhicules : le modèle tourne en direct dans le studio ; on l'achète, on l'essaie dans une autre couleur, on l'améliore, on le fait venir.</summary>
    internal sealed class GarageApp : DesktopApp
    {
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        private enum Page { Paint, Rims, Glow, Upgrades }

        private static readonly (Page Page, string Title, string Icon)[] Pages =
        {
            (Page.Paint, "Peinture", "paint-roller"), (Page.Rims, "Jantes", "disc-3"), (Page.Glow, "Néon", "rainbow"), (Page.Upgrades, "Améliorations", "wrench")
        };

        private readonly Dictionary<VehicleSlot, VehicleOption> _tried = new Dictionary<VehicleSlot, VehicleOption>();
        private VehicleDefinition _vehicle = VehicleCatalog.All[0];
        private Page _page;
        private VisualElement _screen;
        private VisualElement _models;
        private VisualElement _sheet;
        private VisualElement _tabs;
        private VisualElement _choices;
        private VisualElement _foot;
        private float _grab;
        private readonly List<(Button Button, Func<bool> IsAllowed)> _paid = new List<(Button, Func<bool>)>();

        public override string Id => "vehicules";
        public override string Title => "Véhicules";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(1240f, 900f);
        public override bool IsDark => true;

        private IReadOnlyVehicle Owned => Profile.Garage.Find(_vehicle.Id);
        private VehicleStudio Studio => Context.Game.Studio;

        protected override void Build(VisualElement body)
        {
            _vehicle = Profile.Garage.Out?.Definition ?? Profile.Garage.Vehicles.LastOrDefault()?.Definition ?? VehicleCatalog.All[0];
            _page = Page.Paint;
            _tried.Clear();
            body.AddToClassList("garage");
            _screen = body.Box("garage__studio");
            _screen.RegisterCallback<PointerDownEvent>(evt =>
            {
                _grab = evt.position.x;
                _screen.CapturePointer(evt.pointerId);
            });
            _screen.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_screen.HasPointerCapture(evt.pointerId)) return;
                Studio.Turn((_grab - evt.position.x) * 0.45f);
                _grab = evt.position.x;
            });
            _screen.RegisterCallback<PointerUpEvent>(evt => _screen.ReleasePointer(evt.pointerId));
            _models = _screen.Box("garage__modeles");
            _sheet = _screen.Box("garage__fiche");
            _sheet.pickingMode = PickingMode.Ignore;
            VisualElement panel = body.Box("garage__panneau");
            _tabs = panel.Box("garage__onglets");
            _choices = panel.Box("garage__choix");
            _foot = body.Box("garage__pied");
        }

        public override void Refresh()
        {
            _paid.Clear();
            foreach (VehicleSlot slot in _tried.Keys.ToArray())
                if (Current(slot) == _tried[slot]) _tried.Remove(slot);
            _screen.style.backgroundImage = Background.FromRenderTexture(Studio.Show(_vehicle, Shown));
            ShowModels();
            ShowSheet();
            ShowTabs();
            if (_page == Page.Upgrades) ShowUpgrades();
            else ShowOptions((VehicleSlot)(int)_page);
            ShowFoot();
        }

        /// <summary>Le solde change chaque seconde : les boutons restent en place sous la souris, seul leur état suit.</summary>
        public override void RefreshMoney()
        {
            foreach ((Button button, Func<bool> isAllowed) in _paid) button.SetEnabled(isAllowed());
        }

        public override void Tick() => Studio.Show(_vehicle, Shown); // la caméra s'éteint quand la fenêtre est cachée

        public override void Hide()
        {
            _tried.Clear();
            Studio.Hide();
        }

        private VehicleOption Current(VehicleSlot slot) => Owned?.Current(slot)
            ?? VehicleCatalog.FindOption(slot == VehicleSlot.Paint ? _vehicle.OriginalPaint : slot == VehicleSlot.Rims ? VehicleCatalog.OriginalRims : VehicleCatalog.NoGlow);

        private VehicleOption Shown(VehicleSlot slot) => _tried.TryGetValue(slot, out VehicleOption option) ? option : Current(slot);

        private bool IsAway(VehicleDefinition vehicle) => vehicle.RequiredRegion > PremisesCatalog.Get(Profile.Progress.Premises).Region;

        // ---------- Studio ----------

        private void ShowModels()
        {
            _models.Clear();
            foreach (VehicleDefinition item in VehicleCatalog.All)
            {
                Button button = _models.Button("", "garage__modele", () =>
                {
                    _vehicle = item;
                    _tried.Clear();
                    if (item.IsBoat && _page == (Page)(int)VehicleSlot.Rims) _page = (Page)(int)VehicleSlot.Paint;
                    Refresh();
                }).Named("vehicule-" + item.Id);
                button.EnableInClassList("garage__modele--actif", item == _vehicle);
                button.Text(item.Name, "garage__nom-modele");
                IReadOnlyVehicle owned = Profile.Garage.Find(item.Id);
                button.Text(owned != null ? owned == Profile.Garage.Out ? "Sorti" : "Au garage" : IsAway(item) ? RegionTexts.Lock(item.RequiredRegion) : item.RequiredLevel > Profile.Progress.Level ? $"Niveau {item.RequiredLevel}" : item.Price.ToString(), "garage__etat");
            }
        }

        private void ShowSheet()
        {
            _sheet.Clear();
            _sheet.Text(_vehicle.Name, "garage__titre");
            _sheet.Text(_vehicle.Pitch, "garage__accroche");
            float best = 1.25f * (1f + 0.15f * VehicleCatalog.MaxUpgrade), engine = 1f + 0.14f * VehicleCatalog.MaxUpgrade;
            float speed = Owned?.TopSpeed ?? _vehicle.TopSpeed, push = Owned?.Acceleration ?? _vehicle.Acceleration, grip = Owned?.Grip ?? _vehicle.Grip;
            Measure("Vitesse", $"{speed:0} km/h", speed / (78f * engine));
            Measure("Accélération", $"0 à 50 en {(13.9f / push).ToString("0.0", French)} s", push / (6.5f * (1f + 0.18f * VehicleCatalog.MaxUpgrade)));
            Measure(_vehicle.IsBoat ? "Tenue en mer" : "Tenue de route", $"{grip / best * 100f:0} %", grip / best);
            Measure("Coffre", _vehicle.Cargo == 1 ? $"{_vehicle.Space} cartons, ou 1 PC" : $"{_vehicle.Space} cartons, ou {_vehicle.Cargo} PC", _vehicle.Space / (float)VehicleCatalog.LargestSpace);
        }

        private void Measure(string name, string value, float ratio)
        {
            VisualElement line = _sheet.Box("garage__mesure");
            line.Text(name, "garage__mesure-nom");
            line.Text(value, "garage__mesure-valeur");
            _sheet.Gauge("jauge--fine garage__jauge").Fill(ratio);
        }

        // ---------- Choix ----------

        private void ShowTabs()
        {
            _tabs.Clear();
            foreach ((Page page, string title, string icon) in Pages)
            {
                if (_vehicle.IsBoat && page == (Page)(int)VehicleSlot.Rims) continue; // un bateau n'a pas de jantes
                Button tab = _tabs.IconButton(icon, title, "garage__onglet", () =>
                {
                    _page = page;
                    Refresh();
                }).Named("garage-" + page);
                tab.EnableInClassList("garage__onglet--actif", page == _page);
            }
        }

        private void ShowOptions(VehicleSlot slot)
        {
            _choices.Clear();
            foreach (VehicleOption option in VehicleCatalog.Options.Where(option => option.Slot == slot))
            {
                bool isOwned = option == Current(slot) || Owned != null && Owned.Owns(option) || !option.Price.IsPositive;
                Button choice = _choices.Button("", "pastille", () => Choose(option, isOwned)).Named("option-" + option.Id);
                choice.EnableInClassList("pastille--choisie", option == Shown(slot));
                VisualElement drop = choice.Box("pastille__couleur");
                drop.pickingMode = PickingMode.Ignore;
                if (option.Id == VehicleCatalog.NoGlow) drop.Icon("x", "pastille__rien");
                else drop.style.backgroundColor = Context.Art.Vehicles.Find(option.Id).color;
                choice.Text(option.Name, "pastille__nom");
                choice.Text(option == Current(slot) ? "Posé" : isOwned ? "À vous" : option.Price.ToString(), "pastille__etat");
            }
        }

        private void Choose(VehicleOption option, bool isOwned)
        {
            if (Owned != null && isOwned)
            {
                _tried.Remove(option.Slot);
                if (option != Current(option.Slot)) Context.Send(new CustomizeVehicleCommand(_vehicle.Id, option.Id));
            }
            else _tried[option.Slot] = option;
            Refresh();
        }

        private void ShowUpgrades()
        {
            _choices.Clear();
            Upgrade(VehiclePart.Engine, "Moteur", "Plus vite, et des départs plus vifs.", "gauge");
            if (_vehicle.IsBoat) Upgrade(VehiclePart.Tyres, "Hélice", "Il s'arrête plus court et tourne plus serré.", "fan");
            else Upgrade(VehiclePart.Tyres, "Pneus", "Il freine plus court et tourne plus serré.", "circle-dot");
        }

        private void Upgrade(VehiclePart part, string name, string detail, string icon)
        {
            int level = Owned?.Level(part) ?? 0;
            VisualElement card = _choices.Box("evolution");
            card.Icon(icon, "evolution__ico");
            VisualElement texts = card.Box("evolution__textes");
            texts.Text(name, "evolution__nom");
            texts.Text(detail, "evolution__detail");
            VisualElement steps = texts.Box("evolution__crans");
            for (int i = 0; i < VehicleCatalog.MaxUpgrade; i++) steps.Box("evolution__cran").EnableInClassList("evolution__cran--pose", i < level);
            if (level >= VehicleCatalog.MaxUpgrade)
            {
                card.Text("Au maximum", "evolution__fin");
                return;
            }
            Button buy = card.Button(VehicleCatalog.UpgradePrice(_vehicle, level + 1).ToString(), "bouton garage__acheter", () => Context.Send(new UpgradeVehicleCommand(_vehicle.Id, part))).Named("ameliorer-" + part);
            Pay(buy, () => Owned != null && Profile.Garage.CanUpgrade(Owned, part).IsAccepted);
        }

        private void Pay(Button button, Func<bool> isAllowed)
        {
            _paid.Add((button, isAllowed));
            button.SetEnabled(isAllowed());
        }

        // ---------- Actions ----------

        private void ShowFoot()
        {
            _foot.Clear();
            VehicleDefinition vehicle = _vehicle;
            if (Owned == null)
            {
                bool isAway = IsAway(vehicle), isLocked = vehicle.RequiredLevel > Profile.Progress.Level;
                _foot.Text(isAway ? $"Il se vend seulement {RegionTexts.To(vehicle.RequiredRegion)}. Vous pourrez vous y installer avec l'application Région."
                    : isLocked ? $"Il se vend à partir du niveau {vehicle.RequiredLevel}. Vous êtes au niveau {Profile.Progress.Level}."
                    : _tried.Count > 0 ? "Achetez d'abord le véhicule, vous pourrez ensuite changer ses couleurs." : vehicle.IsBoat ? "Il arrive tout de suite à votre ponton, derrière la maison." : "Il arrive tout de suite sur la place devant chez vous.", "garage__note");
                _foot.Text(vehicle.Price.ToString(), "garage__prix");
                Pay(_foot.Button("Acheter", "bouton bouton--grand garage__acheter", () => Context.Send(new BuyVehicleCommand(vehicle.Id))).Named("vehicule-acheter"), () => Profile.Garage.CanBuy(vehicle).IsAccepted);
                return;
            }
            if (_tried.Count > 0)
            {
                VehicleOption[] options = _tried.Values.ToArray();
                Money total = options.Aggregate(Money.Zero, (sum, option) => sum + option.Price);
                _foot.Text($"À l'essai : {string.Join(", ", options.Select(option => option.Name.ToLowerInvariant()))}.", "garage__note");
                _foot.Button("Annuler", "bouton bouton--grand bouton--sombre garage__second", () =>
                {
                    _tried.Clear();
                    Refresh();
                }).Named("vehicule-annuler");
                _foot.Text(total.ToString(), "garage__prix");
                Pay(_foot.Button("Acheter et poser", "bouton bouton--grand garage__acheter", () =>
                {
                    foreach (VehicleOption option in options) Context.Send(new CustomizeVehicleCommand(vehicle.Id, option.Id));
                }).Named("vehicule-poser"), () => Profile.Wallet.Balance >= total);
                return;
            }
            bool isOut = Profile.Garage.Out == Owned;
            _foot.Text(isOut ? "Il est dehors. Le rappeler le ramène sur sa place." : "Il attend au garage. Un seul véhicule sort à la fois.", "garage__note");
            if (isOut) _foot.Button("Rentrer au garage", "bouton bouton--grand bouton--sombre garage__second", () => Context.Send(new StoreVehicleCommand())).Named("vehicule-ranger");
            _foot.Button(vehicle.IsBoat ? isOut ? "Ramener au ponton" : "Mettre à l'eau" : isOut ? "Ramener devant chez vous" : "Sortir devant chez vous", "bouton bouton--grand garage__acheter", () =>
            {
                Context.Send(new CallVehicleCommand(vehicle.Id));
                Context.Game.Notifications.Post(vehicle.IsBoat ? "Votre bateau vous attend à votre ponton." : "Votre véhicule vous attend devant chez vous.");
            }).Named("vehicule-sortir");
        }
    }
}
