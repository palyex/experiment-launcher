namespace AIIndustry.Core
{
    /// <summary>Partir vers la région suivante : une renaissance.</summary>
    public sealed class ChangeRegionCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.ChangeRegion();
    }

    public sealed class AcceptOrderCommand : IGameCommand
    {
        public AcceptOrderCommand(string customerId) => CustomerId = customerId;

        public string CustomerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Orders.Accept(CustomerId);
    }

    public sealed class AbandonOrderCommand : IGameCommand
    {
        public AbandonOrderCommand(string customerId) => CustomerId = customerId;

        public string CustomerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Orders.Abandon(CustomerId);
    }

    /// <summary>Le véhicule que l'on conduit a pris un choc : ce qu'il transporte s'abîme. Seul son conducteur peut le dire.</summary>
    public sealed class JoltCargoCommand : IGameCommand
    {
        public JoltCargoCommand(PlayerId owner, double strength)
        {
            Owner = owner;
            Strength = strength;
        }

        public PlayerId Owner { get; }

        /// <summary>Force du choc, de 0 à 1.</summary>
        public double Strength { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (session.Rides.At(Owner, 0) != sender.Id || !session.TryGetPlayer(Owner, out PlayerProfile owner)) return CommandResult.Rejected(RejectionReason.NotAllowed);
            owner.Hardware.Jolt(Strength);
            return CommandResult.Accepted;
        }
    }

    /// <summary>Poser chez un client, à sa place, le PC que l'on porte.</summary>
    public sealed class SetUpOrderCommand : IGameCommand
    {
        public SetUpOrderCommand(string customerId) => CustomerId = customerId;

        public string CustomerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Orders.SetUp(CustomerId);
    }

    /// <summary>Brancher un câble sur le PC posé chez un client.</summary>
    public sealed class ConnectOrderCommand : IGameCommand
    {
        public ConnectOrderCommand(string customerId, CustomerCable cable)
        {
            CustomerId = customerId;
            Cable = cable;
        }

        public string CustomerId { get; }
        public CustomerCable Cable { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Orders.Connect(CustomerId, Cable);
    }

    /// <summary>Remettre au client le PC que l'on porte, ou mettre en route celui que l'on vient d'installer chez lui.</summary>
    public sealed class DeliverOrderCommand : IGameCommand
    {
        public DeliverOrderCommand(string customerId) => CustomerId = customerId;

        public string CustomerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Orders.Deliver(CustomerId);
    }

    /// <summary>Mettre dans le coffre de son véhicule ce que l'on porte.</summary>
    public sealed class LoadVehicleCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.LoadVehicle();
    }

    /// <summary>Reprendre dans ses bras un PC chargé.</summary>
    public sealed class UnloadComputerCommand : IGameCommand
    {
        public UnloadComputerCommand(int computerId) => ComputerId = computerId;

        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.UnloadComputer(ComputerId);
    }

    /// <summary>Reprendre un carton ou une pièce dans le coffre.</summary>
    public sealed class UnloadItemCommand : IGameCommand
    {
        public UnloadItemCommand(int itemId) => ItemId = itemId;

        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.UnloadItem(ItemId);
    }
}
