using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerAvatar
    {
        AvatarItem Current(AvatarSlot slot);
        bool Owns(AvatarItem item);
        CommandResult CanBuy(AvatarItem item);
    }

    /// <summary>Apparence d'un joueur. Un vêtement acheté reste dans son armoire.</summary>
    public sealed class PlayerAvatar : IReadOnlyPlayerAvatar
    {
        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly HashSet<AvatarItem> _owned = new HashSet<AvatarItem>();
        private readonly Dictionary<AvatarSlot, AvatarItem> _current = new Dictionary<AvatarSlot, AvatarItem>();

        public PlayerAvatar(Wallet wallet, PlayerProgress progress)
        {
            _wallet = wallet;
            _progress = progress;
        }

        public event Action Changed;

        public AvatarItem Current(AvatarSlot slot) => _current.TryGetValue(slot, out AvatarItem item) ? item : AvatarCatalog.Default(slot);
        public bool Owns(AvatarItem item) => item != null && (!item.Price.IsPositive || _owned.Contains(item));

        public CommandResult CanBuy(AvatarItem item)
        {
            if (item == null) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (Owns(item)) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (item.RequiredLevel > _progress.Level) return CommandResult.Rejected(RejectionReason.LevelTooLow);
            return item.Price > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        /// <summary>Porte un vêtement, en l'achetant s'il n'est pas encore au joueur.</summary>
        internal CommandResult Wear(string id)
        {
            AvatarItem item = AvatarCatalog.Find(id);
            if (!Owns(item))
            {
                CommandResult result = CanBuy(item);
                if (result.IsAccepted) result = _wallet.Debit(item.Price, TransactionReason.Clothes);
                if (!result.IsAccepted) return result;
                _owned.Add(item);
            }
            _current[item.Slot] = item;
            Changed?.Invoke();
            return CommandResult.Accepted;
        }

        /// <summary>Vêtement reçu en cadeau.</summary>
        internal void Offer(string id)
        {
            if (AvatarCatalog.Find(id) is AvatarItem item) _owned.Add(item);
        }

        internal AvatarSave CreateSave() => new AvatarSave { owned = _owned.Select(item => item.Id).ToList(), current = _current.Values.Select(item => item.Id).ToList() };

        internal void Restore(AvatarSave save)
        {
            foreach (string id in save?.owned ?? new List<string>())
                if (AvatarCatalog.Find(id) is AvatarItem item) _owned.Add(item);
            foreach (string id in save?.current ?? new List<string>())
                if (AvatarCatalog.Find(id) is AvatarItem item && Owns(item)) _current[item.Slot] = item;
        }
    }
}
