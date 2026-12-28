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

    /// <summary>Ranger dans son véhicule le PC que l'on porte.</summary>
    public sealed class LoadComputerCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.LoadComputer();
    }

    /// <summary>Reprendre dans ses bras un PC chargé.</summary>
    public sealed class UnloadComputerCommand : IGameCommand
    {
        public UnloadComputerCommand(int computerId) => ComputerId = computerId;

        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.UnloadComputer(ComputerId);
    }
}
