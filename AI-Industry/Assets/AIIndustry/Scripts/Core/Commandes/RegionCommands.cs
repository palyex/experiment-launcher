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

    /// <summary>Remettre au client le PC que l'on porte.</summary>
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
