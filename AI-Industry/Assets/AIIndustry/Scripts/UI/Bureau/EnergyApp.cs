using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Énergie : consommation, facture, températures, appareils à couper et installation à améliorer.</summary>
    internal sealed class EnergyApp : DesktopApp
    {
        private const double HighLoad = 0.8, HottestRoom = 60, WarmRoom = 35;
        private static readonly Color Calm = new Color32(23, 146, 104, 255), High = new Color32(232, 144, 20, 255), Alert = new Color32(207, 58, 50, 255);

        private ArcMeter _meter;
        private Label _watts;
        private Label _capacity;
        private Label _advice;
        private Label _cost;
        private Label _due;
        private Label _next;
        private Label _room;
        private Label _computer;
        private VisualElement _roomGauge;
        private VisualElement _computerGauge;
        private VisualElement _stripGauge;
        private Label _strip;
        private VisualElement _devices;
        private VisualElement _upgrades;
        private Label _job;

        public override string Id => "energie";
        public override string Title => "Énergie";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(1180f, 820f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("energie");
            VisualElement left = body.Box("energie__gauche");
            left.Text("Consommation", "titre-app");
            VisualElement dial = left.Box("energie__cadran");
            _meter = new ArcMeter().With("energie__arc");
            dial.Add(_meter);
            VisualElement center = dial.Box("energie__centre");
            center.pickingMode = PickingMode.Ignore;
            _watts = center.Text("", "energie__watts").Named("energie-watts");
            _capacity = center.Text("", "energie__capacite").Named("energie-capacite");
            _advice = left.Text("", "energie__conseil").Named("energie-conseil");

            VisualElement figures = left.Box("devis");
            _cost = Figure(figures, "Coût actuel");
            _due = Figure(figures, "Facture en cours").Named("energie-facture");
            _next = Figure(figures, "Prélevée dans");

            left.Text("Températures", "etiquette");
            _roomGauge = Thermometer(left, "Pièce", out _room);
            _computerGauge = Thermometer(left, "PC le plus chaud", out _computer);
            _stripGauge = Thermometer(left, "Multiprise", out _strip);
            left.Text(RegionCatalog.Of(Profile.Progress.Premises).IsCold ? "Le froid de la montagne refroidit vos machines. Ni ventilateur ni climatiseur ici." : $"Au-dessus de {EnergyCatalog.SlowTemperature} °C un PC ralentit. À {EnergyCatalog.StopTemperature} °C il s'arrête tout seul. Une porte ouverte, un ventilateur ou un climatiseur le soulagent.", "note");

            VisualElement right = body.Box("energie__droite");
            right.Text("Appareils", "titre-app");
            _devices = right.Scroll("energie__appareils").Named("energie-appareils");
            right.Text("Améliorer", "titre-app");
            _upgrades = right.Scroll("energie__ameliorations").Named("energie-ameliorations");
        }

        public override void Refresh()
        {
            ShowDevices();
            ShowUpgrades();
            Tick();
        }

        public override void Tick()
        {
            IReadOnlyPlayerEnergy energy = Profile.Energy;
            float load = energy.WattsUsed / (float)energy.Capacity;
            // Le repère montre ce que demanderait un entraînement, seulement quand cela change quelque chose.
            _meter.Set(load, energy.IsOverloaded ? Alert : load > HighLoad ? High : Calm, energy.WattsWhileTraining > energy.WattsUsed ? energy.WattsWhileTraining / (float)energy.Capacity : -1f);
            _watts.text = EnergyTexts.Watts(energy.WattsUsed);
            _capacity.text = $"sur {EnergyTexts.Watts(energy.Capacity)}";
            _advice.text = EnergyTexts.Advice(Profile, out bool alert);
            _advice.EnableInClassList("energie__conseil--alerte", alert);
            _cost.text = $"{energy.CostPerMinute} par min";
            _due.text = energy.Due.ToString();
            _next.text = Ui.Duration(energy.SecondsToBill);
            if (_job != null) _job.text = $"Travaux terminés dans {Ui.Duration(energy.JobSecondsLeft)}.";

            Fill(_roomGauge, _room, energy.RoomTemperature, HottestRoom, energy.RoomTemperature > WarmRoom, false);
            Fill(_computerGauge, _computer, energy.ComputerTemperature, EnergyCatalog.StopTemperature, energy.ComputerTemperature > EnergyCatalog.SlowTemperature - 10, energy.ComputerTemperature > EnergyCatalog.SlowTemperature);
            string[] strips = Profile.Hardware.Items.Where(item => item.StripId != null && item.WallSocket != null).Select(item => item.StripId).ToArray();
            _stripGauge.parent.style.display = strips.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (strips.Length == 0) return;
            double strip = energy.RoomTemperature + strips.Max(energy.StripHeat);
            Fill(_stripGauge, _strip, strip, EnergyCatalog.StopTemperature, strip > EnergyCatalog.HotStrip - 12, strip > EnergyCatalog.HotStrip);
        }

        private static void Fill(VisualElement gauge, Label label, double temperature, double max, bool warm, bool hot)
        {
            gauge.Fill((temperature - 10) / (max - 10));
            gauge.EnableInClassList("jauge__plein--chaud", warm && !hot);
            gauge.EnableInClassList("jauge__plein--brulant", hot);
            label.text = EnergyTexts.Degrees(temperature);
        }

        private static VisualElement Thermometer(VisualElement parent, string name, out Label value)
        {
            VisualElement row = parent.Box("temperature");
            row.Text(name, "temperature__nom");
            VisualElement gauge = row.Gauge("temperature__jauge");
            gauge.AddToClassList("jauge__plein--frais");
            value = row.Text("", "temperature__valeur");
            return gauge;
        }

        private static Label Figure(VisualElement parent, string label)
        {
            VisualElement box = parent.Box("devis__case");
            box.Text(label, "devis__titre");
            return box.Text("", "devis__valeur");
        }

        private void ShowDevices()
        {
            _devices.Clear();
            foreach (IReadOnlyComputer computer in Profile.Hardware.Computers.Where(item => !item.IsAway))
            {
                int id = computer.Id;
                Device($"pc-{id}", HardwareTexts.Name(Profile.Hardware, computer), computer.Build.IsRunning, computer.Build.WattsUsed, () => Context.Send(new ToggleComputerCommand(id)));
            }
            IEnumerable<DeviceDefinition> devices = Profile.Space.Devices.Where(device => device.Watts > 0 && !IsMissing(device.Id)).OrderByDescending(device => device.Watts);
            foreach (DeviceDefinition device in devices)
            {
                Profile.Space.TryGetDevice(device.Id, out DeviceState state);
                string name = Context.Game.Space.TryGetDevice(device.Id, out DeviceView view) ? view.DisplayName : device.Id;
                Device(device.Id, name, state.IsRunning, device.Watts, () => Context.Send(new ToggleDeviceCommand(Context.Game.Gateway.LocalPlayer, device.Id)));
            }
        }

        private bool IsMissing(string deviceId) =>
            EnergyCatalog.AllEquipment.Any(equipment => EnergyCatalog.DeviceId(equipment) == deviceId && !Profile.Energy.Owns(equipment));

        private void Device(string id, string name, bool running, int watts, Action toggle)
        {
            VisualElement row = _devices.Box("appareil");
            row.EnableInClassList("appareil--allume", running);
            VisualElement texts = row.Box("appareil__textes");
            texts.Text(name, "appareil__nom");
            texts.Text(running ? "En marche" : "Éteint", "appareil__etat");
            row.Text(EnergyTexts.Watts(watts), "appareil__watts");
            Button toggleButton = row.Button("", "bascule", toggle).Named($"energie-{id}");
            toggleButton.EnableInClassList("bascule--allumee", running);
            toggleButton.tooltip = running ? "Éteindre" : "Allumer";
            toggleButton.Box("bascule__bouton").pickingMode = PickingMode.Ignore;
        }

        private void ShowUpgrades()
        {
            _upgrades.Clear();
            IReadOnlyPlayerEnergy energy = Profile.Energy;
            Premises premises = Profile.Progress.Premises;
            PremisesDefinition site = PremisesCatalog.Get(premises);
            _job = null;
            if (energy.Job != ElectricianJob.None)
            {
                VisualElement work = _upgrades.Box("electricien").Named("energie-electricien");
                work.Icon("plug", "electricien__ico");
                VisualElement texts = work.Box("electricien__textes");
                texts.Text(energy.Job == ElectricianJob.Power ? "L'électricien augmente la puissance" : $"L'électricien pose une prise {Where(energy.JobStorey)}", "electricien__titre");
                _job = texts.Text("", "electricien__detail");
            }

            int next = energy.Plan + 1;
            bool isHighest = next >= site.Capacities.Count;
            VisualElement picture = Upgrade("puissance", isHighest ? "Puissance maximale" : $"Installation {EnergyTexts.Watts(site.Capacities[next])}",
                isHighest ? $"{EnergyTexts.Watts(energy.Capacity)} disponibles." : $"L'électricien remplace celle de {EnergyTexts.Watts(energy.Capacity)}.",
                isHighest ? (Money?)null : site.PlanPrices[next], energy.CanUpgrade(), () => Context.Send(new CallElectricianCommand(ElectricianJob.Power)));
            picture.Icon("zap", "amelioration__ico");
            // Une ligne par étage : c'est le joueur qui choisit où la prise est posée.
            SpaceLayout layout = Context.Game.Space.Layout;
            int[] storeys = Enumerable.Range(0, 3).Where(storey => layout.ExtraRanks(storey).Any()).ToArray();
            foreach (int item in storeys)
            {
                int storey = item, left = energy.SocketsLeft(storey);
                string place = storeys.Length > 1 ? " " + Where(storey) : "";
                picture = Upgrade(storey == storeys[0] ? "prise" : $"prise-{storey}", left == 0 ? $"Toutes les prises sont posées{place}" : $"Une prise de plus{place}",
                    left == 0 ? "Il ne reste plus de place au mur." : left == 1 ? "Un PC de plus. C'est la dernière possible ici." : $"Un PC de plus. {left} places possibles.",
                    left == 0 ? (Money?)null : energy.SocketPrice, energy.CanAddSocket(storey), () => Context.Send(new CallElectricianCommand(ElectricianJob.Socket, storey)));
                picture.Icon("plug", "amelioration__ico");
            }
            foreach (Equipment equipment in EnergyCatalog.AllEquipment)
            {
                Equipment item = equipment;
                if (!EnergyCatalog.IsAvailable(premises, item)) continue;
                picture = Upgrade(EnergyCatalog.DeviceId(item), EnergyTexts.Name(item), EnergyTexts.Pitch(item),
                    energy.Owns(item) ? (Money?)null : EnergyCatalog.Price(premises, item), energy.CanBuy(item), () => Context.Send(new BuyEquipmentCommand(item)));
                picture.style.backgroundImage = Context.Art.Product(EnergyCatalog.DeviceId(item == Equipment.Fan ? item : Equipment.AirConditioner));
            }
        }

        private static string Where(int storey) => storey == 0 ? "au rez-de-chaussée" : storey == 1 ? "à l'étage" : "au second étage";

        private VisualElement Upgrade(string id, string name, string detail, Money? price, CommandResult canBuy, Action buy)
        {
            VisualElement row = _upgrades.Box("amelioration");
            VisualElement picture = row.Box("amelioration__photo photo");
            VisualElement texts = row.Box("amelioration__textes");
            texts.Text(name, "amelioration__nom");
            texts.Text(detail, "amelioration__detail");
            if (price == null)
            {
                row.Box("amelioration__fait").Icon("check", "amelioration__coche");
                return picture;
            }
            Button button = row.Button(price.ToString(), "bouton bouton--principal", buy).Named($"energie-acheter-{id}");
            button.SetEnabled(canBuy.IsAccepted);
            return picture;
        }
    }
}
