namespace AIIndustry.Core
{
    /// <summary>Passer à la puissance électrique supérieure.</summary>
    public sealed class UpgradePowerCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.Upgrade();
    }

    /// <summary>Acheter un ventilateur ou un climatiseur, installé aussitôt.</summary>
    public sealed class BuyEquipmentCommand : IGameCommand
    {
        public BuyEquipmentCommand(Equipment equipment) => Equipment = equipment;
        public Equipment Equipment { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.Buy(Equipment);
    }
}
