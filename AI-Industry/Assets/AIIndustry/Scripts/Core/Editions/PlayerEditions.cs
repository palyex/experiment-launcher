using System;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerEditions
    {
        /// <summary>Numéro de son exemplaire du PC jojolebg35120, ou 0 s'il n'en a pas.</summary>
        int JojoNumber { get; }

        /// <summary>« None » si le joueur peut recevoir cet exemplaire maintenant, sinon ce qui l'empêche.</summary>
        CommandResult CanReceive(int number);
    }

    /// <summary>
    /// Séries limitées d'un joueur. Le numéro vient du compteur en ligne, commun à tous les joueurs : la partie vérifie le reste,
    /// et fait payer le bon prix.
    /// </summary>
    public sealed class PlayerEditions : IReadOnlyPlayerEditions
    {
        private readonly Wallet _wallet;
        private readonly PlayerHardware _hardware;

        public PlayerEditions(Wallet wallet, PlayerHardware hardware)
        {
            _wallet = wallet;
            _hardware = hardware;
        }

        public int JojoNumber { get; private set; }

        public CommandResult CanReceive(int number)
        {
            EditionDefinition edition = EditionCatalog.Jojo;
            if (number < 1 || number > edition.Copies) return CommandResult.Rejected(RejectionReason.UnknownProduct);
            if (JojoNumber > 0) return CommandResult.Rejected(RejectionReason.AlreadyOwned);
            if (!_hardware.HasRoom) return CommandResult.Rejected(RejectionReason.TooManyComputers);
            return edition.PriceOf(number) > _wallet.Balance ? CommandResult.Rejected(RejectionReason.NotEnoughMoney) : CommandResult.Accepted;
        }

        internal CommandResult Receive(int number)
        {
            CommandResult result = CanReceive(number);
            if (!result.IsAccepted) return result;
            Money price = EditionCatalog.Jojo.PriceOf(number);
            if (price > Money.Zero) result = _wallet.Debit(price, TransactionReason.Purchase);
            if (!result.IsAccepted) return result;
            JojoNumber = number;
            return _hardware.Deliver(EditionCatalog.Jojo);
        }

        /// <summary>Changer de région fait tout recommencer, mais un exemplaire numéroté reste à son propriétaire.</summary>
        internal void Redeliver()
        {
            if (JojoNumber > 0 && !_hardware.Has(EditionCatalog.Jojo)) _hardware.Deliver(EditionCatalog.Jojo);
        }

        internal void Restore(int number)
        {
            JojoNumber = Math.Max(0, Math.Min(EditionCatalog.Jojo.Copies, number));
            Redeliver();
        }
    }
}
