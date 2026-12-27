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
        Plugged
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
        Computer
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

        /// <summary>Où est posé le PC. Sans intérêt s'il n'a pas de boîtier ou s'il est porté.</summary>
        Placement ComputerPlacement { get; }

        /// <summary>Vrai dès qu'une machine a démarré une fois.</summary>
        bool HasBuiltComputer { get; }
        IReadOnlyComputerBuild Computer { get; }
    }

    /// <summary>
    /// Tout le matériel d'un joueur : commandes, cartons, pièces en main, posées ou rangées, et sa machine.
    /// </summary>
    public sealed class PlayerHardware : IReadOnlyPlayerHardware
    {
        public const int ParcelSlots = 12;
        public const int StorageSlots = 40;
        public const double DeliverySeconds = 8;
        private const int SaveFormat = 1, MaxRestoredBoxes = 60;
        private static readonly Placement FormerBench = new Placement(1.3, 0, 1.35, 0);

        private readonly Wallet _wallet;
        private readonly List<HardwareItem> _items = new List<HardwareItem>();
        private readonly ComputerBuild _computer = new ComputerBuild();
        private readonly List<EmptyBox> _emptyBoxes = new List<EmptyBox>();
        private readonly SpaceLayout _layout;
        private bool _isComputerCarried;
        private int _nextId = 1;

        private readonly Func<ProductDefinition, RejectionReason> _checkUnlocked;

        /// <param name="checkUnlocked">Dit si le joueur a le niveau et le local demandés par un produit.</param>
        public PlayerHardware(Wallet wallet, Func<ProductDefinition, RejectionReason> checkUnlocked, SpaceLayout layout)
        {
            _layout = layout;
            _wallet = wallet;
            _checkUnlocked = checkUnlocked;
        }

        /// <summary>Second paramètre : l'objet concerné, ou null s'il y en a plusieurs ou aucun.</summary>
        public event Action<HardwareChange, IReadOnlyHardwareItem> Changed;

        public IReadOnlyList<IReadOnlyHardwareItem> Items => _items;
        public int CarriedCount => _items.Count(item => item.Place == ItemPlace.Carried);
        public IReadOnlyHardwareItem Held => HeldItem;
        public IReadOnlyList<IReadOnlyEmptyBox> EmptyBoxes => _emptyBoxes;
        public Placement ComputerPlacement { get; private set; }
        public HandsContent Hands => _isComputerCarried ? HandsContent.Computer
            : HeldItem != null ? HandsContent.Part
            : CarriedCount > 0 ? HandsContent.Parcels
            : _emptyBoxes.Exists(box => box.IsCarried) ? HandsContent.EmptyBoxes : HandsContent.Empty;

        public bool HasBuiltComputer { get; private set; }
        public IReadOnlyComputerBuild Computer => _computer;

        /// <summary>Commande tout un panier, ou rien : un achat refusé ne laisse jamais une commande à moitié passée.</summary>
        public CommandResult Order(IReadOnlyList<string> productIds)
        {
            if (productIds == null || productIds.Count == 0) return Rejected(RejectionReason.UnknownProduct);
            if (productIds.Count > ParcelSlots - _items.Count(IsParcel)) return Rejected(RejectionReason.TooManyParcels);
            var products = new List<ProductDefinition>();
            Money total = Money.Zero;
            foreach (string id in productIds)
            {
                if (!ProductCatalog.TryGet(id, out ProductDefinition product)) return Rejected(RejectionReason.UnknownProduct);
                RejectionReason locked = _checkUnlocked(product);
                if (locked != RejectionReason.None) return Rejected(locked);
                products.Add(product);
                total += product.Price;
            }
            CommandResult payment = _wallet.Debit(total, TransactionReason.Purchase);
            if (!payment.IsAccepted) return payment;

            HardwareItem last = null;
            foreach (ProductDefinition product in products)
            {
                last = Add(product, ItemPlace.InTransit);
                last.ParcelSlot = -1; // ne se réserve pas lui-même
                last.ParcelSlot = FreeParcelSlot();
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
                item.Place = ItemPlace.Parcel;
                Done(HardwareChange.Delivered, item);
            }
        }

        /// <summary>Ramasse tous les cartons livrés.</summary>
        public CommandResult PickUpParcels()
        {
            if (!_items.Exists(item => item.Place == ItemPlace.Parcel)) return Rejected(RejectionReason.UnknownItem);
            if (Hands != HandsContent.Empty && Hands != HandsContent.Parcels) return Rejected(RejectionReason.HandsFull);
            foreach (HardwareItem item in _items) if (item.Place == ItemPlace.Parcel) item.Place = ItemPlace.Carried;
            return Done(HardwareChange.PickedUp, null);
        }

        /// <summary>Pose ce que le joueur tient. Un boîtier posé devient la machine, s'il n'y en a pas déjà une.</summary>
        public CommandResult PlaceHeld(Placement placement)
        {
            HandsContent hands = Hands;
            if (hands == HandsContent.Empty) return Rejected(RejectionReason.HandsEmpty);
            if (!_layout.Contains(placement)) return Rejected(RejectionReason.OutsideSpace);
            switch (hands)
            {
                case HandsContent.Computer:
                    _isComputerCarried = false;
                    ComputerPlacement = placement;
                    return Done(HardwareChange.ComputerPlaced, null);
                case HandsContent.Parcels: return Put(_items.Find(item => item.Place == ItemPlace.Carried), ItemPlace.Boxed, placement);
                case HandsContent.EmptyBoxes:
                    EmptyBox box = _emptyBoxes.Find(candidate => candidate.IsCarried);
                    box.IsCarried = false;
                    box.Placement = placement;
                    return Done(HardwareChange.Placed, null);
            }
            HardwareItem held = HeldItem;
            if (held.Product.Category != ComponentCategory.Case || !_computer.CanInstall(held.Product).IsAccepted) return Put(held, ItemPlace.Loose, placement);
            _computer.Install(held);
            ComputerPlacement = placement;
            return Done(HardwareChange.Installed, held);
        }

        public CommandResult OpenBox(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Boxed);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            _emptyBoxes.Add(new EmptyBox(_nextId++, item.Product.Category, item.Placement));
            item.Place = ItemPlace.Held;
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
                    item.Place = ItemPlace.Carried;
                    return Done(HardwareChange.PickedUp, item);
                case ItemPlace.Loose:
                case ItemPlace.Stored:
                    if (hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
                    item.Place = ItemPlace.Held;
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
            return Done(HardwareChange.EmptyBoxTaken, null);
        }

        public CommandResult ThrowBoxes()
        {
            if (Hands != HandsContent.EmptyBoxes) return Rejected(RejectionReason.NothingToThrow);
            _emptyBoxes.RemoveAll(box => box.IsCarried);
            return Done(HardwareChange.BoxesThrown, null);
        }

        /// <summary>Rend une pièce rangée dans l'armoire contre son prix : une erreur d'achat ne bloque jamais la partie.</summary>
        public CommandResult ReturnToShop(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Stored);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            CommandResult refund = _wallet.Credit(item.Product.Price, TransactionReason.Refund);
            if (!refund.IsAccepted) return refund;
            _items.Remove(item);
            return Done(HardwareChange.Returned, item);
        }

        /// <summary>Monte la pièce tenue dans la machine. Un câble se branche aussi à une prise assez proche.</summary>
        /// <param name="socketId">Prise choisie, ou null pour la plus proche.</param>
        public CommandResult InstallHeld(string socketId)
        {
            HardwareItem held = HeldItem;
            if (held == null) return Rejected(RejectionReason.HandsEmpty);
            // Un boîtier se pose : il lui faut un endroit.
            if (held.Product.Category == ComponentCategory.Case) return Rejected(RejectionReason.SlotTaken);
            CommandResult result = _computer.CanInstall(held.Product);
            if (!result.IsAccepted) return result;
            SocketDefinition socket = null;
            if (ComputerBuild.IsCord(held.Product.Category))
            {
                socket = SocketFor(held.Product, socketId);
                if (socket == null) return Rejected(RejectionReason.NoSocketInReach);
            }
            _computer.Install(held);
            if (socket != null) _computer.Plug(held.Product.Category, socket.Id);
            return Done(HardwareChange.Installed, held);
        }

        public CommandResult PlugNextCord()
        {
            if (_isComputerCarried) return Rejected(RejectionReason.HandsFull);
            if (!(_computer.NextPlug is ComponentCategory cord)) return Rejected(RejectionReason.NothingToConnect);
            SocketDefinition socket = SocketFor(_computer.Installed(cord).Product, null);
            if (socket == null) return Rejected(RejectionReason.NoSocketInReach);
            _computer.Plug(cord, socket.Id);
            return Done(HardwareChange.Plugged, null);
        }

        public CommandResult LiftComputer()
        {
            if (_computer.Installed(ComponentCategory.Case) == null) return Rejected(RejectionReason.MissingCase);
            if (_computer.IsRunning) return Rejected(RejectionReason.ComputerRunning);
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            _computer.UnplugAll();
            _isComputerCarried = true;
            return Done(HardwareChange.ComputerLifted, null);
        }

        /// <summary>Démonte une pièce, qui passe dans la main.</summary>
        public CommandResult RemoveComponent(ComponentCategory category)
        {
            if (Hands != HandsContent.Empty) return Rejected(RejectionReason.HandsFull);
            CommandResult result = _computer.Remove(category, out HardwareItem item);
            if (!result.IsAccepted) return result;
            item.Place = ItemPlace.Held;
            return Done(HardwareChange.Removed, item);
        }

        public CommandResult ConnectCable()
        {
            if (_isComputerCarried) return Rejected(RejectionReason.HandsFull);
            CommandResult result = _computer.ConnectNextCable();
            return result.IsAccepted ? Done(HardwareChange.CableConnected, null) : result;
        }

        public CommandResult ToggleComputer()
        {
            if (_isComputerCarried) return Rejected(RejectionReason.HandsFull);
            CommandResult result = _computer.Toggle();
            if (_computer.IsRunning) HasBuiltComputer = true;
            return result.IsAccepted ? Done(_computer.IsRunning ? HardwareChange.Started : HardwareChange.Stopped, null) : result;
        }

        /// <summary>Arrêt brutal : plus de courant, ou machine trop chaude.</summary>
        internal void CutPower()
        {
            if (_computer.IsRunning) ToggleComputer();
        }

        internal HardwareSave CreateSave()
        {
            var save = new HardwareSave();
            foreach (HardwareItem item in _items)
                save.items.Add(new ItemSave { product = item.Product.Id, place = (int)item.Place, slot = item.ParcelSlot, secondsLeft = item.SecondsLeft, at = Save(item.Placement) });
            foreach (CableKind cable in new[] { CableKind.Motherboard, CableKind.Processor, CableKind.GraphicsCard })
                if (_computer.IsConnected(cable)) save.cables++;
            save.running = _computer.IsRunning;
            save.hasBuilt = HasBuiltComputer;
            save.format = SaveFormat;
            save.computer = Save(ComputerPlacement);
            save.computerCarried = _isComputerCarried;
            save.powerSocket = _computer.PluggedInto(ComponentCategory.PowerCord);
            save.networkSocket = _computer.PluggedInto(ComponentCategory.NetworkCable);
            foreach (EmptyBox box in _emptyBoxes) save.emptyBoxes.Add(new EmptyBoxSave { content = (int)box.Content, carried = box.IsCarried, at = Save(box.Placement) });
            return save;
        }

        /// <summary>
        /// Remet le matériel en place en repassant par les règles : une sauvegarde modifiée à la main
        /// ne peut pas créer un montage impossible. Ce qui ne rentre plus va dans le rangement.
        /// </summary>
        internal void Restore(HardwareSave save)
        {
            if (save?.items == null) return;
            var installed = new List<HardwareItem>();
            foreach (ItemSave entry in save.items)
            {
                if (entry == null || !ProductCatalog.TryGet(entry.product, out ProductDefinition product)) continue;
                var place = (ItemPlace)entry.place;
                int slot = FreeParcelSlot(entry.slot);
                if ((place == ItemPlace.InTransit || place == ItemPlace.Parcel) && slot < 0
                    || place == ItemPlace.Carried && CarriedCount >= ParcelSlots
                    || place == ItemPlace.Held && Hands != HandsContent.Empty
                    || (place == ItemPlace.Boxed || place == ItemPlace.Loose) && !_layout.Contains(Read(entry.at))
                    || place < ItemPlace.InTransit || place > ItemPlace.Loose) place = ItemPlace.Stored;

                HardwareItem item = Add(product, place == ItemPlace.Installed ? ItemPlace.Stored : place);
                item.ParcelSlot = slot;
                item.Placement = Read(entry.at);
                item.SecondsLeft = place == ItemPlace.InTransit ? Math.Max(0, Math.Min(DeliverySeconds, entry.secondsLeft)) : 0;
                if (place == ItemPlace.Installed) installed.Add(item);
            }
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                foreach (HardwareItem item in installed.Where(item => item.Product.Category == category)) _computer.Install(item);
            RestoreComputerPlace(save);
            foreach (EmptyBoxSave box in save.emptyBoxes ?? new List<EmptyBoxSave>())
                if (box != null && Enum.IsDefined(typeof(ComponentCategory), box.content) && _emptyBoxes.Count < MaxRestoredBoxes)
                    _emptyBoxes.Add(new EmptyBox(_nextId++, (ComponentCategory)box.content, _layout.Contains(Read(box.at)) ? Read(box.at) : FormerBench)
                        { IsCarried = box.carried && (Hands == HandsContent.Empty || Hands == HandsContent.EmptyBoxes) });
            for (int i = 0; i < save.cables; i++) if (!_computer.ConnectNextCable().IsAccepted) break;
            if (save.running) _computer.Toggle();
            HasBuiltComputer = save.hasBuilt || _computer.IsRunning;
        }

        /// <summary>
        /// Une partie d'avant la version 0.5.0 a son PC sur l'établi, qui n'existe plus : il est posé au même endroit,
        /// par terre, et les deux câbles qu'il faut maintenant sont offerts.
        /// </summary>
        private void RestoreComputerPlace(HardwareSave save)
        {
            ComputerPlacement = _layout.Contains(Read(save.computer)) ? Read(save.computer) : FormerBench;
            if (_computer.Installed(ComponentCategory.Case) == null) return;
            if (save.format < 1)
            {
                ComputerPlacement = FormerBench;
                foreach (string id in new[] { "cordon-3", "reseau-5" })
                    if (ProductCatalog.TryGet(id, out ProductDefinition product) && _computer.CanInstall(product).IsAccepted) _computer.Install(Add(product, ItemPlace.Stored));
            }
            _isComputerCarried = save.computerCarried && !save.running && Hands == HandsContent.Empty;
            if (_isComputerCarried) return;
            foreach ((ComponentCategory cord, string wanted) in new[] { (ComponentCategory.PowerCord, save.powerSocket), (ComponentCategory.NetworkCable, save.networkSocket) })
            {
                if (_computer.Installed(cord) == null || save.format >= 1 && string.IsNullOrEmpty(wanted)) continue;
                SocketDefinition socket = SocketFor(_computer.Installed(cord).Product, save.format < 1 ? null : wanted);
                if (socket != null) _computer.Plug(cord, socket.Id);
            }
        }

        private SocketDefinition SocketFor(ProductDefinition cord, string wanted) =>
            _layout.Reach(cord.Category == ComponentCategory.PowerCord ? SocketKind.Power : SocketKind.Network, ComputerPlacement, cord.LengthMm, wanted);

        private HardwareItem HeldItem => _items.Find(item => item.Place == ItemPlace.Held);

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

        private static bool IsParcel(HardwareItem item) => item.Place == ItemPlace.InTransit || item.Place == ItemPlace.Parcel;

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
