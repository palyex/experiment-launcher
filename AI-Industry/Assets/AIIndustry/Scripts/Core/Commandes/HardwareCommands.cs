namespace AIIndustry.Core
{
    // Chaque demande ne porte que sur le matériel de celui qui l'envoie : un joueur ne peut pas
    // désigner celui d'un autre. Les vérifications (argent, mains, compatibilité) sont dans PlayerHardware.

    /// <summary>Acheter un produit. Le prix vient du catalogue de la partie, jamais du joueur.</summary>
    public sealed class OrderProductCommand : IGameCommand
    {
        public OrderProductCommand(string productId) => ProductId = productId;
        public string ProductId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.Order(ProductId);
    }

    /// <summary>Ouvrir un carton livré et prendre son contenu.</summary>
    public sealed class UnpackParcelCommand : IGameCommand
    {
        public UnpackParcelCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.Unpack(ItemId);
    }

    /// <summary>Ranger l'objet tenu.</summary>
    public sealed class StoreCarriedCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.StoreCarried();
    }

    /// <summary>Reprendre un objet rangé.</summary>
    public sealed class TakeStoredCommand : IGameCommand
    {
        public TakeStoredCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.TakeStored(ItemId);
    }

    /// <summary>Renvoyer un objet rangé et être remboursé.</summary>
    public sealed class ReturnProductCommand : IGameCommand
    {
        public ReturnProductCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ReturnToShop(ItemId);
    }

    /// <summary>Monter l'objet tenu dans la machine.</summary>
    public sealed class InstallCarriedCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.InstallCarried();
    }

    /// <summary>Démonter une pièce et la prendre en main.</summary>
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
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ToggleComputer();
    }
}
