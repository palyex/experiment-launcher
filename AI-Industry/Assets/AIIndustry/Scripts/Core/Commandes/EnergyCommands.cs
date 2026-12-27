namespace AIIndustry.Core
{
    /// <summary>Appeler l'électricien, pour plus de puissance ou une prise de plus.</summary>
    public sealed class CallElectricianCommand : IGameCommand
    {
        public CallElectricianCommand(ElectricianJob job) => Job = job;
        public ElectricianJob Job { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.CallElectrician(Job);
    }

    /// <summary>Acheter un ventilateur ou un climatiseur, installé aussitôt.</summary>
    public sealed class BuyEquipmentCommand : IGameCommand
    {
        public BuyEquipmentCommand(Equipment equipment) => Equipment = equipment;
        public Equipment Equipment { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.Buy(Equipment);
    }
}
