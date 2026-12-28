namespace AIIndustry.Core
{
    public sealed class HireCommand : IGameCommand
    {
        public HireCommand(string employeeId) => EmployeeId = employeeId;

        public string EmployeeId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Staff.Hire(EmployeeId);
    }

    public sealed class DismissCommand : IGameCommand
    {
        public DismissCommand(string employeeId) => EmployeeId = employeeId;

        public string EmployeeId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Staff.Dismiss(EmployeeId);
    }

    /// <summary>Confier une commande de PC à l'atelier.</summary>
    public sealed class EntrustOrderCommand : IGameCommand
    {
        public EntrustOrderCommand(string customerId) => CustomerId = customerId;

        public string CustomerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Staff.Entrust(CustomerId);
    }

    /// <summary>Laisser l'atelier prendre les commandes tout seul, ou non.</summary>
    public sealed class SetWorkshopAutoCommand : IGameCommand
    {
        public SetWorkshopAutoCommand(bool takesOrders) => TakesOrders = takesOrders;

        public bool TakesOrders { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Staff.SetTakesOrders(TakesOrders);
    }
}
