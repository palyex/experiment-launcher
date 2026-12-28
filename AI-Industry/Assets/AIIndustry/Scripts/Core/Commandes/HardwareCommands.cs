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

    /// <summary>Monter la pièce tenue. Un câble se fixe au PC, et son autre bout reste dans la main.</summary>
    public sealed class InstallHeldCommand : IGameCommand
    {
        public InstallHeldCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.InstallHeld(ComputerId);
    }

    /// <summary>Prendre un câble du PC par le bout, branché ou non. Sans précision, le premier qui n'est pas branché.</summary>
    public sealed class TakeCableEndCommand : IGameCommand
    {
        public TakeCableEndCommand(int computerId, ComponentCategory? cord = null)
        {
            ComputerId = computerId;
            Cord = cord;
        }

        public int ComputerId { get; }
        public ComponentCategory? Cord { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.TakeCableEnd(ComputerId, Cord);
    }

    /// <summary>Brancher le câble tenu par le bout à la prise voulue, ou à la plus proche.</summary>
    public sealed class PlugEndCommand : IGameCommand
    {
        public PlugEndCommand(string socketId = null) => SocketId = socketId;
        public string SocketId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.PlugEnd(SocketId);
    }

    /// <summary>Lâcher le bout du câble. Il reste fixé au PC.</summary>
    public sealed class DropCableEndCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.DropCableEnd();
    }

    /// <summary>Le PC porté est trop loin de cette prise : son câble en sort. Ne nuit qu'à celui qui le demande.</summary>
    public sealed class PullOutCommand : IGameCommand
    {
        public PullOutCommand(ComponentCategory cord) => Cord = cord;
        public ComponentCategory Cord { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.PullOut(Cord);
    }

    /// <summary>Soulever un PC pour le poser ailleurs. Ses câbles le suivent, tant qu'ils sont assez longs.</summary>
    public sealed class LiftComputerCommand : IGameCommand
    {
        public LiftComputerCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.LiftComputer(ComputerId);
    }

    /// <summary>Monter sur le chariot élévateur, ou en descendre.</summary>
    public sealed class RideForkliftCommand : IGameCommand
    {
        public RideForkliftCommand(bool ride) => Ride = ride;
        public bool Ride { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) =>
            PremisesCatalog.Get(sender.Progress.Premises).HasServers ? sender.Hardware.RideForklift(Ride) : CommandResult.Rejected(RejectionReason.NoForklift);
    }

    /// <summary>Soulever un serveur avec les fourches du chariot élévateur.</summary>
    public sealed class LiftServerCommand : IGameCommand
    {
        public LiftServerCommand(int computerId) => ComputerId = computerId;
        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) =>
            sender.Hardware.LiftServer(ComputerId);
    }

    /// <summary>Soulever un appareil, comme le ventilateur, pour le poser ailleurs.</summary>
    public sealed class LiftDeviceCommand : IGameCommand
    {
        public LiftDeviceCommand(string deviceId) => DeviceId = deviceId;
        public string DeviceId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.LiftDevice(DeviceId);
    }

    /// <summary>Démonter une pièce : elle passe dans la main. Un boîtier vide, lui, part au dépôt.</summary>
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
