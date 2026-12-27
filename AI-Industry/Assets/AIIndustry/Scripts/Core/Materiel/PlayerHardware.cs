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
        Unpacked,
        Stored,
        Taken,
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

        /// <summary>Objet dans les mains, ou null.</summary>
        IReadOnlyHardwareItem Carried { get; }
        IReadOnlyComputerBuild Computer { get; }
    }

    /// <summary>
    /// Tout le matériel d'un joueur : commandes, cartons, mains, rangement et machine de l'établi.
    /// </summary>
    public sealed class PlayerHardware : IReadOnlyPlayerHardware
    {
        public const int ParcelSlots = 9;
        public const int StorageSlots = 16;
        public const double DeliverySeconds = 8;

        private readonly Wallet _wallet;
        private readonly List<HardwareItem> _items = new List<HardwareItem>();
        private readonly ComputerBuild _computer = new ComputerBuild();
        private int _nextId = 1;

        public PlayerHardware(Wallet wallet) => _wallet = wallet;

        /// <summary>Second paramètre : l'objet concerné, ou null pour les câbles et la mise en marche.</summary>
        public event Action<HardwareChange, IReadOnlyHardwareItem> Changed;

        public IReadOnlyList<IReadOnlyHardwareItem> Items => _items;
        public IReadOnlyHardwareItem Carried => CarriedItem;
        public IReadOnlyComputerBuild Computer => _computer;

        private HardwareItem CarriedItem => _items.Find(item => item.Place == ItemPlace.Carried);

        public CommandResult Order(string productId)
        {
            if (!ProductCatalog.TryGet(productId, out ProductDefinition product)) return Rejected(RejectionReason.UnknownProduct);
            int slot = FreeParcelSlot();
            if (slot < 0) return Rejected(RejectionReason.TooManyParcels);
            CommandResult payment = _wallet.Debit(product.Price, TransactionReason.Purchase);
            if (!payment.IsAccepted) return payment;

            HardwareItem item = Add(product, ItemPlace.InTransit);
            item.ParcelSlot = slot;
            item.SecondsLeft = DeliverySeconds;
            return Done(HardwareChange.Ordered, item);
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

        public CommandResult Unpack(int itemId) => TakeInHands(itemId, ItemPlace.Parcel, HardwareChange.Unpacked);

        public CommandResult TakeStored(int itemId) => TakeInHands(itemId, ItemPlace.Stored, HardwareChange.Taken);

        public CommandResult StoreCarried()
        {
            HardwareItem item = CarriedItem;
            if (item == null) return Rejected(RejectionReason.HandsEmpty);
            if (_items.Count(other => other.Place == ItemPlace.Stored) >= StorageSlots) return Rejected(RejectionReason.StorageFull);
            item.Place = ItemPlace.Stored;
            return Done(HardwareChange.Stored, item);
        }

        /// <summary>
        /// Rend un composant rangé contre son prix. Remboursement complet tant que le jeu n'offre aucun
        /// autre revenu : une erreur d'achat bloquerait la partie.
        /// </summary>
        public CommandResult ReturnToShop(int itemId)
        {
            HardwareItem item = Find(itemId, ItemPlace.Stored);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            CommandResult refund = _wallet.Credit(item.Product.Price, TransactionReason.Refund);
            if (!refund.IsAccepted) return refund;
            _items.Remove(item);
            return Done(HardwareChange.Returned, item);
        }

        public CommandResult InstallCarried()
        {
            HardwareItem item = CarriedItem;
            if (item == null) return Rejected(RejectionReason.HandsEmpty);
            CommandResult result = _computer.Install(item);
            return result.IsAccepted ? Done(HardwareChange.Installed, item) : result;
        }

        public CommandResult RemoveComponent(ComponentCategory category)
        {
            if (CarriedItem != null) return Rejected(RejectionReason.HandsFull);
            CommandResult result = _computer.Remove(category, out HardwareItem item);
            if (!result.IsAccepted) return result;
            item.Place = ItemPlace.Carried;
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
            return result.IsAccepted ? Done(_computer.IsRunning ? HardwareChange.Started : HardwareChange.Stopped, null) : result;
        }

        internal HardwareSave CreateSave()
        {
            var save = new HardwareSave();
            foreach (HardwareItem item in _items)
                save.items.Add(new ItemSave { product = item.Product.Id, place = (int)item.Place, slot = item.ParcelSlot, secondsLeft = item.SecondsLeft });
            foreach (CableKind cable in new[] { CableKind.Motherboard, CableKind.Processor, CableKind.GraphicsCard })
                if (_computer.IsConnected(cable)) save.cables++;
            save.running = _computer.IsRunning;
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
                    || place == ItemPlace.Carried && CarriedItem != null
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
        }

        private HardwareItem Add(ProductDefinition product, ItemPlace place)
        {
            var item = new HardwareItem(_nextId++, product, place);
            _items.Add(item);
            return item;
        }

        private CommandResult TakeInHands(int itemId, ItemPlace from, HardwareChange change)
        {
            HardwareItem item = Find(itemId, from);
            if (item == null) return Rejected(RejectionReason.UnknownItem);
            if (CarriedItem != null) return Rejected(RejectionReason.HandsFull);
            item.Place = ItemPlace.Carried;
            return Done(change, item);
        }

        private HardwareItem Find(int itemId, ItemPlace place) => _items.Find(item => item.Id == itemId && item.Place == place);

        private int FreeParcelSlot(int preferred = 0)
        {
            bool IsFree(int slot) => !_items.Exists(item => item.ParcelSlot == slot && (item.Place == ItemPlace.InTransit || item.Place == ItemPlace.Parcel));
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
