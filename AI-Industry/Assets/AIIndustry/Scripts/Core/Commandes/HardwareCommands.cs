namespace AIIndustry.Core
{
    // Chaque demande ne porte que sur le matériel de celui qui l'envoie : un joueur ne peut pas
    // désigner celui d'un autre. Les vérifications (argent, niveau, compatibilité) sont dans PlayerHardware.

    /// <summary>Acheter un ou plusieurs produits. Les prix viennent du catalogue de la partie, jamais du joueur.</summary>
    public sealed class OrderCommand : IGameCommand
    {
        public OrderCommand(params string[] productIds) => ProductIds = productIds;
        public string[] ProductIds { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.Order(ProductIds);
    }

    /// <summary>Ramasser tous les cartons livrés.</summary>
    public sealed class PickUpParcelsCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.PickUpParcels();
    }

    /// <summary>Poser et ouvrir les cartons portés.</summary>
    public sealed class UnpackCarriedCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.UnpackCarried();
    }

    /// <summary>Renvoyer un objet rangé et être remboursé.</summary>
    public sealed class ReturnProductCommand : IGameCommand
    {
        public ReturnProductCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ReturnToShop(ItemId);
    }

    /// <summary>Monter une pièce dans la machine de l'établi.</summary>
    public sealed class InstallItemCommand : IGameCommand
    {
        public InstallItemCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.Install(ItemId);
    }

    /// <summary>Démonter une pièce et la ranger.</summary>
    public sealed class RemoveComponentCommand : IGameCommand
    {
        public RemoveComponentCommand(ComponentCategory category) => Category = category;
        public ComponentCategory Category { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.RemoveComponent(Category);
    }

    /// <summary>Brancher le prochain câble de l'alimentation.</summary>
    public sealed class ConnectCableCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ConnectCable();
    }

    /// <summary>Démarrer ou arrêter la machine de l'établi.</summary>
    public sealed class ToggleComputerCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.ToggleComputer();
    }
}
