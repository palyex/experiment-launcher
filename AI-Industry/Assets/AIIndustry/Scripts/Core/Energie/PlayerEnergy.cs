using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    public enum EnergyChange
    {
        /// <summary>Trop d'appareils allumés : le disjoncteur va sauter.</summary>
        Overloaded = 0,
        Tripped,
        /// <summary>Le PC est trop chaud et ralentit.</summary>
        Slowed,
        /// <summary>Le PC est revenu à une température normale.</summary>
        Recovered,
        /// <summary>Le PC s'est arrêté tout seul pour se protéger.</summary>
        Overheated,
        Billed,
        /// <summary>La facture n'a pas pu être payée en entier : le reste s'ajoute à la suivante.</summary>
        Unpaid,
        Upgraded,
        Installed
    }

    public interface IReadOnlyPlayerEnergy
    {
        /// <summary>Faux quand le disjoncteur est baissé.</summary>
        bool HasPower { get; }
        int Plan { get; }

        /// <summary>Watts disponibles.</summary>
        int Capacity { get; }

        /// <summary>Watts consommés en ce moment par tout le local.</summary>
        int WattsUsed { get; }

        /// <summary>Watts consommés en ce moment par le PC de l'établi.</summary>
        int ComputerWatts { get; }

        /// <summary>Watts que demanderaient les appareils allumés pendant un entraînement.</summary>
        int WattsWhileTraining { get; }
        bool IsOverloaded { get; }

        double RoomTemperature { get; }
        double ComputerTemperature { get; }

        /// <summary>1 à pleine vitesse, moins si le PC est trop chaud.</summary>
        double ComputerSpeed { get; }

        Money CostPerMinute { get; }

        /// <summary>Consommation pas encore payée.</summary>
        Money Due { get; }
        double SecondsToBill { get; }

        bool Owns(Equipment equipment);
        CommandResult CanUpgrade();
        CommandResult CanBuy(Equipment equipment);
    }

    /// <summary>
    /// Électricité, chaleur et factures d'un joueur. Ne pas pouvoir payer ne coupe jamais le courant :
    /// un joueur sans argent peut toujours entraîner une IA pour se refaire.
    /// </summary>
    public sealed class PlayerEnergy : IReadOnlyPlayerEnergy
    {
        private readonly Wallet _wallet;
        private readonly PlayerSpace _space;
        private readonly PlayerHardware _hardware;
        private readonly Func<bool> _isTraining;
        private readonly HashSet<Equipment> _equipment = new HashSet<Equipment>();
        private double _overload;
        private double _dueCents;
        private double _sinceBill;
        private bool _isSlowed;

        public PlayerEnergy(Wallet wallet, PlayerSpace space, PlayerHardware hardware, Func<bool> isTraining)
        {
            _wallet = wallet;
            _space = space;
            _hardware = hardware;
            _isTraining = isTraining;
            RoomTemperature = ComputerTemperature = EnergyCatalog.OutsideTemperature;
        }

        public event Action<EnergyChange> Changed;

        // Un local sans tableau électrique est toujours alimenté.
        public bool HasPower => !_space.TryGetDevice(EnergyCatalog.BreakerId, out DeviceState breaker) || breaker.IsRunning;
        public int Plan { get; private set; }
        public int Capacity => EnergyCatalog.Capacity(Plan);
        public int WattsUsed => _space.WattsUsed + ComputerWatts;
        public int ComputerWatts => Load(_isTraining());
        public int WattsWhileTraining => _space.WattsUsed + Load(true);
        public bool IsOverloaded => WattsUsed > Capacity;
        public double RoomTemperature { get; private set; }
        public double ComputerTemperature { get; private set; }

        public double ComputerSpeed
        {
            get
            {
                double excess = (ComputerTemperature - EnergyCatalog.SlowTemperature) / (EnergyCatalog.StopTemperature - EnergyCatalog.SlowTemperature);
                return 1 - (1 - EnergyCatalog.SlowestSpeed) * Math.Max(0, Math.Min(1, excess));
            }
        }

        public Money CostPerMinute => Money.FromCents((long)Math.Round(WattsUsed * EnergyCatalog.CentsPerWattMinute));
        public Money Due => Money.FromCents((long)Math.Floor(_dueCents + 1e-6));
        public double SecondsToBill => EnergyCatalog.BillSeconds - _sinceBill;

        public bool Owns(Equipment equipment) => _equipment.Contains(equipment);

        public CommandResult CanUpgrade()
        {
            if (Plan + 1 >= EnergyCatalog.PlanCount) return CommandResult.Rejected(RejectionReason.HighestPlan);
            return CanPay(EnergyCatalog.PlanPrice(Plan + 1));
        }

        public CommandResult CanBuy(Equipment equipment)
        {
            if (!Enum.IsDefined(typeof(Equipment), equipment)) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            return Owns(equipment) ? CommandResult.Rejected(RejectionReason.AlreadyOwned) : CanPay(EnergyCatalog.Price(equipment));
        }

        public CommandResult Upgrade()
        {
            CommandResult result = CanUpgrade();
            if (result.IsAccepted) result = _wallet.Debit(EnergyCatalog.PlanPrice(Plan + 1), TransactionReason.PowerPlan);
            if (!result.IsAccepted) return result;
            Plan++;
            Changed?.Invoke(EnergyChange.Upgraded);
            return result;
        }

        public CommandResult Buy(Equipment equipment)
        {
            CommandResult result = CanBuy(equipment);
            if (result.IsAccepted) result = _wallet.Debit(EnergyCatalog.Price(equipment), TransactionReason.Equipment);
            if (!result.IsAccepted) return result;
            _equipment.Add(equipment);
            Changed?.Invoke(EnergyChange.Installed);
            return result;
        }

        /// <summary>Vrai si cet appareil existe dans le décor mais n'a pas encore été acheté.</summary>
        internal bool IsMissing(string deviceId)
        {
            foreach (Equipment equipment in new[] { Equipment.Fan, Equipment.AirConditioner })
                if (EnergyCatalog.DeviceId(equipment) == deviceId) return !Owns(equipment);
            return false;
        }

        internal void Advance(double seconds)
        {
            AdvanceBill(seconds);
            AdvanceHeat(seconds);
            AdvanceBreaker(seconds);
        }

        private void AdvanceBreaker(double seconds)
        {
            if (!IsOverloaded || !_space.TryGetDevice(EnergyCatalog.BreakerId, out _))
            {
                _overload = 0;
                return;
            }
            bool isNew = _overload <= 0;
            _overload += seconds;
            if (_overload >= EnergyCatalog.OverloadSeconds)
            {
                _overload = 0;
                _space.SwitchOff(EnergyCatalog.BreakerId);
                Changed?.Invoke(EnergyChange.Tripped);
            }
            else if (isNew) Changed?.Invoke(EnergyChange.Overloaded);
        }

        private void AdvanceHeat(double seconds)
        {
            // Toute l'électricité consommée finit en chaleur, sauf celle du climatiseur, qui la rejette dehors.
            double heat = WattsUsed;
            if (IsRunning(Equipment.AirConditioner)) heat -= EnergyCatalog.Watts(Equipment.AirConditioner) + EnergyCatalog.AirConditionerWatts;
            double degrees = Math.Max(0, heat) * EnergyCatalog.DegreesPerWatt;
            if (_space.TryGetDevice(EnergyCatalog.DoorId, out DeviceState door) && door.IsOn) degrees *= EnergyCatalog.DoorFactor;
            if (IsRunning(Equipment.Fan)) degrees *= EnergyCatalog.FanFactor;
            RoomTemperature = Approach(RoomTemperature, EnergyCatalog.OutsideTemperature + degrees, seconds / EnergyCatalog.RoomSeconds);
            ComputerTemperature = Approach(ComputerTemperature, RoomTemperature + ComputerHeat(), seconds / EnergyCatalog.ComputerSeconds);

            if (_hardware.Computer.IsRunning && ComputerTemperature >= EnergyCatalog.StopTemperature)
            {
                _isSlowed = false;
                _hardware.CutPower();
                Changed?.Invoke(EnergyChange.Overheated);
            }
            else if (!_isSlowed && _hardware.Computer.IsRunning && ComputerTemperature > EnergyCatalog.SlowTemperature)
            {
                _isSlowed = true;
                Changed?.Invoke(EnergyChange.Slowed);
            }
            else if (_isSlowed && ComputerTemperature < EnergyCatalog.SlowTemperature - 2)
            {
                _isSlowed = false;
                Changed?.Invoke(EnergyChange.Recovered);
            }
        }

        /// <summary>Degrés de plus que la pièce : un refroidisseur généreux et une carte sobre gardent le PC au frais.</summary>
        private double ComputerHeat()
        {
            IReadOnlyComputerBuild computer = _hardware.Computer;
            if (!computer.IsRunning) return 0;
            if (!_isTraining()) return 12;
            ProductDefinition processor = computer.Installed(ComponentCategory.Processor).Product, cooler = computer.Installed(ComponentCategory.Cooler).Product;
            return 22 + 25.0 * processor.WattsUsed / cooler.Capacity + 0.015 * (computer.Installed(ComponentCategory.GraphicsCard)?.Product.WattsUsed ?? 0);
        }

        private void AdvanceBill(double seconds)
        {
            _dueCents += WattsUsed * EnergyCatalog.CentsPerWattMinute * seconds / 60;
            _sinceBill += seconds;
            if (_sinceBill < EnergyCatalog.BillSeconds) return;
            _sinceBill -= EnergyCatalog.BillSeconds;
            Money due = Due, paid = due > _wallet.Balance ? _wallet.Balance : due;
            if (!due.IsPositive) return;
            if (paid.IsPositive && _wallet.Debit(paid, TransactionReason.ElectricityBill).IsAccepted) _dueCents -= paid.Cents;
            Changed?.Invoke(_dueCents < 1 ? EnergyChange.Billed : EnergyChange.Unpaid);
        }

        internal EnergySave CreateSave() => new EnergySave
        {
            plan = Plan, fan = Owns(Equipment.Fan), airConditioner = Owns(Equipment.AirConditioner),
            room = RoomTemperature, computer = ComputerTemperature, dueCents = _dueCents, sinceBill = _sinceBill
        };

        internal void Restore(EnergySave save)
        {
            if (save == null) return;
            Plan = Math.Max(0, Math.Min(EnergyCatalog.PlanCount - 1, save.plan));
            if (save.fan) _equipment.Add(Equipment.Fan);
            if (save.airConditioner) _equipment.Add(Equipment.AirConditioner);
            RoomTemperature = Clamp(save.room, EnergyCatalog.OutsideTemperature, EnergyCatalog.StopTemperature);
            ComputerTemperature = Clamp(save.computer, EnergyCatalog.OutsideTemperature, EnergyCatalog.StopTemperature);
            _dueCents = Clamp(save.dueCents, 0, 1e9);
            _sinceBill = Clamp(save.sinceBill, 0, EnergyCatalog.BillSeconds);
        }

        private int Load(bool training) => _hardware.Computer.IsRunning
            ? (int)Math.Round(_hardware.Computer.WattsUsed * (training ? 1 : EnergyCatalog.IdleLoad)) : 0;

        private bool IsRunning(Equipment equipment) =>
            Owns(equipment) && _space.TryGetDevice(EnergyCatalog.DeviceId(equipment), out DeviceState state) && state.IsRunning;

        private CommandResult CanPay(Money price) => price > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        private static double Approach(double value, double target, double time) => target + (value - target) * Math.Exp(-time);
        private static double Clamp(double value, double min, double max) => double.IsNaN(value) ? min : Math.Max(min, Math.Min(max, value));
    }
}
