namespace AIIndustry.Core
{
    /// <summary>Appeler l'électricien, pour plus de puissance ou une prise de plus.</summary>
    public sealed class CallElectricianCommand : IGameCommand
    {
        /// <param name="storey">Étage de la nouvelle prise : 0 au rez-de-chaussée. Sans effet pour la puissance.</param>
        public CallElectricianCommand(ElectricianJob job, int storey = 0)
        {
            Job = job;
            Storey = storey;
        }

        public ElectricianJob Job { get; }
        public int Storey { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.CallElectrician(Job, Storey);
    }

    /// <summary>Acheter un ventilateur ou un climatiseur, installé aussitôt.</summary>
    public sealed class BuyEquipmentCommand : IGameCommand
    {
        public BuyEquipmentCommand(Equipment equipment) => Equipment = equipment;
        public Equipment Equipment { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Energy.Buy(Equipment);
    }
}
