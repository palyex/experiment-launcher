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

    /// <summary>
    /// Poser ce que le joueur tient : un carton, une pièce ou le PC. Un boîtier posé devient un nouveau PC à monter.
    /// Le joueur propose un endroit, la partie vérifie qu'il est bien dans son local.
    /// </summary>
    public sealed class PlaceHeldCommand : IGameCommand
    {
        public PlaceHeldCommand(Placement placement) => Placement = placement;
        public Placement Placement { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.PlaceHeld(Placement);
    }

    /// <summary>Ouvrir un carton posé : la pièce passe dans la main, le carton vide reste là.</summary>
    public sealed class OpenBoxCommand : IGameCommand
    {
        public OpenBoxCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.OpenBox(ItemId);
    }

    /// <summary>Prendre un carton fermé ou une pièce, posés ou rangés dans l'armoire.</summary>
    public sealed class TakeItemCommand : IGameCommand
    {
        public TakeItemCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.Take(ItemId);
    }

    /// <summary>Ranger la pièce tenue dans l'armoire.</summary>
    public sealed class StoreHeldCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.StoreHeld();
    }

    /// <summary>Ramasser un carton vide. On peut en porter plusieurs.</summary>
    public sealed class TakeEmptyBoxCommand : IGameCommand
    {
        public TakeEmptyBoxCommand(int boxId) => BoxId = boxId;
        public int BoxId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.TakeEmptyBox(BoxId);
    }

    /// <summary>Jeter tous les cartons vides portés.</summary>
    public sealed class ThrowBoxesCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ThrowBoxes();
    }

    /// <summary>Renvoyer un objet rangé et être remboursé.</summary>
    public sealed class ReturnProductCommand : IGameCommand
    {
        public ReturnProductCommand(int itemId) => ItemId = itemId;
        public int ItemId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ReturnToShop(ItemId);
    }

    /// <summary>Monter la pièce tenue. Un câble se branche à la prise voulue, ou à la plus proche.</summary>
    public sealed class InstallHeldCommand : IGameCommand
    {
        public InstallHeldCommand(int computerId, string socketId = null)
        {
            ComputerId = computerId;
            SocketId = socketId;
        }

        public int ComputerId { get; }
        public string SocketId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.InstallHeld(ComputerId, SocketId);
    }

    /// <summary>Rebrancher au mur ou à la box les câbles du PC, débranchés en le déplaçant.</summary>
    public sealed class PlugComputerCommand : IGameCommand
    {
        public PlugComputerCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.PlugNextCord(ComputerId);
    }

    /// <summary>Soulever le PC pour le poser ailleurs. Ses câbles se débranchent.</summary>
    public sealed class LiftComputerCommand : IGameCommand
    {
        public LiftComputerCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.LiftComputer(ComputerId);
    }

    /// <summary>Démonter une pièce : elle passe dans la main.</summary>
    public sealed class RemoveComponentCommand : IGameCommand
    {
        public RemoveComponentCommand(int computerId, ComponentCategory category)
        {
            ComputerId = computerId;
            Category = category;
        }

        public int ComputerId { get; }
        public ComponentCategory Category { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.RemoveComponent(ComputerId, Category);
    }

    /// <summary>Brancher le prochain câble de l'alimentation.</summary>
    public sealed class ConnectCableCommand : IGameCommand
    {
        public ConnectCableCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.ConnectCable(ComputerId);
    }

    /// <summary>Démarrer ou arrêter le PC.</summary>
    public sealed class ToggleComputerCommand : IGameCommand
    {
        public ToggleComputerCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.ToggleComputer(ComputerId);
    }
}
