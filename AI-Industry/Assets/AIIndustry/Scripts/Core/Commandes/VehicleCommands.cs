namespace AIIndustry.Core
{
    /// <summary>Acheter un véhicule. Il arrive sur le parking.</summary>
    public sealed class BuyVehicleCommand : IGameCommand
    {
        public BuyVehicleCommand(string vehicleId) => VehicleId = vehicleId;

        public string VehicleId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Garage.Buy(VehicleId);
    }

    /// <summary>Faire venir l'un de ses véhicules sur le parking.</summary>
    public sealed class CallVehicleCommand : IGameCommand
    {
        public CallVehicleCommand(string vehicleId) => VehicleId = vehicleId;

        public string VehicleId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Garage.Call(VehicleId);
    }

    /// <summary>Ranger le véhicule sorti.</summary>
    public sealed class StoreVehicleCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Garage.Store();
    }

    /// <summary>Améliorer le moteur ou les pneus d'un cran.</summary>
    public sealed class UpgradeVehicleCommand : IGameCommand
    {
        public UpgradeVehicleCommand(string vehicleId, VehiclePart part)
        {
            VehicleId = vehicleId;
            Part = part;
        }

        public string VehicleId { get; }
        public VehiclePart Part { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Garage.Upgrade(VehicleId, Part);
    }

    /// <summary>Poser une peinture, des jantes ou un néon, en l'achetant au besoin.</summary>
    public sealed class CustomizeVehicleCommand : IGameCommand
    {
        public CustomizeVehicleCommand(string vehicleId, string optionId)
        {
            VehicleId = vehicleId;
            OptionId = optionId;
        }

        public string VehicleId { get; }
        public string OptionId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Garage.Customize(VehicleId, OptionId);
    }

    /// <summary>Monter dans un véhicule, le sien ou celui d'un autre. Le siège 0 est celui du conducteur.</summary>
    public sealed class BoardVehicleCommand : IGameCommand
    {
        public BoardVehicleCommand(PlayerId owner, int seat)
        {
            Owner = owner;
            Seat = seat;
        }

        public PlayerId Owner { get; }
        public int Seat { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => session.Rides.Board(sender.Id, Owner, Seat);
    }

    /// <summary>Descendre du véhicule.</summary>
    public sealed class LeaveVehicleCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => session.Rides.Leave(sender.Id);
    }

    /// <summary>Choisir ce qu'un autre joueur peut faire chez soi.</summary>
    public sealed class SetAccessCommand : IGameCommand
    {
        public SetAccessCommand(PlayerId guest, AccessRight rights)
        {
            Guest = guest;
            Rights = rights;
        }

        public PlayerId Guest { get; }
        public AccessRight Rights { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender) =>
            Guest == sender.Id || !session.TryGetPlayer(Guest, out _) ? CommandResult.Rejected(RejectionReason.UnknownPlayer) : sender.Access.Set(Guest, Rights);
    }

    /// <summary>Changer une partie de son personnage, en l'achetant au besoin.</summary>
    public sealed class WearCommand : IGameCommand
    {
        public WearCommand(string itemId) => ItemId = itemId;

        public string ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Avatar.Wear(ItemId);
    }

    /// <summary>Appeler un de ses animaux, en l'adoptant au besoin. Texte vide : aucun ne suit plus le joueur.</summary>
    public sealed class CallPetCommand : IGameCommand
    {
        public CallPetCommand(string petId) => PetId = petId ?? "";
        public string PetId { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Pets.Call(PetId);
    }
}
