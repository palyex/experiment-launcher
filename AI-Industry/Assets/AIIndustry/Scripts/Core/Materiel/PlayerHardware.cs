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
        /// <summary>Cartons ouverts et contenu rangé.</summary>
        Unpacked,
        Returned,
        Installed,
        Removed,
        CableConnected,
        Started,
        Stopped
    }

    public interface IReadOnlyPlayerHardware
    {
        IReadOnlyList<IReadOnlyHardwareItem> Items { get; }

        /// <summary>Nombre de cartons dans les bras.</summary>
        int CarriedCount { get; }

        /// <summary>Vrai dès qu'une machine a démarré une fois : le montage automatique est alors proposé.</summary>
        bool HasBuiltComputer { get; }
        IReadOnlyComputerBuild Computer { get; }
    }

    /// <summary>
    /// Tout le matériel d'un joueur : commandes, cartons, pièces rangées et machine de l'établi.
    /// </summary>
    public sealed class PlayerHardware : IReadOnlyPlayerHardware
    {
        public const int ParcelSlots = 9;
        public const int StorageSlots = 40;
        public const double DeliverySeconds = 8;

        private readonly Wallet _wallet;
        private readonly List<HardwareItem> _items = new List<HardwareItem>();
        private readonly ComputerBuild _computer = new ComputerBuild();
        private int _nextId = 1;

        private readonly Func<ProductDefinition, RejectionReason> _checkUnlocked;

        /// <param name="checkUnlocked">Dit si le joueur a le niveau et le local demandés par un produit.</param>
        public PlayerHardware(Wallet wallet, Func<ProductDefinition, RejectionReason> checkUnlocked)
        {
            _wallet = wallet;
            _checkUnlocked = checkUnlocked;
        }

        /// <summary>Second paramètre : l'objet concerné, ou null s'il y en a plusieurs ou aucun.</summary>
        public event Action<HardwareChange, IReadOnlyHardwareItem> Changed;

        public IReadOnlyList<IReadOnlyHardwareItem> Items => _items;
        public int CarriedCount => _items.Count(item => item.Place == ItemPlace.Carried);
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
            foreach (HardwareItem item in _items) if (item.Place == ItemPlace.Parcel) item.Place = ItemPlace.Carried;
            return Done(HardwareChange.PickedUp, null);
        }

        /// <summary>Pose et ouvre les cartons portés. Ceux qui ne trouvent pas de place restent dans les bras.</summary>
        public CommandResult UnpackCarried()
        {
            if (CarriedCount == 0) return Rejected(RejectionReason.HandsEmpty);
            int free = StorageSlots - _items.Count(item => item.Place == ItemPlace.Stored);
            if (free <= 0) return Rejected(RejectionReason.StorageFull);
            foreach (HardwareItem item in _items.Where(item => item.Place == ItemPlace.Carried).Take(free).ToArray()) item.Place = ItemPlace.Stored;
            return Done(HardwareChange.Unpacked, null);
        }

        /// <summary>Rend une pièce rangée contre son prix : une erreur d'achat ne bloque jamais la partie.</summary>
        public CommandResult ReturnToShop(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Stored);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            CommandResult refund = _wallet.Credit(item.Product.Price, TransactionReason.Refund);
            if (!refund.IsAccepted) return refund;
            _items.Remove(item);
            return Done(HardwareChange.Returned, item);
        }

        /// <summary>Monte une pièce rangée dans la machine.</summary>
        public CommandResult Install(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Stored);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            CommandResult result = _computer.Install(item);
            return result.IsAccepted ? Done(HardwareChange.Installed, item) : result;
        }

        /// <summary>Démonte une pièce, qui rejoint les pièces rangées. Toujours possible, même si l'armoire est pleine.</summary>
        public CommandResult RemoveComponent(ComponentCategory category)
        {
            CommandResult result = _computer.Remove(category, out HardwareItem item);
            if (!result.IsAccepted) return result;
            item.Place = ItemPlace.Stored;
            return Done(HardwareChange.Removed, item);
        }

        public CommandResult ConnectCable()
        {
            CommandResult result = _computer.ConnectNextCable();
            return result.IsAccepted ? Done(HardwareChange.CableConnected, null) : result;
        }

        public CommandResult ToggleComputer()
        {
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
                save.items.Add(new ItemSave { product = item.Product.Id, place = (int)item.Place, slot = item.ParcelSlot, secondsLeft = item.SecondsLeft });
            foreach (CableKind cable in new[] { CableKind.Motherboard, CableKind.Processor, CableKind.GraphicsCard })
                if (_computer.IsConnected(cable)) save.cables++;
            save.running = _computer.IsRunning;
            save.hasBuilt = HasBuiltComputer;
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
                    || place < ItemPlace.InTransit || place > ItemPlace.Installed) place = ItemPlace.Stored;

                HardwareItem item = Add(product, place == ItemPlace.Installed ? ItemPlace.Stored : place);
                item.ParcelSlot = slot;
                item.SecondsLeft = place == ItemPlace.InTransit ? Math.Max(0, Math.Min(DeliverySeconds, entry.secondsLeft)) : 0;
                if (place == ItemPlace.Installed) installed.Add(item);
            }
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                foreach (HardwareItem item in installed.Where(item => item.Product.Category == category)) _computer.Install(item);
            for (int i = 0; i < save.cables; i++) if (!_computer.ConnectNextCable().IsAccepted) break;
            if (save.running) _computer.Toggle();
            HasBuiltComputer = save.hasBuilt || _computer.IsRunning;
        }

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
