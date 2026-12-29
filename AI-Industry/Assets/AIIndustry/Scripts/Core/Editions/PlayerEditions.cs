using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerEditions
    {
        /// <summary>Numéro de son exemplaire de cette série, ou 0 s'il n'en a pas.</summary>
        int NumberOf(EditionDefinition edition);

        /// <summary>« None » si le joueur peut recevoir cet exemplaire maintenant, sinon ce qui l'empêche.</summary>
        CommandResult CanReceive(EditionDefinition edition, int number);
    }

    /// <summary>
    /// Séries limitées d'un joueur. Le numéro vient du compteur en ligne, commun à tous les joueurs : la partie vérifie le reste,
    /// et fait payer le bon prix.
    /// </summary>
    public sealed class PlayerEditions : IReadOnlyPlayerEditions
    {
        private readonly Wallet _wallet;
        private readonly PlayerHardware _hardware;
        private readonly Dictionary<string, int> _numbers = new Dictionary<string, int>();

        public PlayerEditions(Wallet wallet, PlayerHardware hardware)
        {
            _wallet = wallet;
            _hardware = hardware;
        }

        public int NumberOf(EditionDefinition edition) => _numbers.TryGetValue(edition.Id, out int number) ? number : 0;

        public CommandResult CanReceive(EditionDefinition edition, int number)
        {
            if (edition == null || number < 1 || number > edition.Copies) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (NumberOf(edition) > 0) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (!_hardware.HasRoom) return CommandResult.Rejected(RejectionReason.TooManyComputers);
            return edition.PriceOf(number) > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        internal CommandResult Receive(EditionDefinition edition, int number)
        {
            CommandResult result = CanReceive(edition, number);
            if (!result.IsAccepted) return result;
            Money price = edition.PriceOf(number);
            if (price > Money.Zero) result = _wallet.Debit(price, TransactionReason.Purchase);
            if (!result.IsAccepted) return result;
            _numbers[edition.Id] = number;
            return _hardware.Deliver(edition);
        }

        /// <summary>Changer de région fait tout recommencer, mais un exemplaire numéroté reste à son propriétaire.</summary>
        internal void Redeliver()
        {
            foreach (EditionDefinition edition in EditionCatalog.All)
                if (NumberOf(edition) > 0 && !_hardware.Has(edition)) _hardware.Deliver(edition);
        }

        internal List<EditionSave> CreateSave()
        {
            var save = new List<EditionSave>();
            foreach (EditionDefinition edition in EditionCatalog.All)
                if (edition != EditionCatalog.Jojo && NumberOf(edition) > 0) save.Add(new EditionSave { id = edition.Id, number = NumberOf(edition) });
            return save;
        }

        /// <param name="jojo">Numéro du premier PC exclusif, écrit à part depuis la 0.19.</param>
        internal void Restore(int jojo, IEnumerable<EditionSave> others)
        {
            Restore(EditionCatalog.Jojo, jojo);
            if (others != null)
                foreach (EditionSave other in others) Restore(EditionCatalog.Find(other.id), other.number);
            Redeliver();
        }

        private void Restore(EditionDefinition edition, int number)
        {
            if (edition != null && number > 0) _numbers[edition.Id] = Math.Min(edition.Copies, number);
        }
    }
}
