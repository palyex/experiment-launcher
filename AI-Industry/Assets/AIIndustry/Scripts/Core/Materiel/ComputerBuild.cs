using System.Collections.Generic;

namespace AIIndustry.Core
{
    public enum CableKind
    {
        Motherboard = 0,
        Processor,
        GraphicsCard
    }

    public interface IReadOnlyComputerBuild
    {
        bool IsRunning { get; }

        /// <summary>Vrai pour une baie de serveur, faux pour un PC.</summary>
        bool IsServer { get; }

        /// <summary>Vrai pour un mini PC.</summary>
        bool IsMini { get; }

        /// <summary>Vrai pour un PC de série limitée : il ne se démonte pas et ne se vend pas.</summary>
        bool IsSealed { get; }

        /// <summary>Composant monté à cette place, ou null.</summary>
        IReadOnlyHardwareItem Installed(ComponentCategory category);
        bool IsConnected(CableKind cable);

        /// <summary>Prochain câble à brancher, ou null s'il n'y a rien à brancher pour l'instant.</summary>
        CableKind? NextCable { get; }

        /// <summary>Tout ce qui empêche la machine de démarrer, dans l'ordre où le joueur peut le régler.</summary>
        IReadOnlyList<RejectionReason> FindFaults();

        /// <summary>Prise où ce câble (alimentation ou internet) est branché, ou null.</summary>
        string PluggedInto(ComponentCategory cable);

        /// <summary>Premier câble monté mais débranché du mur, ou null.</summary>
        ComponentCategory? NextPlug { get; }

        int WattsUsed { get; }

        /// <summary>Puissance de calcul des pièces montées.</summary>
        int Compute { get; }

        /// <summary>Mémoire utilisable par une IA, en Go : celle de la carte graphique, sinon la moitié de la mémoire vive.</summary>
        int AiMemory { get; }

        /// <summary>Dit si ce produit peut être monté maintenant.</summary>
        CommandResult CanInstall(ProductDefinition product);

        /// <summary>Dit si ce produit va avec les pièces déjà montées, sans tenir compte de l'ordre de montage.</summary>
        RejectionReason CheckFit(ProductDefinition product);
    }

    /// <summary>
    /// Le montage d'un PC : ce qui est monté, ce qui est branché, et les règles de compatibilité.
    /// </summary>
    public sealed class ComputerBuild : IReadOnlyComputerBuild
    {
        /// <summary>Ordre dans lequel les pièces se montent ; se démonte dans l'ordre inverse.</summary>
        public static readonly IReadOnlyList<ComponentCategory> BuildOrder = new[]
        {
            ComponentCategory.Case, ComponentCategory.PowerSupply, ComponentCategory.Motherboard, ComponentCategory.Processor,
            ComponentCategory.Memory, ComponentCategory.Storage, ComponentCategory.Cooler, ComponentCategory.GraphicsCard, ComponentCategory.Cables,
            ComponentCategory.PowerCord, ComponentCategory.NetworkCable, ComponentCategory.Charm
        };

        public static readonly IReadOnlyList<CableKind> AllCables = new[] { CableKind.Motherboard, CableKind.Processor, CableKind.GraphicsCard };

        private readonly Dictionary<ComponentCategory, HardwareItem> _parts = new Dictionary<ComponentCategory, HardwareItem>();
        private readonly HashSet<CableKind> _cables = new HashSet<CableKind>();

        private readonly Dictionary<ComponentCategory, string> _plugs = new Dictionary<ComponentCategory, string>();

        public bool IsRunning { get; private set; }
        public bool IsSealed => Part(ComponentCategory.Case)?.Product.Edition != null;
        public bool IsMini => Part(ComponentCategory.Case)?.Product.IsMini ?? false;
        public bool IsServer => Part(ComponentCategory.Case)?.Product.IsServer ?? false;

        public static bool IsCord(ComponentCategory category) => category == ComponentCategory.PowerCord || category == ComponentCategory.NetworkCable;

        /// <summary>Ce qui va sur toutes les machines et ne joue ni sur sa puissance, ni sur la compatibilité des pièces.</summary>
        private static bool FitsAll(ComponentCategory category) => category == ComponentCategory.Cables || category == ComponentCategory.Charm || IsCord(category);

        /// <summary>Ce qui reste au joueur quand son PC part : ses câbles muraux et son charm.</summary>
        public static bool StaysWithOwner(ComponentCategory category) => category == ComponentCategory.Charm || IsCord(category);

        public string PluggedInto(ComponentCategory cable) => _plugs.TryGetValue(cable, out string socket) ? socket : null;

        public ComponentCategory? NextPlug
        {
            get
            {
                foreach (ComponentCategory cord in new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable })
                    if (Has(cord) && !_plugs.ContainsKey(cord)) return cord;
                return null;
            }
        }

        public IReadOnlyHardwareItem Installed(ComponentCategory category) => Part(category);

        public bool IsConnected(CableKind cable) => _cables.Contains(cable);

        public CableKind? NextCable
        {
            get
            {
                if (!Has(ComponentCategory.PowerSupply)) return null;
                foreach (CableKind cable in AllCables)
                    if (IsNeeded(cable) && !_cables.Contains(cable)) return cable;
                return null;
            }
        }

        public int WattsUsed
        {
            get
            {
                int watts = ProductCatalog.BaseWatts;
                foreach (HardwareItem part in _parts.Values) watts += part.Product.WattsUsed;
                return watts;
            }
        }

        public int Compute
        {
            get
            {
                int compute = 0;
                foreach (HardwareItem part in _parts.Values) compute += part.Product.Compute;
                return compute;
            }
        }

        public int AiMemory => AiMemoryOf(Part(ComponentCategory.GraphicsCard)?.Product, Part(ComponentCategory.Memory)?.Product);
        internal static int AiMemoryOf(ProductDefinition graphics, ProductDefinition memory) => System.Math.Max(graphics?.Gigabytes ?? 0, (memory?.Gigabytes ?? 0) / 2);

        public CommandResult CanInstall(ProductDefinition product)
        {
            if (product.Category == ComponentCategory.PowerStrip) return Rejected(RejectionReason.StripIsNotAPart);
            if (product.Category == ComponentCategory.Charm) // il s'accroche dehors : le PC peut rester allumé
                return Rejected(Has(ComponentCategory.Charm) ? RejectionReason.SlotTaken : !Has(ComponentCategory.Case) ? RejectionReason.MissingCase : IsServer ? RejectionReason.WrongMachineKind : RejectionReason.None);
            if (IsRunning) return Rejected(RejectionReason.ComputerRunning);
            if (Has(product.Category)) return Rejected(RejectionReason.SlotTaken);
            if (product.Category != ComponentCategory.Case && !Has(ComponentCategory.Case)) return Rejected(RejectionReason.MissingCase);

            switch (product.Category)
            {
                case ComponentCategory.Processor:
                case ComponentCategory.Memory:
                case ComponentCategory.Storage:
                case ComponentCategory.GraphicsCard:
                case ComponentCategory.NetworkCable:
                    if (!Has(ComponentCategory.Motherboard)) return Rejected(RejectionReason.MissingMotherboard);
                    break;
                case ComponentCategory.Cables:
                case ComponentCategory.PowerCord:
                    if (!Has(ComponentCategory.PowerSupply)) return Rejected(RejectionReason.MissingPowerSupply);
                    break;
                case ComponentCategory.Cooler:
                    if (!Has(ComponentCategory.Processor)) return Rejected(RejectionReason.MissingProcessor);
                    break;
            }
            return Rejected(CheckFit(product)); // « None » vaut accepté
        }

        public RejectionReason CheckFit(ProductDefinition product)
        {
            if (product.Category == ComponentCategory.PowerStrip) return RejectionReason.None;
            ProductDefinition Other(ComponentCategory category) => product.Category == category ? product : Part(category)?.Product;
            ProductDefinition box = Other(ComponentCategory.Case), board = Other(ComponentCategory.Motherboard);
            ProductDefinition card = Other(ComponentCategory.GraphicsCard);
            if (!FitsAll(product.Category))
                foreach (HardwareItem part in _parts.Values)
                    if (part.Product.Category != product.Category && !FitsAll(part.Product.Category) && (part.Product.IsServer != product.IsServer || part.Product.IsMini != product.IsMini)) return RejectionReason.WrongMachineKind;
            bool Changes(params ComponentCategory[] categories) => System.Array.IndexOf(categories, product.Category) >= 0;

            if (Changes(ComponentCategory.Case, ComponentCategory.Motherboard) && box != null && board != null && board.Format > box.Format)
                return RejectionReason.MotherboardTooLarge;
            if (Changes(ComponentCategory.Processor, ComponentCategory.Motherboard) && board != null
                && Other(ComponentCategory.Processor) is ProductDefinition processor && processor.Socket != board.Socket)
                return RejectionReason.WrongSocket;
            if (Changes(ComponentCategory.Memory, ComponentCategory.Motherboard) && board != null
                && Other(ComponentCategory.Memory) is ProductDefinition memory && memory.MemoryType != board.MemoryType)
                return RejectionReason.WrongMemory;
            if (Changes(ComponentCategory.Case, ComponentCategory.GraphicsCard) && box != null && card != null && card.LengthMm > box.LengthMm)
                return RejectionReason.CardTooLong;
            return RejectionReason.None;
        }

        public IReadOnlyList<RejectionReason> FindFaults()
        {
            var faults = new List<RejectionReason>();
            void Need(ComponentCategory category, RejectionReason reason)
            {
                if (!Has(category)) faults.Add(reason);
            }

            Need(ComponentCategory.Case, RejectionReason.MissingCase);
            Need(ComponentCategory.Motherboard, RejectionReason.MissingMotherboard);
            Need(ComponentCategory.Processor, RejectionReason.MissingProcessor);
            Need(ComponentCategory.Cooler, RejectionReason.MissingCooler);
            Need(ComponentCategory.Memory, RejectionReason.MissingMemory);
            Need(ComponentCategory.Storage, RejectionReason.MissingStorage);
            Need(ComponentCategory.PowerSupply, RejectionReason.MissingPowerSupply);

            ProductDefinition processor = Part(ComponentCategory.Processor)?.Product;
            if (processor != null)
            {
                if (!processor.HasGraphics && !Has(ComponentCategory.GraphicsCard)) faults.Add(RejectionReason.NoDisplay);
                if (Has(ComponentCategory.Cooler) && Part(ComponentCategory.Cooler).Product.Capacity < processor.WattsUsed) faults.Add(RejectionReason.CoolerTooWeak);
            }
            if (Has(ComponentCategory.PowerSupply) && Part(ComponentCategory.PowerSupply).Product.Capacity < WattsUsed) faults.Add(RejectionReason.PowerSupplyTooWeak);
            if (NextCable != null) faults.Add(RejectionReason.CableMissing);
            Need(ComponentCategory.PowerCord, RejectionReason.MissingPowerCord);
            Need(ComponentCategory.NetworkCable, RejectionReason.MissingNetworkCable);
            if (NextPlug != null) faults.Add(RejectionReason.CordUnplugged);
            return faults;
        }

        internal CommandResult Install(HardwareItem item)
        {
            CommandResult result = CanInstall(item.Product);
            if (!result.IsAccepted) return result;
            _parts.Add(item.Product.Category, item);
            item.Place = ItemPlace.Installed;
            return result;
        }

        /// <summary>Retire une pièce, sauf si une autre est montée dessus. Les câbles qui y tenaient se débranchent.</summary>
        internal CommandResult Remove(ComponentCategory category, out HardwareItem item)
        {
            item = Part(category);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            bool isOwnCharm = category == ComponentCategory.Charm && item.Product.Edition == null;
            if (IsSealed && !isOwnCharm) return Rejected(RejectionReason.SealedEdition);
            if (IsRunning && !isOwnCharm) return Rejected(RejectionReason.ComputerRunning);

            bool blocked = category == ComponentCategory.Case && _parts.Count > 1
                || category == ComponentCategory.Processor && Has(ComponentCategory.Cooler)
                || category == ComponentCategory.Motherboard && (Has(ComponentCategory.Processor) || Has(ComponentCategory.Memory) || Has(ComponentCategory.Storage) || Has(ComponentCategory.GraphicsCard) || Has(ComponentCategory.NetworkCable))
                || category == ComponentCategory.PowerSupply && Has(ComponentCategory.PowerCord);
            if (blocked) return Rejected(RejectionReason.BlockedByAnotherPart);

            _parts.Remove(category);
            _plugs.Remove(category);
            if (!Has(ComponentCategory.PowerSupply)) _cables.Clear();
            _cables.RemoveWhere(cable => !IsNeeded(cable));
            return CommandResult.Accepted;
        }

        internal CommandResult ConnectNextCable()
        {
            if (IsRunning) return Rejected(RejectionReason.ComputerRunning);
            CableKind? next = NextCable;
            if (next == null) return Rejected(RejectionReason.NothingToConnect);
            _cables.Add(next.Value);
            return CommandResult.Accepted;
        }

        internal void Plug(ComponentCategory cord, string socketId) => _plugs[cord] = socketId;

        internal void Unplug(ComponentCategory cord) => _plugs.Remove(cord);

        internal void UnplugAll() => _plugs.Clear();

        internal CommandResult Toggle()
        {
            if (!IsRunning)
            {
                IReadOnlyList<RejectionReason> faults = FindFaults();
                if (faults.Count > 0) return Rejected(faults[0]);
            }
            IsRunning = !IsRunning;
            return CommandResult.Accepted;
        }

        private bool IsNeeded(CableKind cable) => cable == CableKind.GraphicsCard
            ? Has(ComponentCategory.GraphicsCard)
            : Has(ComponentCategory.Motherboard);

        private bool Has(ComponentCategory category) => _parts.ContainsKey(category);
        internal HardwareItem Part(ComponentCategory category) => _parts.TryGetValue(category, out HardwareItem item) ? item : null;
        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
