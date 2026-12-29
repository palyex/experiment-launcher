using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Ce qui vient de se passer avec le matériel d'un joueur.</summary>
    public enum HardwareChange
    {
        Ordered = 0,
        Delivered,
        /// <summary>Cartons ramassés.</summary>
        PickedUp,
        /// <summary>Carton ouvert : la pièce est dans la main.</summary>
        Unpacked,
        Returned,
        Installed,
        Removed,
        CableConnected,
        Started,
        Stopped,
        /// <summary>Carton, pièce ou carton vide posé dans le local.</summary>
        Placed,
        /// <summary>Pièce prise en main.</summary>
        Taken,
        Stored,
        EmptyBoxTaken,
        BoxesThrown,
        ComputerLifted,
        ComputerPlaced,
        /// <summary>Câble du PC branché au mur ou à la box.</summary>
        Plugged,
        /// <summary>Tout le matériel vient d'arriver dans un nouveau local.</summary>
        Moved,
        /// <summary>Bout d'un câble du PC pris en main.</summary>
        CableTaken,
        CableDropped,
        /// <summary>Câble arraché de sa prise : le PC est parti trop loin.</summary>
        Unplugged,
        /// <summary>Ventilateur soulevé, puis posé ailleurs.</summary>
        DeviceLifted,
        DevicePlaced,
        /// <summary>Une baie vient d'arriver sur le quai.</summary>
        ServerDelivered,
        /// <summary>Le joueur monte sur le chariot élévateur ou en descend.</summary>
        Forklift,
        /// <summary>PC, cartons ou pièce mis dans le coffre du véhicule, puis repris. Sans objet s'il s'agit d'un PC.</summary>
        Loaded,
        Unloaded,
        /// <summary>PC remis à un client.</summary>
        ComputerSold,
        /// <summary>Nouvel affichage sur l'écran d'un watercooling. Sans objet.</summary>
        ScreenChanged,
        /// <summary>Multiprise posée et branchée au mur.</summary>
        StripPlugged,
        /// <summary>Multiprise posée trop loin d'une prise murale libre.</summary>
        StripUnplugged,
        /// <summary>Un PC de série limitée vient d'arriver.</summary>
        EditionDelivered,
        /// <summary>Un ami qui aidait est parti : ce qu'il tenait a été rangé.</summary>
        HelperGone,
        /// <summary>Un choc a abîmé les PC du coffre.</summary>
        Jolted,
        /// <summary>PC posé chez un client, prêt à être branché.</summary>
        LeftAtCustomer
    }

    /// <summary>Ce que le joueur tient : une seule sorte de chose à la fois.</summary>
    public enum HandsContent
    {
        Empty = 0,
        /// <summary>Un ou plusieurs cartons fermés.</summary>
        Parcels,
        /// <summary>Une pièce déballée.</summary>
        Part,
        /// <summary>Un ou plusieurs cartons vides.</summary>
        EmptyBoxes,
        /// <summary>Le PC entier, que l'on déplace.</summary>
        Computer,
        /// <summary>Le bout d'un câble déjà fixé au PC, à brancher au mur ou à la box.</summary>
        CableEnd,
        /// <summary>Un appareil que l'on déplace, comme le ventilateur.</summary>
        Device
    }

    public interface IReadOnlyPlayerHardware
    {
        IReadOnlyList<IReadOnlyHardwareItem> Items { get; }

        /// <summary>Nombre de cartons dans les bras.</summary>
        int CarriedCount { get; }

        HandsContent Hands { get; }

        /// <summary>Pièce déballée tenue en main, ou null.</summary>
        IReadOnlyHardwareItem Held { get; }
        IReadOnlyList<IReadOnlyEmptyBox> EmptyBoxes { get; }

        /// <summary>PC dont le joueur tient un câble par le bout, ou null.</summary>
        IReadOnlyComputer EndComputer { get; }

        /// <summary>Câble tenu par le bout. Sans intérêt si EndComputer est null.</summary>
        ComponentCategory EndCord { get; }

        /// <summary>Appareil porté, ou null.</summary>
        string CarriedDevice { get; }

        /// <summary>PC porté, ou null.</summary>
        IReadOnlyComputer CarriedMachine { get; }
        IReadOnlyList<IReadOnlyHardwareItem> CarriedParcels { get; }
        IReadOnlyList<IReadOnlyEmptyBox> CarriedBoxes { get; }

        /// <summary>Le même matériel, vu par un joueur qui aide : ce qui est « tenu » l'est par lui.</summary>
        IReadOnlyPlayerHardware HandsOf(PlayerId helper);

        /// <summary>Vrai si quelqu'un tient ce câble par le bout. « holder » : cet aidant, ou null pour le propriétaire.</summary>
        bool IsEndHeld(IReadOnlyComputer computer, ComponentCategory cord, out PlayerId? holder);

        /// <summary>Vrai si quelqu'un porte cet appareil.</summary>
        bool IsDeviceHeld(string deviceId, out PlayerId? holder);

        /// <summary>Où le joueur a posé cet appareil. Faux s'il est encore à sa place d'origine.</summary>
        bool TryGetDevicePlacement(string deviceId, out Placement placement);

        /// <summary>Les PC du joueur, du plus ancien au plus récent. Un boîtier posé suffit pour en commencer un.</summary>
        IReadOnlyList<IReadOnlyComputer> Computers { get; }

        /// <summary>PC en cours de montage, sinon le dernier posé, ou null s'il n'y en a aucun.</summary>
        IReadOnlyComputer Current { get; }

        /// <summary>PC (ou serveur) en cours de montage auquel comparer une pièce, ou null.</summary>
        IReadOnlyComputer CurrentFor(bool isServer);

        /// <summary>Vrai si le joueur conduit son chariot élévateur.</summary>
        bool IsOnForklift { get; }

        /// <summary>Baies commandées qui ne sont pas encore sur le quai.</summary>
        int ServersComing { get; }

        /// <summary>Nombre de PC que ce local peut accueillir, une fois toutes ses prises installées.</summary>
        int MaxComputers { get; }

        /// <summary>Vrai dès qu'une machine a démarré une fois.</summary>
        bool HasBuiltComputer { get; }

        /// <summary>Places prises dans le coffre du véhicule.</summary>
        int LoadedSpace { get; }

        IReadOnlyComputer FindComputer(int computerId);

        /// <summary>Vrai si la prise est installée et qu'aucun PC ne l'occupe. Une box internet accepte tous les PC.</summary>
        bool IsFree(SocketDefinition socket);

        /// <summary>Prise libre la plus proche que ce câble peut atteindre depuis ce PC, ou null.</summary>
        /// <summary>Prises du local, puis celles des multiprises posées.</summary>
        IEnumerable<SocketDefinition> Sockets { get; }
        SocketDefinition FindSocket(string socketId);

        /// <summary>Prise murale où cette multiprise se brancherait, posée ici. Null si aucune n'est libre à portée.</summary>
        SocketDefinition WallSocketFor(ProductDefinition strip, Placement at);
        SocketDefinition SocketFor(IReadOnlyComputer computer, ProductDefinition cord, string wanted = null);
    }

    /// <summary>
    /// Tout le matériel d'un joueur : commandes, cartons, pièces en main, posées ou rangées, et ses PC.
    /// </summary>
    public sealed class PlayerHardware : IReadOnlyPlayerHardware
    {
        public const int ParcelSlots = 12;
        public const int StorageSlots = 40;
        public const double DeliverySeconds = 8;

        /// <summary>Une place du quai est prise si une machine est plus près que cela, en mètres.</summary>
        private const double DockGap = 0.85;
        private const int SaveFormat = 2, MaxRestoredBoxes = 60;
        private static readonly ComponentCategory[] Cords = { ComponentCategory.PowerCord, ComponentCategory.NetworkCable };
        private static readonly Placement FormerBench = new Placement(1.3, 0, 1.35, 0);

        private readonly Wallet _wallet;
        private readonly List<HardwareItem> _items = new List<HardwareItem>();
        private readonly List<Computer> _computers = new List<Computer>();
        private readonly List<EmptyBox> _emptyBoxes = new List<EmptyBox>();
        private readonly Dictionary<string, Placement> _devicePlacements = new Dictionary<string, Placement>();
        private readonly Func<int, bool> _isAdded;
        private readonly Func<Money, Money> _localPrice;
        /// <summary>Ce qu'une paire de mains tient et qui n'est écrit ni sur une pièce, ni sur un PC.</summary>
        private sealed class HandState
        {
            public Computer EndComputer;
            public ComponentCategory EndCord;
            public string Device;
        }

        private readonly HandState _ownHands = new HandState();
        private readonly Dictionary<PlayerId, HandState> _helpers = new Dictionary<PlayerId, HandState>();
        private HandState _hands;
        private PlayerId? _worker;
        private SpaceLayout _layout;
        private int _nextId = 1;
        private int _nextComputerId = 1;

        private readonly Func<ProductDefinition, RejectionReason> _checkUnlocked;

        /// <param name="checkUnlocked">Dit si le joueur a le niveau et le local demandés par un produit.</param>
        /// <param name="isAdded">Vrai si l'électricien a posé la prise de ce rang.</param>
        /// <param name="localPrice">Prix dans la région du joueur.</param>
        public PlayerHardware(Wallet wallet, Func<ProductDefinition, RejectionReason> checkUnlocked, SpaceLayout layout, Func<int, bool> isAdded, Func<Money, Money> localPrice = null)
        {
            _hands = _ownHands;
            _localPrice = localPrice ?? (price => price);
            _layout = layout;
            _isAdded = isAdded;
            _wallet = wallet;
            _checkUnlocked = checkUnlocked;
        }

        /// <summary>Second paramètre : l'objet concerné, ou null s'il y en a plusieurs ou aucun.</summary>
        public event Action<HardwareChange, IReadOnlyHardwareItem> Changed;

        public IReadOnlyList<IReadOnlyHardwareItem> Items => _items;
        public int CarriedCount => _items.Count(IsInArms);
        public IReadOnlyHardwareItem Held => HeldItem;
        public IReadOnlyList<IReadOnlyEmptyBox> EmptyBoxes => _emptyBoxes;
        public IReadOnlyList<IReadOnlyComputer> Computers => _computers;
        public IReadOnlyComputer Current => _computers.LastOrDefault(computer => !computer.Build.IsRunning && computer.Build.FindFaults().Count > 0) ?? _computers.LastOrDefault();
        public IReadOnlyComputer CurrentFor(bool isServer) => _computers.LastOrDefault(computer => computer.Build.IsServer == isServer && !computer.Build.IsRunning && computer.Build.FindFaults().Count > 0)
            ?? _computers.LastOrDefault(computer => computer.Build.IsServer == isServer);
        public bool IsOnForklift { get; private set; }
        public int ServersComing => _items.Count(item => IsRack(item.Product) && item.Place == ItemPlace.InTransit);
        public int MaxComputers => Math.Max(1, _layout.Sockets.Count(socket => socket.Kind == SocketKind.Power) + Strips.Where(strip => strip.WallSocket != null).Sum(strip => strip.Product.Outlets - 1));
        internal IReadOnlyList<Computer> All => _computers;
        private int PlacedCount => _computers.Count(computer => !computer.IsAway);
        public int LoadedSpace => _computers.Where(computer => computer.IsLoaded).Sum(SpaceOf) + _items.Count(IsLoaded);
        private static int SpaceOf(Computer computer) => computer.Build.Installed(ComponentCategory.Case)?.Product.TrunkSpace ?? VehicleCatalog.BoxesPerComputer;
        private static bool IsLoaded(HardwareItem item) => item.Place == ItemPlace.LoadedBox || item.Place == ItemPlace.LoadedPart;
        private Computer CarriedComputer => _computers.Find(computer => computer.IsCarried && computer.Holder == _worker);

        public IReadOnlyComputer EndComputer => _endComputer;
        public ComponentCategory EndCord { get => _hands.EndCord; private set => _hands.EndCord = value; }
        public string CarriedDevice { get => _hands.Device; private set => _hands.Device = value; }
        public IReadOnlyComputer CarriedMachine => CarriedComputer;
        public IReadOnlyList<IReadOnlyHardwareItem> CarriedParcels => _items.Where(IsInArms).ToArray();
        public IReadOnlyList<IReadOnlyEmptyBox> CarriedBoxes => _emptyBoxes.Where(IsInArms).ToArray();
        private Computer _endComputer { get => _hands.EndComputer; set => _hands.EndComputer = value; }
        private bool IsInArms(HardwareItem item) => item.Place == ItemPlace.Carried && item.Holder == _worker;
        private bool IsInArms(EmptyBox box) => box.IsCarried && box.Holder == _worker;
        private IEnumerable<(PlayerId? Holder, HandState State)> AllHands => new[] { ((PlayerId?)null, _ownHands) }.Concat(_helpers.Select(entry => ((PlayerId?)entry.Key, entry.Value)));

        // ---------- Plusieurs paires de mains ----------

        /// <summary>Celui qui agit en ce moment, si ce n'est pas le propriétaire.</summary>
        internal PlayerId? Worker => _worker;
        internal IReadOnlyList<PlayerId> Helpers => _helpers.Keys.ToArray();

        /// <summary>Exécute une action avec les mains d'un joueur qui aide. Le reste, argent compris, est celui du propriétaire.</summary>
        internal T As<T>(PlayerId? worker, Func<T> action)
        {
            (PlayerId? formerWorker, HandState formerHands) = (_worker, _hands);
            _worker = worker;
            _hands = _ownHands;
            if (worker is PlayerId helper && !_helpers.TryGetValue(helper, out _hands)) _helpers[helper] = _hands = new HandState();
            try
            {
                return action();
            }
            finally
            {
                (_worker, _hands) = (formerWorker, formerHands);
            }
        }

        public IReadOnlyPlayerHardware HandsOf(PlayerId helper) => new HelperHands(this, helper);

        public bool IsEndHeld(IReadOnlyComputer computer, ComponentCategory cord, out PlayerId? holder)
        {
            foreach ((PlayerId? who, HandState state) in AllHands)
                if (state.EndComputer != null && state.EndComputer == computer && state.EndCord == cord)
                {
                    holder = who;
                    return true;
                }
            holder = null;
            return false;
        }

        public bool IsDeviceHeld(string deviceId, out PlayerId? holder)
        {
            foreach ((PlayerId? who, HandState state) in AllHands)
                if (state.Device == deviceId)
                {
                    holder = who;
                    return true;
                }
            holder = null;
            return false;
        }

        /// <summary>Vrai si quelqu'un d'autre tient un câble de ce PC : on ne le lui arrache pas.</summary>
        private bool IsHeldByAnother(Computer computer, ComponentCategory? cord = null) =>
            AllHands.Any(entry => entry.State != _hands && entry.State.EndComputer == computer && (cord == null || entry.State.EndCord == cord));

        /// <summary>L'aidant s'en va ou n'a plus le droit d'être là : ce qu'il tenait retourne à sa place ou dans l'armoire.</summary>
        internal void Release(PlayerId helper)
        {
            if (!_helpers.ContainsKey(helper)) return;
            bool wasBusy = As(helper, () => Hands != HandsContent.Empty);
            foreach (HardwareItem item in _items.Where(item => (item.Place == ItemPlace.Held || item.Place == ItemPlace.Carried) && item.Holder == helper)) item.Place = ItemPlace.Stored;
            foreach (EmptyBox box in _emptyBoxes.Where(box => box.IsCarried && box.Holder == helper)) box.IsCarried = false;
            foreach (Computer computer in _computers.Where(computer => computer.IsCarried && computer.Holder == helper))
            {
                computer.IsCarried = false;
                computer.Holder = null;
            }
            _helpers.Remove(helper);
            if (!wasBusy) return;
            As(helper, () => Done(HardwareChange.HelperGone, null)); // annoncé en son nom, les mains déjà vides
            _helpers.Remove(helper);
        }

        /// <summary>Un ami vu par ses mains : tout est celui du propriétaire, sauf ce qui est tenu.</summary>
        private sealed class HelperHands : IReadOnlyPlayerHardware
        {
            private readonly PlayerHardware _of;
            private readonly PlayerId _helper;

            public HelperHands(PlayerHardware of, PlayerId helper)
            {
                _of = of;
                _helper = helper;
            }

            // Regarder ne crée pas de mains : celles d'un ami qui n'a rien touché sont vides.
            private T See<T>(Func<T> look, T nothing) => _of._helpers.ContainsKey(_helper) ? _of.As(_helper, look) : nothing;

            public int CarriedCount => See(() => _of.CarriedCount, 0);
            public HandsContent Hands => See(() => _of.Hands, HandsContent.Empty);
            public IReadOnlyHardwareItem Held => See(() => _of.Held, null);
            public IReadOnlyComputer EndComputer => See(() => _of.EndComputer, null);
            public ComponentCategory EndCord => See(() => _of.EndCord, default);
            public string CarriedDevice => See(() => _of.CarriedDevice, null);
            public IReadOnlyComputer CarriedMachine => See(() => _of.CarriedMachine, null);
            public IReadOnlyList<IReadOnlyHardwareItem> CarriedParcels => See(() => _of.CarriedParcels, Array.Empty<IReadOnlyHardwareItem>());
            public IReadOnlyList<IReadOnlyEmptyBox> CarriedBoxes => See(() => _of.CarriedBoxes, Array.Empty<IReadOnlyEmptyBox>());
            public bool IsOnForklift => false;

            public IReadOnlyList<IReadOnlyHardwareItem> Items => _of.Items;
            public IReadOnlyList<IReadOnlyEmptyBox> EmptyBoxes => _of.EmptyBoxes;
            public IReadOnlyList<IReadOnlyComputer> Computers => _of.Computers;
            public IReadOnlyComputer Current => _of.Current;
            public IReadOnlyComputer CurrentFor(bool isServer) => _of.CurrentFor(isServer);
            public int ServersComing => _of.ServersComing;
            public int MaxComputers => _of.MaxComputers;
            public bool HasBuiltComputer => _of.HasBuiltComputer;
            public int LoadedSpace => _of.LoadedSpace;
            public IReadOnlyComputer FindComputer(int computerId) => _of.FindComputer(computerId);
            public bool IsFree(SocketDefinition socket) => _of.IsFree(socket);
            public IEnumerable<SocketDefinition> Sockets => _of.Sockets;
            public SocketDefinition FindSocket(string socketId) => _of.FindSocket(socketId);
            public SocketDefinition WallSocketFor(ProductDefinition strip, Placement at) => _of.WallSocketFor(strip, at);
            public SocketDefinition SocketFor(IReadOnlyComputer computer, ProductDefinition cord, string wanted = null) => _of.SocketFor(computer, cord, wanted);
            public bool TryGetDevicePlacement(string deviceId, out Placement placement) => _of.TryGetDevicePlacement(deviceId, out placement);
            public IReadOnlyPlayerHardware HandsOf(PlayerId helper) => _of.HandsOf(helper);
            public bool IsEndHeld(IReadOnlyComputer computer, ComponentCategory cord, out PlayerId? holder) => _of.IsEndHeld(computer, cord, out holder);
            public bool IsDeviceHeld(string deviceId, out PlayerId? holder) => _of.IsDeviceHeld(deviceId, out holder);
        }
        public bool TryGetDevicePlacement(string deviceId, out Placement placement) => _devicePlacements.TryGetValue(deviceId, out placement);

        public HandsContent Hands => _endComputer != null ? HandsContent.CableEnd
            : CarriedDevice != null ? HandsContent.Device
            : CarriedComputer != null ? HandsContent.Computer
            : HeldItem != null ? HandsContent.Part
            : CarriedCount > 0 ? HandsContent.Parcels
            : _emptyBoxes.Exists(IsInArms) ? HandsContent.EmptyBoxes : HandsContent.Empty;

        public bool HasBuiltComputer { get; private set; }

        public IReadOnlyComputer FindComputer(int computerId) => Get(computerId);

        public bool IsFree(SocketDefinition socket) => SpaceLayout.IsInstalled(socket, _isAdded)
            && (socket.Kind == SocketKind.Network || UsedOutlets(socket.Id) < socket.Outlets && (FindStrip(socket.Id) is not HardwareItem strip || strip.WallSocket != null));

        // ---------- Multiprises ----------

        private const string StripPrefix = "multiprise-posee-";
        private const double StripHeight = 0.05;

        private IEnumerable<HardwareItem> Strips => _items.Where(item => item.StripId != null);
        private HardwareItem FindStrip(string socketId) => _items.Find(item => item.StripId != null && item.StripId == socketId);
        private int UsedOutlets(string socketId) => _computers.Count(computer => computer.Build.PluggedInto(ComponentCategory.PowerCord) == socketId) + Strips.Count(strip => strip.WallSocket == socketId);

        public IEnumerable<SocketDefinition> Sockets => _layout.Sockets.Concat(Strips.Select(strip =>
            new SocketDefinition(strip.StripId, SocketKind.Power, strip.Placement.X, strip.Placement.Y + StripHeight, strip.Placement.Z, 0, strip.Product.Outlets)));

        public SocketDefinition FindSocket(string socketId) => Sockets.FirstOrDefault(socket => socket.Id == socketId);

        // Seulement les prises du mur : on ne branche jamais une multiprise sur une autre.
        public SocketDefinition WallSocketFor(ProductDefinition strip, Placement at) => _layout.Reach(SocketKind.Power, at, strip.LengthMm, IsFree);

        private CommandResult PlaceStrip(HardwareItem strip, Placement placement)
        {
            strip.Place = ItemPlace.Loose;
            strip.Placement = placement;
            strip.WallSocket = WallSocketFor(strip.Product, placement)?.Id;
            strip.StripId = StripPrefix + FreeStripNumber();
            return Done(strip.WallSocket != null ? HardwareChange.StripPlugged : HardwareChange.StripUnplugged, strip);
        }

        private int FreeStripNumber()
        {
            int number = 1;
            while (FindStrip(StripPrefix + number) != null) number++;
            return number;
        }

        private static void Lift(HardwareItem strip) => strip.StripId = strip.WallSocket = null;

        /// <summary>Remet une multiprise à sa place. Si sa prise murale n'est plus libre, elle en prend une autre à portée.</summary>
        private void RestoreStrip(HardwareItem item, ItemSave save)
        {
            string id = StripPrefix + save.strip;
            item.WallSocket = (_layout.Reach(SocketKind.Power, item.Placement, item.Product.LengthMm, IsFree, save.wall ?? "") ?? WallSocketFor(item.Product, item.Placement))?.Id;
            item.StripId = save.strip > 0 && FindStrip(id) == null ? id : StripPrefix + FreeStripNumber();
        }

        public SocketDefinition SocketFor(IReadOnlyComputer computer, ProductDefinition cord, string wanted = null) =>
            _layout.Reach(cord.Category == ComponentCategory.PowerCord ? SocketKind.Power : SocketKind.Network, computer.Placement, cord.LengthMm, IsFree, wanted, Sockets);

        /// <summary>Commande tout un panier, ou rien : un achat refusé ne laisse jamais une commande à moitié passée.</summary>
        public CommandResult Order(IReadOnlyList<string> productIds)
        {
            if (productIds == null || productIds.Count == 0) return Rejected(RejectionReason.UnknownProduct);
            var products = new List<ProductDefinition>();
            Money total = Money.Zero;
            foreach (string id in productIds)
            {
                if (!ProductCatalog.TryGet(id, out ProductDefinition product)) return Rejected(RejectionReason.UnknownProduct);
                RejectionReason locked = _checkUnlocked(product);
                if (locked != RejectionReason.None) return Rejected(locked);
                products.Add(product);
                total += _localPrice(product.Price);
            }
            if (products.Count(product => !IsRack(product)) > ParcelSlots - _items.Count(IsParcel)) return Rejected(RejectionReason.TooManyParcels);
            int racks = products.Count(IsRack);
            if (racks > 0 && racks + ServersComing > _layout.Docks.Count(IsDockFree)) return Rejected(RejectionReason.DockFull);
            if (racks > 0 && racks + ServersComing + PlacedCount > MaxComputers) return Rejected(RejectionReason.TooManyComputers);
            CommandResult payment = _wallet.Debit(total, TransactionReason.Purchase);
            if (!payment.IsAccepted) return payment;

            HardwareItem last = null;
            foreach (ProductDefinition product in products)
            {
                last = Add(product, ItemPlace.InTransit);
                last.ParcelSlot = -1; // ne se réserve pas lui-même
                last.ParcelSlot = IsRack(product) ? -1 : FreeParcelSlot();
                last.SecondsLeft = DeliverySeconds;
            }
            return Done(HardwareChange.Ordered, products.Count == 1 ? last : null);
        }

        public void Advance(double seconds)
        {
            // Copie : une annonce peut déclencher une nouvelle commande.
            foreach (HardwareItem item in _items.Where(item => item.Place == ItemPlace.InTransit).ToArray())
            {
                item.SecondsLeft -= seconds;
                if (item.SecondsLeft > 0) continue;
                item.SecondsLeft = 0;
                if (IsRack(item.Product))
                {
                    // Quai encombré entre-temps : le camion attend.
                    if (TryDock(item)) Done(HardwareChange.ServerDelivered, item);
                    continue;
                }
                item.Place = ItemPlace.Parcel;
                Done(HardwareChange.Delivered, item);
            }
        }

        /// <summary>Ramasse tous les cartons livrés.</summary>
        public CommandResult PickUpParcels()
        {
            if (!_items.Exists(item => item.Place == ItemPlace.Parcel)) return Rejected(RejectionReason.UnknownItem);
            if (Hands != HandsContent.Empty && Hands != HandsContent.Parcels) return Rejected(RejectionReason.HandsFull);
            foreach (HardwareItem item in _items) if (item.Place == ItemPlace.Parcel) Grab(item, ItemPlace.Carried);
            return Done(HardwareChange.PickedUp, null);
        }

        /// <summary>Pose ce que le joueur tient. Un boîtier posé devient un nouveau PC à monter.</summary>
        public CommandResult PlaceHeld(Placement placement)
        {
            HandsContent hands = Hands;
            if (hands == HandsContent.Empty || hands == HandsContent.CableEnd) return Rejected(RejectionReason.HandsEmpty);
            if (!_layout.Contains(placement)) return Rejected(RejectionReason.OutsideSpace);
            switch (hands)
            {
                case HandsContent.Computer:
                    Computer carried = CarriedComputer;
                    if (carried.Build.IsServer && _layout.Storey(placement.Y) > 0) return Rejected(RejectionReason.GroundFloorOnly);
                    carried.IsCarried = false;
                    carried.Placement = placement;
                    UnplugOutOfReach(carried);
                    return Done(HardwareChange.ComputerPlaced, null);
                case HandsContent.Device:
                    _devicePlacements[CarriedDevice] = placement;
                    CarriedDevice = null;
                    return Done(HardwareChange.DevicePlaced, null);
                case HandsContent.Parcels: return Put(_items.Find(IsInArms), ItemPlace.Boxed, placement);
                case HandsContent.EmptyBoxes:
                    EmptyBox box = _emptyBoxes.Find(IsInArms);
                    box.IsCarried = false;
                    box.Placement = placement;
                    return Done(HardwareChange.Placed, null);
            }
            HardwareItem held = HeldItem;
            if (held.Product.Category == ComponentCategory.PowerStrip) return PlaceStrip(held, placement);
            if (held.Product.Category != ComponentCategory.Case) return Put(held, ItemPlace.Loose, placement);
            if (PlacedCount >= MaxComputers) return Rejected(RejectionReason.TooManyComputers);
            AddComputer(placement).Build.Install(held);
            return Done(HardwareChange.Installed, held);
        }

        public CommandResult OpenBox(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Boxed);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            _emptyBoxes.Add(new EmptyBox(_nextId++, item.Product.Category, item.Product.IsServer, item.Placement));
            Grab(item, ItemPlace.Held);
            return Done(HardwareChange.Unpacked, item);
        }

        /// <summary>Prend une pièce (posée ou rangée) ou reprend un carton fermé.</summary>
        public CommandResult Take(int itemId)
        {
            HardwareItem item = _items.Find(candidate => candidate.Id == itemId);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            HandsContent hands = Hands;
            switch (item.Place)
            {
                case ItemPlace.Boxed:
                    if (hands != HandsContent.Empty && hands != HandsContent.Parcels) return Rejected(RejectionReason.HandsFull);
                    Grab(item, ItemPlace.Carried);
                    return Done(HardwareChange.PickedUp, item);
                case ItemPlace.Loose:
                case ItemPlace.Stored:
                    if (IsRack(item.Product)) // du dépôt, elle revient par le quai
                        return PlacedCount >= MaxComputers ? Rejected(RejectionReason.TooManyComputers) : TryDock(item) ? Done(HardwareChange.ServerDelivered, item) : Rejected(RejectionReason.DockFull);
                    if (hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
                    if (item.StripId != null && UsedOutlets(item.StripId) > 0) return Rejected(RejectionReason.StripInUse);
                    Lift(item);
                    Grab(item, ItemPlace.Held);
                    return Done(HardwareChange.Taken, item);
                default: return Rejected(RejectionReason.UnknownItem);
            }
        }

        public CommandResult StoreHeld()
        {
            HardwareItem held = HeldItem;
            if (held == null) return Rejected(RejectionReason.HandsEmpty);
            if (_items.Count(item => item.Place == ItemPlace.Stored) >= StorageSlots) return Rejected(RejectionReason.StorageFull);
            held.Place = ItemPlace.Stored;
            return Done(HardwareChange.Stored, held);
        }

        public CommandResult TakeEmptyBox(int boxId)
        {
            EmptyBox box = _emptyBoxes.Find(candidate => candidate.Id == boxId && !candidate.IsCarried);
            if (box == null) return Rejected(RejectionReason.UnknownItem);
            if (Hands != HandsContent.Empty && Hands != HandsContent.EmptyBoxes) return Rejected(RejectionReason.HandsFull);
            box.IsCarried = true;
            box.Holder = _worker;
            return Done(HardwareChange.EmptyBoxTaken, null);
        }

        public CommandResult ThrowBoxes()
        {
            if (Hands != HandsContent.EmptyBoxes) return Rejected(RejectionReason.NothingToThrow);
            _emptyBoxes.RemoveAll(IsInArms);
            return Done(HardwareChange.BoxesThrown, null);
        }

        /// <summary>Rend une pièce rangée dans l'armoire contre son prix : une erreur d'achat ne bloque jamais la partie.</summary>
        public CommandResult ReturnToShop(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Stored);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            CommandResult refund = _wallet.Credit(_localPrice(item.Product.Price), TransactionReason.Refund);
            if (!refund.IsAccepted) return refund;
            _items.Remove(item);
            return Done(HardwareChange.Returned, item);
        }

        /// <summary>Monte la pièce tenue dans un PC. Un câble se fixe au PC, et son autre bout reste dans la main.</summary>
        public CommandResult InstallHeld(int computerId)
        {
            HardwareItem held = HeldItem;
            if (held == null) return Rejected(RejectionReason.HandsEmpty);
            Computer computer = Get(computerId);
            if (computer == null) return Rejected(RejectionReason.MissingCase);
            // Un boîtier se pose : il lui faut un endroit.
            if (held.Product.Category == ComponentCategory.Case) return Rejected(RejectionReason.SlotTaken);
            CommandResult result = computer.Build.CanInstall(held.Product);
            if (!result.IsAccepted) return result;
            computer.Build.Install(held);
            if (ComputerBuild.IsCord(held.Product.Category)) (_endComputer, EndCord) = (computer, held.Product.Category);
            return Done(HardwareChange.Installed, held);
        }

        /// <summary>Prend un câble du PC par le bout. S'il était branché, il se débranche, et un PC allumé s'arrête.</summary>
        /// <param name="cord">Câble voulu, ou null pour le premier qui n'est pas branché.</param>
        public CommandResult TakeCableEnd(int computerId, ComponentCategory? cord)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            ComponentCategory? taken = cord ?? computer.Build.NextPlug;
            if (taken == null || !ComputerBuild.IsCord(taken.Value) || computer.Build.Installed(taken.Value) == null) return Rejected(RejectionReason.NothingToConnect);
            if (IsHeldByAnother(computer, taken)) return Rejected(RejectionReason.InOtherHands);
            CutPower(computer);
            computer.Build.Unplug(taken.Value);
            (_endComputer, EndCord) = (computer, taken.Value);
            return Done(HardwareChange.CableTaken, null);
        }

        /// <summary>Branche le câble tenu par le bout.</summary>
        /// <param name="socketId">Prise choisie, ou null pour la plus proche.</param>
        public CommandResult PlugEnd(string socketId)
        {
            if (_endComputer == null) return Rejected(RejectionReason.HandsEmpty);
            SocketDefinition wanted = FindSocket(socketId);
            if (wanted != null && (wanted.Kind == SocketKind.Power) != (EndCord == ComponentCategory.PowerCord)) return Rejected(RejectionReason.WrongCable);
            if (wanted != null && FindStrip(wanted.Id) is HardwareItem strip && strip.WallSocket == null) return Rejected(RejectionReason.NoPower);
            if (wanted != null && !IsFree(wanted)) return Rejected(RejectionReason.SocketTaken);
            SocketDefinition found = SocketFor(_endComputer, _endComputer.Build.Installed(EndCord).Product, socketId);
            if (found == null) return Rejected(RejectionReason.NoSocketInReach);
            _endComputer.Build.Plug(EndCord, found.Id);
            _endComputer = null;
            return Done(HardwareChange.Plugged, null);
        }

        public CommandResult DropCableEnd()
        {
            if (_endComputer == null) return Rejected(RejectionReason.HandsEmpty);
            _endComputer = null;
            return Done(HardwareChange.CableDropped, null);
        }

        /// <summary>Soulève un appareil. L'appelant a vérifié qu'il appartient au joueur et qu'il se déplace.</summary>
        internal CommandResult LiftDevice(string deviceId)
        {
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            if (IsDeviceHeld(deviceId, out _)) return Rejected(RejectionReason.InOtherHands);
            CarriedDevice = deviceId;
            return Done(HardwareChange.DeviceLifted, null);
        }

        /// <summary>Un câble trop court pour le nouvel endroit se débranche ; un PC allumé s'arrête alors.</summary>
        private void UnplugOutOfReach(Computer computer)
        {
            foreach (ComponentCategory cord in Cords)
            {
                string socketId = computer.Build.PluggedInto(cord);
                if (socketId == null) continue;
                SocketDefinition socket = FindSocket(socketId);
                if (socket != null && _layout.Storey(socket.Y) == _layout.Storey(computer.Placement.Y) && SpaceLayout.Distance(socket, computer.Placement) <= computer.Build.Installed(cord).Product.LengthMm / 1000.0) continue;
                Unplug(computer, cord);
            }
        }

        /// <summary>Le joueur s'éloigne trop avec un PC dans les bras : ce câble sort de sa prise.</summary>
        public CommandResult PullOut(ComponentCategory cord)
        {
            Computer carried = CarriedComputer;
            if (carried?.Build.PluggedInto(cord) == null) return Rejected(RejectionReason.NothingToConnect);
            Unplug(carried, cord);
            return CommandResult.Accepted;
        }

        private void Unplug(Computer computer, ComponentCategory cord)
        {
            CutPower(computer);
            computer.Build.Unplug(cord);
            Done(HardwareChange.Unplugged, null);
        }

        /// <summary>Règle l'écran d'un watercooling.</summary>
        internal CommandResult SetScreen(int computerId, ScreenFace face, ScreenTint tint)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            if (computer.Build.Installed(ComponentCategory.Cooler)?.Product.HasScreen != true || !Enum.IsDefined(typeof(ScreenFace), face) || !Enum.IsDefined(typeof(ScreenTint), tint)) return Rejected(RejectionReason.MissingCooler);
            computer.ScreenFace = face;
            computer.ScreenTint = tint;
            return Done(HardwareChange.ScreenChanged, null);
        }

        /// <summary>Soulève un PC, même allumé : ses câbles restent branchés et le suivent.</summary>
        public CommandResult LiftComputer(int computerId)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            return computer.Build.IsServer ? Rejected(RejectionReason.NeedsForklift) : Lift(computer);
        }

        /// <summary>Monte sur le chariot élévateur, les mains vides, ou en descend, les fourches vides.</summary>
        internal CommandResult RideForklift(bool ride)
        {
            if (ride == IsOnForklift) return CommandResult.Accepted;
            if (Hands != HandsContent.Empty) return Rejected(ride ? RejectionReason.HandsFull : RejectionReason.ForkliftLoaded);
            IsOnForklift = ride;
            return Done(HardwareChange.Forklift, null);
        }

        /// <summary>Soulève une baie avec le chariot élévateur.</summary>
        internal CommandResult LiftServer(int computerId)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            if (!IsOnForklift) return Rejected(RejectionReason.NeedsForklift);
            return computer.Build.IsServer ? Lift(computer) : Rejected(RejectionReason.WrongMachineKind);
        }

        private CommandResult Lift(Computer computer)
        {
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            if (IsHeldByAnother(computer)) return Rejected(RejectionReason.InOtherHands);
            computer.IsCarried = true;
            computer.Holder = _worker;
            return Done(HardwareChange.ComputerLifted, null);
        }

        /// <summary>Met dans le coffre ce que le joueur porte : un PC, une pièce, ou autant de cartons qu'il y entre.</summary>
        internal CommandResult Load(int space)
        {
            switch (Hands)
            {
                case HandsContent.Computer: return LoadComputer(space);
                case HandsContent.Part:
                case HandsContent.Parcels:
                    HardwareItem[] fitting = _items.Where(item => item == HeldItem || IsInArms(item)).Take(Math.Max(0, space - LoadedSpace)).ToArray();
                    if (fitting.Length == 0) return Rejected(RejectionReason.VehicleFull);
                    foreach (HardwareItem item in fitting) item.Place = item.Place == ItemPlace.Held ? ItemPlace.LoadedPart : ItemPlace.LoadedBox;
                    return Done(HardwareChange.Loaded, fitting[0]);
                case HandsContent.Empty: return Rejected(RejectionReason.HandsEmpty);
                default: return Rejected(RejectionReason.WrongMachineKind);
            }
        }

        /// <summary>Reprend un carton ou une pièce dans le coffre.</summary>
        internal CommandResult UnloadItem(int itemId)
        {
            HardwareItem item = _items.Find(candidate => candidate.Id == itemId && IsLoaded(candidate));
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            bool isBox = item.Place == ItemPlace.LoadedBox;
            if (Hands != HandsContent.Empty && !(isBox && Hands == HandsContent.Parcels)) return Rejected(RejectionReason.HandsFull);
            Grab(item, isBox ? ItemPlace.Carried : ItemPlace.Held);
            return Done(HardwareChange.Unloaded, item);
        }

        /// <summary>Range dans le véhicule le PC porté. Ses câbles muraux retournent dans l'armoire.</summary>
        private CommandResult LoadComputer(int space)
        {
            Computer carried = CarriedComputer;
            if (carried.Build.IsServer) return Rejected(RejectionReason.WrongMachineKind);
            if (carried.Build.IsSealed) return Rejected(RejectionReason.SealedEdition); // il ne passe pas la porte du coffre
            if (LoadedSpace + SpaceOf(carried) > space) return Rejected(RejectionReason.VehicleFull);
            KeepCords(carried);
            carried.IsCarried = false;
            carried.IsLoaded = true;
            return Done(HardwareChange.Loaded, null);
        }

        /// <summary>Le PC s'en va : ses câbles muraux restent au joueur.</summary>
        private void KeepCords(Computer leaving)
        {
            CutPower(leaving);
            foreach (ComponentCategory cord in Cords)
                if (leaving.Build.Installed(cord) != null && leaving.Build.Remove(cord, out HardwareItem cable).IsAccepted) cable.Place = ItemPlace.Stored;
        }

        /// <summary>Pose chez un client le PC porté. Il n'est plus dans les mains, mais il appartient encore au joueur.</summary>
        internal IReadOnlyComputer LeaveAt(string customerId)
        {
            Computer carried = CarriedComputer;
            KeepCords(carried);
            carried.IsCarried = false;
            carried.Holder = null;
            carried.AtCustomer = customerId;
            Done(HardwareChange.LeftAtCustomer, null);
            return carried;
        }

        /// <summary>Ramène à la maison les PC restés chez un client qui n'attend plus rien, après une sauvegarde abîmée par exemple.</summary>
        /// <param name="isExpected">Vrai si ce client attend bien ce PC.</param>
        internal void BringBack(Func<string, bool> isExpected)
        {
            foreach (Computer computer in _computers.Where(item => item.AtCustomer != null && !isExpected(item.AtCustomer)).ToArray())
            {
                computer.Placement = _layout.ComputerSpot(_computers.Count(other => !other.IsAway && !other.Build.IsServer));
                computer.AtCustomer = null;
            }
        }

        internal CommandResult UnloadComputer(int computerId)
        {
            Computer computer = Get(computerId);
            if (computer == null || !computer.IsLoaded) return Rejected(RejectionReason.MissingCase);
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            computer.IsLoaded = false;
            computer.IsCarried = true;
            computer.Holder = _worker;
            return Done(HardwareChange.Unloaded, null);
        }

        /// <summary>Vendu : le PC part avec ses pièces.</summary>
        internal void Sell(int computerId)
        {
            Computer sold = _computers.Find(computer => computer.Id == computerId);
            foreach ((_, HandState state) in AllHands) if (state.EndComputer == sold) state.EndComputer = null; // le câble tenu en main revient avec les autres
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                if (sold.Build.Installed(category) is HardwareItem item)
                {
                    if (ComputerBuild.StaysWithOwner(category)) item.Place = ItemPlace.Stored;
                    else _items.Remove(item);
                }
            _computers.Remove(sold);
            Done(HardwareChange.ComputerSold, null);
        }

        /// <summary>Nouveau départ dans une autre région : il ne reste rien.</summary>
        /// <summary>Vrai s'il reste une prise pour un PC de plus.</summary>
        internal bool HasRoom => PlacedCount < MaxComputers;
        internal bool Has(EditionDefinition edition) => _computers.Exists(computer => computer.Build.Installed(ComponentCategory.Case)?.Product.Edition == edition.Id);

        /// <summary>Un PC de série limitée arrive monté, câblé et branché. Il ne reste qu'à l'allumer.</summary>
        internal CommandResult Deliver(EditionDefinition edition)
        {
            Computer computer = AddComputer(_layout.ComputerSpot(_computers.Count(other => !other.Build.IsServer)));
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                foreach (ProductDefinition part in edition.Parts.Where(part => part.Category == category)) computer.Build.Install(Add(part, ItemPlace.Stored));
            while (computer.Build.ConnectNextCable().IsAccepted) { }
            PlugAll(computer);
            return Done(HardwareChange.EditionDelivered, computer.Build.Part(ComponentCategory.Case));
        }

        internal void Reset(SpaceLayout layout)
        {
            _items.Clear();
            _computers.Clear();
            HasBuiltComputer = false;
            MoveTo(layout);
        }

        private static bool IsRack(ProductDefinition product) => product.IsServer && product.Category == ComponentCategory.Case;

        private bool IsDockFree(Placement dock) =>
            !_computers.Exists(computer => !computer.IsCarried && _layout.Storey(computer.Placement.Y) == 0 && Math.Abs(computer.Placement.X - dock.X) < DockGap && Math.Abs(computer.Placement.Z - dock.Z) < DockGap);

        /// <summary>Pose une baie vide sur la première place libre du quai.</summary>
        private bool TryDock(HardwareItem rack)
        {
            if (PlacedCount >= MaxComputers) return false;
            foreach (Placement dock in _layout.Docks)
            {
                if (!IsDockFree(dock)) continue;
                rack.SecondsLeft = 0;
                AddComputer(dock).Build.Install(rack);
                return true;
            }
            return false;
        }

        /// <summary>Démonte une pièce, qui passe dans la main. Le boîtier est le PC : on ne le sort pas de lui-même, on le range au dépôt quand il est vide.</summary>
        public CommandResult RemoveComponent(int computerId, ComponentCategory category)
        {
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            bool isBox = category == ComponentCategory.Case;
            if (isBox && _items.Count(stored => stored.Place == ItemPlace.Stored) >= StorageSlots) return Rejected(RejectionReason.StorageFull);
            if (IsHeldByAnother(computer, isBox ? (ComponentCategory?)null : category)) return Rejected(RejectionReason.InOtherHands);
            CommandResult result = computer.Build.Remove(category, out HardwareItem item);
            if (!result.IsAccepted) return result;
            if (isBox) _computers.Remove(computer);
            Grab(item, isBox ? ItemPlace.Stored : ItemPlace.Held);
            return Done(HardwareChange.Removed, item);
        }

        public CommandResult ConnectCable(int computerId)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            CommandResult result = computer.Build.ConnectNextCable();
            return result.IsAccepted ? Done(HardwareChange.CableConnected, null) : result;
        }

        public CommandResult ToggleComputer(int computerId)
        {
            if (!TryGetPlaced(computerId, out Computer computer, out CommandResult refusal)) return refusal;
            CommandResult result = computer.Build.Toggle();
            if (computer.Build.IsRunning)
            {
                HasBuiltComputer = true;
                computer.Wear = 0; // on l'a vérifié et resserré avant de l'allumer
            }
            return result.IsAccepted ? Done(computer.Build.IsRunning ? HardwareChange.Started : HardwareChange.Stopped, null) : result;
        }

        /// <summary>Le véhicule a pris un choc : les PC de son coffre s'abîment.</summary>
        /// <param name="strength">Force du choc, de 0 à 1.</param>
        /// <returns>Vrai si un PC s'est abîmé.</returns>
        internal bool Jolt(double strength)
        {
            bool isHurt = false;
            foreach (Computer computer in _computers.Where(computer => computer.IsLoaded))
            {
                double before = computer.Wear;
                // Un mini PC, léger et sans grande carte graphique, encaisse mieux.
                computer.Wear = Math.Min(1, computer.Wear + EnergyCatalog.Clamp(strength, 0, 1) * (computer.Build.IsMini ? 0.2 : 0.35));
                isHurt |= computer.Wear > before;
            }
            if (isHurt) Done(HardwareChange.Jolted, null);
            return isHurt;
        }

        /// <summary>Arrêt brutal de tous les PC : plus de courant.</summary>
        internal void CutPower()
        {
            foreach (Computer computer in _computers.ToArray()) CutPower(computer);
        }

        /// <summary>Arrêt brutal d'un PC trop chaud.</summary>
        internal void CutPower(Computer computer)
        {
            if (!computer.Build.IsRunning) return;
            computer.Build.Toggle();
            Done(HardwareChange.Stopped, null);
        }

        /// <summary>
        /// Déménagement : les PC arrivent montés, alignés et branchés aux prises à leur portée ; tout ce qui traînait
        /// ou que le joueur portait est rangé dans l'armoire, et les cartons vides restent derrière.
        /// </summary>
        internal void MoveTo(SpaceLayout layout)
        {
            CutPower();
            IsOnForklift = false;
            foreach (Computer computer in _computers) computer.Build.UnplugAll();
            _layout = layout;
            _emptyBoxes.Clear();
            _devicePlacements.Clear();
            _helpers.Clear();
            _endComputer = null;
            CarriedDevice = null;
            foreach (HardwareItem item in _items)
                if (item.Place == ItemPlace.Held || item.Place == ItemPlace.Boxed || item.Place == ItemPlace.Loose || item.Place == ItemPlace.Carried || item.Place == ItemPlace.Parcel)
                {
                    item.Place = ItemPlace.Stored;
                    Lift(item);
                }
            int servers = 0, others = 0;
            foreach (Computer computer in _computers)
            {
                if (computer.IsAway) continue; // il voyage dans le véhicule, ou attend chez un client
                computer.IsCarried = false;
                computer.Placement = computer.Build.IsServer ? _layout.ServerSpot(servers++) : _layout.ComputerSpot(others++);
                PlugAll(computer);
            }
            Done(HardwareChange.Moved, null);
        }

        /// <summary>Le logement a changé de plan : chaque PC retrouve une vraie place, rebranché, et ceux qui tournaient repartent.</summary>
        internal void Rearrange()
        {
            Computer[] running = _computers.Where(computer => computer.Build.IsRunning && !computer.IsAway).ToArray();
            MoveTo(_layout);
            foreach (Computer computer in running)
                if (!computer.Build.IsRunning) computer.Build.Toggle();
        }

        private void PlugAll(Computer computer)
        {
            foreach (ComponentCategory cord in Cords)
            {
                IReadOnlyHardwareItem cable = computer.Build.Installed(cord);
                SocketDefinition socket = cable != null ? SocketFor(computer, cable.Product) : null;
                if (socket != null) computer.Build.Plug(cord, socket.Id);
            }
        }

        internal HardwareSave CreateSave()
        {
            var save = new HardwareSave();
            foreach (HardwareItem item in _items)
                save.items.Add(new ItemSave
                {
                    product = item.Product.Id, place = (int)(IsWithHelper(item) ? ItemPlace.Stored : item.Place), slot = item.ParcelSlot, secondsLeft = item.SecondsLeft, at = Save(item.Placement),
                    strip = item.StripId != null ? int.Parse(item.StripId.Substring(StripPrefix.Length), System.Globalization.CultureInfo.InvariantCulture) : 0, wall = item.WallSocket,
                    computer = Math.Max(0, _computers.FindIndex(computer => computer.Build.Installed(item.Product.Category) == item))
                });
            foreach (Computer computer in _computers)
                save.computers.Add(new ComputerSave
                {
                    cables = ComputerBuild.AllCables.Count(computer.Build.IsConnected), running = computer.Build.IsRunning, carried = computer.IsCarried && computer.Holder == null, loaded = computer.IsLoaded, customer = computer.AtCustomer, at = Save(computer.Placement),
                    powerSocket = computer.Build.PluggedInto(ComponentCategory.PowerCord), networkSocket = computer.Build.PluggedInto(ComponentCategory.NetworkCable), temperature = computer.Temperature,
                    screen = (int)computer.ScreenFace, screenTint = (int)computer.ScreenTint, wear = computer.Wear
                });
            foreach (KeyValuePair<string, Placement> device in _devicePlacements) save.devices.Add(new DevicePlaceSave { id = device.Key, at = Save(device.Value) });
            save.hasBuilt = HasBuiltComputer;
            save.format = SaveFormat;
            foreach (EmptyBox box in _emptyBoxes) save.emptyBoxes.Add(new EmptyBoxSave { content = (int)box.Content, large = box.IsLarge, carried = box.IsCarried && box.Holder == null, at = Save(box.Placement) });
            return save;
        }

        /// <summary>
        /// Remet le matériel en place en repassant par les règles : une sauvegarde modifiée à la main
        /// ne peut pas créer un montage impossible. Ce qui ne rentre plus va dans le rangement.
        /// </summary>
        internal void Restore(HardwareSave save)
        {
            if (save?.items == null) return;
            List<ComputerSave> computers = ReadComputers(save);
            var installed = new List<(HardwareItem Item, int Computer)>();
            foreach (ItemSave entry in save.items)
            {
                if (entry == null || !ProductCatalog.TryGet(entry.product, out ProductDefinition product)) continue;
                var place = (ItemPlace)entry.place;
                int slot = IsRack(product) ? -1 : FreeParcelSlot(entry.slot);
                if (IsRack(product)) place = place == ItemPlace.InTransit && _layout.Docks.Count > 0 || place == ItemPlace.Installed ? place : ItemPlace.Stored;
                else if ((place == ItemPlace.InTransit || place == ItemPlace.Parcel) && slot < 0
                    || place == ItemPlace.Carried && CarriedCount >= ParcelSlots
                    || place == ItemPlace.Held && Hands != HandsContent.Empty
                    || (place == ItemPlace.Boxed || place == ItemPlace.Loose) && !_layout.Contains(Read(entry.at))
                    || place < ItemPlace.InTransit || place > ItemPlace.LoadedPart
                    || (place == ItemPlace.LoadedBox || place == ItemPlace.LoadedPart) && LoadedSpace >= VehicleCatalog.LargestSpace) place = ItemPlace.Stored;

                HardwareItem item = Add(product, place == ItemPlace.Installed ? ItemPlace.Stored : place);
                item.ParcelSlot = slot;
                item.Placement = Read(entry.at);
                item.SecondsLeft = place == ItemPlace.InTransit ? Math.Max(0, Math.Min(DeliverySeconds, entry.secondsLeft)) : 0;
                if (place == ItemPlace.Loose && product.Category == ComponentCategory.PowerStrip) RestoreStrip(item, entry);
                if (place == ItemPlace.Installed) installed.Add((item, entry.computer));
            }
            for (int i = 0; i < computers.Count; i++)
                if (computers[i]?.loaded == true ? LoadedSpace < VehicleCatalog.LargestSpace : !string.IsNullOrEmpty(computers[i]?.customer) || PlacedCount < MaxComputers)
                    RestoreComputer(computers[i], installed.Where(entry => entry.Computer == i).Select(entry => entry.Item).ToArray(), save.format);
            foreach (EmptyBoxSave box in save.emptyBoxes ?? new List<EmptyBoxSave>())
                if (box != null && Enum.IsDefined(typeof(ComponentCategory), box.content) && _emptyBoxes.Count < MaxRestoredBoxes)
                    _emptyBoxes.Add(new EmptyBox(_nextId++, (ComponentCategory)box.content, box.large, _layout.Contains(Read(box.at)) ? Read(box.at) : FormerBench)
                        { IsCarried = box.carried && (Hands == HandsContent.Empty || Hands == HandsContent.EmptyBoxes) });
            foreach (DevicePlaceSave device in save.devices ?? new List<DevicePlaceSave>())
                if (device != null && EnergyCatalog.IsMovable(device.id) && _layout.Contains(Read(device.at))) _devicePlacements[device.id] = Read(device.at);
            HasBuiltComputer = save.hasBuilt || _computers.Exists(computer => computer.Build.IsRunning);
        }

        /// <summary>Avant la version 0.6.0 il n'y avait qu'un PC, écrit directement dans la sauvegarde.</summary>
        private static List<ComputerSave> ReadComputers(HardwareSave save) => save.format >= 2 ? save.computers ?? new List<ComputerSave>() : new List<ComputerSave>
        {
            new ComputerSave { cables = save.cables, running = save.running, carried = save.computerCarried, at = save.computer, powerSocket = save.powerSocket, networkSocket = save.networkSocket, temperature = EnergyCatalog.OutsideTemperature }
        };

        /// <summary>
        /// Une partie d'avant la version 0.5.0 a son PC sur l'établi, qui n'existe plus : il est posé au même endroit,
        /// par terre, et les deux câbles qu'il faut maintenant sont offerts.
        /// </summary>
        private void RestoreComputer(ComputerSave save, IReadOnlyList<HardwareItem> parts, int format)
        {
            if (save == null || !parts.Any(part => part.Product.Category == ComponentCategory.Case)) return;
            bool isFromBench = format < 1;
            bool isServer = parts.First(part => part.Product.Category == ComponentCategory.Case).Product.IsServer;
            Placement at = Read(save.at);
            if (isFromBench) at = FormerBench;
            else if (!_layout.Contains(at) || isServer && _layout.Storey(at.Y) > 0) at = isServer ? _layout.ServerSpot(_computers.Count(other => other.Build.IsServer)) : _layout.ComputerSpot(_computers.Count(other => !other.Build.IsServer));
            else if (!isServer && _layout.Upper != null && _layout.Storey(at.Y) == 0 && _layout.Sockets.Any(socket => socket.Id == save.powerSocket && _layout.Storey(socket.Y) == 1))
                at = _layout.ComputerSpot(_computers.Count(other => !other.Build.IsServer)); // d'avant l'étage : il suit sa prise, montée d'un niveau
            Computer computer = AddComputer(at);
            computer.Temperature = EnergyCatalog.Clamp(save.temperature, EnergyCatalog.ColdTemperature, EnergyCatalog.StopTemperature);
            computer.Wear = EnergyCatalog.Clamp(save.wear, 0, 1);
            if (Enum.IsDefined(typeof(ScreenFace), save.screen)) computer.ScreenFace = (ScreenFace)save.screen;
            if (Enum.IsDefined(typeof(ScreenTint), save.screenTint)) computer.ScreenTint = (ScreenTint)save.screenTint;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                foreach (HardwareItem part in parts.Where(part => part.Product.Category == category)) computer.Build.Install(part);
            if (isFromBench)
                foreach (string id in new[] { "cordon-3", "reseau-5" })
                    if (ProductCatalog.TryGet(id, out ProductDefinition product) && computer.Build.CanInstall(product).IsAccepted) computer.Build.Install(Add(product, ItemPlace.Stored));
            for (int i = 0; i < save.cables; i++) if (!computer.Build.ConnectNextCable().IsAccepted) break;

            computer.IsLoaded = save.loaded && !isServer;
            if (computer.IsLoaded) return;
            if (!isServer && !string.IsNullOrEmpty(save.customer) && !_computers.Exists(other => other.AtCustomer == save.customer)) computer.AtCustomer = save.customer; // PlayerOrders vérifie ensuite qu'il est attendu
            if (computer.IsAway) return;
            computer.IsCarried = save.carried && !isServer && Hands == HandsContent.Empty; // un chariot revient toujours à vide
            foreach ((ComponentCategory cord, string wanted) in new[] { (ComponentCategory.PowerCord, save.powerSocket), (ComponentCategory.NetworkCable, save.networkSocket) })
            {
                if (computer.Build.Installed(cord) == null || !isFromBench && string.IsNullOrEmpty(wanted)) continue;
                ProductDefinition cable = computer.Build.Installed(cord).Product;
                // Si la prise n'est plus là (local réaménagé), une autre prise à portée fait l'affaire.
                SocketDefinition socket = (isFromBench ? null : SocketFor(computer, cable, wanted)) ?? SocketFor(computer, cable);
                if (socket != null) computer.Build.Plug(cord, socket.Id);
            }
            if (save.running) computer.Build.Toggle();
        }

        private Computer AddComputer(Placement placement)
        {
            var computer = new Computer(_nextComputerId++, placement);
            _computers.Add(computer);
            return computer;
        }

        private Computer Get(int computerId) => _computers.Find(computer => computer.Id == computerId);

        /// <summary>Trouve un PC posé. Dans les bras du joueur, on ne peut rien lui faire.</summary>
        private bool TryGetPlaced(int computerId, out Computer computer, out CommandResult refusal)
        {
            computer = Get(computerId);
            refusal = Rejected(computer == null ? RejectionReason.MissingCase : computer.IsCarried && computer.Holder != _worker ? RejectionReason.InOtherHands : RejectionReason.HandsFull);
            return computer != null && !computer.IsCarried && !computer.IsAway;
        }

        private HardwareItem HeldItem => _items.Find(item => item.Place == ItemPlace.Held && item.Holder == _worker);

        /// <summary>Tenu par un ami : si la partie s'arrête là, la pièce est dans l'armoire de son propriétaire.</summary>
        private static bool IsWithHelper(HardwareItem item) => item.Holder != null && (item.Place == ItemPlace.Held || item.Place == ItemPlace.Carried);

        private void Grab(HardwareItem item, ItemPlace place)
        {
            item.Place = place;
            item.Holder = _worker;
        }

        private CommandResult Put(HardwareItem item, ItemPlace place, Placement placement)
        {
            item.Place = place;
            item.Placement = placement;
            return Done(HardwareChange.Placed, item);
        }

        private static PlacementSave Save(Placement place) => new PlacementSave { x = place.X, y = place.Y, z = place.Z, yaw = place.Yaw };
        private static Placement Read(PlacementSave save) => save == null ? default : new Placement(save.x, save.y, save.z, save.yaw);

        private HardwareItem Add(ProductDefinition product, ItemPlace place)
        {
            var item = new HardwareItem(_nextId++, product, place);
            _items.Add(item);
            return item;
        }

        private HardwareItem Find(int itemId, ItemPlace place) => _items.Find(item => item.Id == itemId && item.Place == place);

        private static bool IsParcel(HardwareItem item) => !IsRack(item.Product) && (item.Place == ItemPlace.InTransit || item.Place == ItemPlace.Parcel);

        private int FreeParcelSlot(int preferred = 0)
        {
            bool IsFree(int slot) => !_items.Exists(item => item.ParcelSlot == slot && IsParcel(item));
            if (preferred >= 0 && preferred < ParcelSlots && IsFree(preferred)) return preferred;
            for (int slot = 0; slot < ParcelSlots; slot++) if (IsFree(slot)) return slot;
            return -1;
        }

        private CommandResult Done(HardwareChange change, HardwareItem item)
        {
            Changed?.Invoke(change, item);
            return CommandResult.Accepted;
        }

        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
