using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyVehicle
    {
        VehicleDefinition Definition { get; }

        /// <summary>Cran de la pièce, de 0 à VehicleCatalog.MaxUpgrade.</summary>
        int Level(VehiclePart part);
        VehicleOption Current(VehicleSlot slot);
        bool Owns(VehicleOption option);
        float TopSpeed { get; }
        float Acceleration { get; }
        float Grip { get; }
    }

    public interface IReadOnlyPlayerGarage
    {
        IReadOnlyList<IReadOnlyVehicle> Vehicles { get; }

        /// <summary>Véhicule sorti sur le parking ou dans la rue, ou null.</summary>
        IReadOnlyVehicle Out { get; }

        /// <summary>Change chaque fois qu'un véhicule est amené sur le parking.</summary>
        int Calls { get; }
        IReadOnlyVehicle Find(string id);
        CommandResult CanBuy(VehicleDefinition vehicle);
        CommandResult CanUpgrade(IReadOnlyVehicle vehicle, VehiclePart part);
    }

    public sealed class Vehicle : IReadOnlyVehicle
    {
        private readonly int[] _levels = new int[Enum.GetValues(typeof(VehiclePart)).Length];
        private readonly Dictionary<VehicleSlot, VehicleOption> _current = new Dictionary<VehicleSlot, VehicleOption>();
        private readonly HashSet<VehicleOption> _owned = new HashSet<VehicleOption>();

        internal Vehicle(VehicleDefinition definition)
        {
            Definition = definition;
            foreach (string id in new[] { definition.OriginalPaint, VehicleCatalog.OriginalRims, VehicleCatalog.NoGlow }) Fit(VehicleCatalog.FindOption(id));
        }

        public VehicleDefinition Definition { get; }
        public int Level(VehiclePart part) => _levels[(int)part];
        public VehicleOption Current(VehicleSlot slot) => _current[slot];
        public bool Owns(VehicleOption option) => _owned.Contains(option);

        public float TopSpeed => Definition.TopSpeed * (1f + 0.14f * Level(VehiclePart.Engine));
        public float Acceleration => Definition.Acceleration * (1f + 0.18f * Level(VehiclePart.Engine));
        public float Grip => Definition.Grip * (1f + 0.15f * Level(VehiclePart.Tyres));

        internal void Upgrade(VehiclePart part) => _levels[(int)part]++;

        /// <summary>Pose une option, qui reste acquise à ce véhicule.</summary>
        internal void Fit(VehicleOption option)
        {
            _owned.Add(option);
            _current[option.Slot] = option;
        }

        internal VehicleSave CreateSave() => new VehicleSave
        {
            id = Definition.Id, engine = Level(VehiclePart.Engine), tyres = Level(VehiclePart.Tyres), owned = _owned.Select(option => option.Id).ToList(), current = _current.Values.Select(option => option.Id).ToList()
        };

        internal void Restore(VehicleSave save)
        {
            _levels[(int)VehiclePart.Engine] = Math.Max(0, Math.Min(save.engine, VehicleCatalog.MaxUpgrade));
            _levels[(int)VehiclePart.Tyres] = Math.Max(0, Math.Min(save.tyres, VehicleCatalog.MaxUpgrade));
            foreach (string id in save.owned ?? new List<string>())
                if (VehicleCatalog.FindOption(id) is VehicleOption option) _owned.Add(option);
            foreach (string id in save.current ?? new List<string>())
                if (VehicleCatalog.FindOption(id) is VehicleOption option && Owns(option)) _current[option.Slot] = option;
        }
    }

    /// <summary>
    /// Véhicules d'un joueur. Un seul est sorti à la fois. Les règles ne savent pas où il roule :
    /// sa position n'est que visuelle, comme celle des personnages.
    /// </summary>
    public sealed class PlayerGarage : IReadOnlyPlayerGarage
    {
        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly List<Vehicle> _vehicles = new List<Vehicle>();
        private readonly Func<int> _loaded;
        private Vehicle _out;

        /// <param name="loaded">Places prises dans le coffre du véhicule sorti.</param>
        public PlayerGarage(Wallet wallet, PlayerProgress progress, Func<int> loaded = null)
        {
            _loaded = loaded ?? (() => 0);
            _wallet = wallet;
            _progress = progress;
        }

        public event Action Changed;

        public IReadOnlyList<IReadOnlyVehicle> Vehicles => _vehicles;
        public IReadOnlyVehicle Out => _out;
        public int Calls { get; private set; }
        public IReadOnlyVehicle Find(string id) => Own(id);

        private Vehicle Own(string id) => _vehicles.Find(vehicle => vehicle.Definition.Id == id);

        public CommandResult CanBuy(VehicleDefinition vehicle)
        {
            if (vehicle == null) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (Own(vehicle.Id) != null) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (vehicle.RequiredRegion > RegionCatalog.Of(_progress.Premises).Region) return CommandResult.Rejected(RejectionReason.RegionMissing);
            if (vehicle.RequiredLevel > _progress.Level) return CommandResult.Rejected(RejectionReason.LevelTooLow);
            return CanPay(vehicle.Price);
        }

        public CommandResult CanUpgrade(IReadOnlyVehicle vehicle, VehiclePart part)
        {
            if (vehicle == null) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            int next = vehicle.Level(part) + 1;
            return next > VehicleCatalog.MaxUpgrade ? CommandResult.Rejected(RejectionReason.AlreadyOwned) : CanPay(VehicleCatalog.UpgradePrice(vehicle.Definition, next));
        }

        private CommandResult CanPay(Money price) => price > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;

        /// <summary>Achète un véhicule : il est livré aussitôt sur le parking.</summary>
        internal CommandResult Buy(string id)
        {
            VehicleDefinition definition = VehicleCatalog.Find(id);
            CommandResult result = CanBuy(definition);
            if (result.IsAccepted) result = _wallet.Debit(definition.Price, TransactionReason.Vehicle);
            if (!result.IsAccepted) return result;
            _vehicles.Add(new Vehicle(definition));
            if (Call(id).IsAccepted) return result;
            Changed?.Invoke(); // trop petit pour le chargement en cours : il attend au garage
            return result;
        }

        /// <summary>Amène un véhicule sur le parking, à la place de celui qui est sorti.</summary>
        internal CommandResult Call(string id)
        {
            Vehicle vehicle = Own(id);
            if (vehicle == null) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            if (_loaded() > vehicle.Definition.Space) return CommandResult.Rejected(RejectionReason.VehicleLoaded); // sinon le chargement passe de l'un à l'autre
            _out = vehicle;
            Calls++;
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        internal CommandResult Store()
        {
            if (_out == null) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            if (_loaded() > 0) return CommandResult.Rejected(RejectionReason.VehicleLoaded);
            _out = null;
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        internal CommandResult Upgrade(string id, VehiclePart part)
        {
            Vehicle vehicle = Own(id);
            CommandResult result = CanUpgrade(vehicle, part);
            if (result.IsAccepted) result = _wallet.Debit(VehicleCatalog.UpgradePrice(vehicle.Definition, vehicle.Level(part) + 1), TransactionReason.Vehicle);
            if (!result.IsAccepted) return result;
            vehicle.Upgrade(part);
            Changed?.Invoke();
            return result;
        }

        /// <summary>Pose une option, en l'achetant si ce véhicule ne l'a pas encore.</summary>
        internal CommandResult Customize(string id, string optionId)
        {
            Vehicle vehicle = Own(id);
            VehicleOption option = VehicleCatalog.FindOption(optionId);
            if (vehicle == null) return CommandResult.Rejected(RejectionReason.UnknownVehicle);
            if (option == null || option.Slot == VehicleSlot.Rims && vehicle.Definition.IsBoat) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (!vehicle.Owns(option) && option.Price.IsPositive)
            {
                CommandResult result = CanPay(option.Price);
                if (result.IsAccepted) result = _wallet.Debit(option.Price, TransactionReason.Vehicle);
                if (!result.IsAccepted) return result;
            }
            vehicle.Fit(option);
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        internal GarageSave CreateSave() => new GarageSave { vehicles = _vehicles.Select(vehicle => vehicle.CreateSave()).ToList(), current = _out?.Definition.Id ?? "" };

        internal void Restore(GarageSave save)
        {
            foreach (VehicleSave item in save?.vehicles ?? new List<VehicleSave>())
            {
                if (!(VehicleCatalog.Find(item?.id) is VehicleDefinition definition) || Own(definition.Id) != null) continue;
                var vehicle = new Vehicle(definition);
                vehicle.Restore(item);
                _vehicles.Add(vehicle);
            }
            _out = Own(save?.current);
        }
    }
}
