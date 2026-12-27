namespace AIIndustry.Core
{
    /// <summary>Donner de l'argent à un ami de la même partie.</summary>
    public sealed class GiveMoneyCommand : IGameCommand
    {
        /// <summary>Sans ce niveau, un joueur pourrait se créer de faux amis pour encaisser leur capital de départ.</summary>
        public const int RequiredLevel = 3;

        public GiveMoneyCommand(PlayerId receiver, Money amount)
        {
            Receiver = receiver;
            Amount = amount;
        }

        public PlayerId Receiver { get; }
        public Money Amount { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (Receiver == sender.Id || !session.TryGetPlayer(Receiver, out PlayerProfile receiver)) return CommandResult.Rejected(RejectionReason.UnknownPlayer);
            if (sender.Progress.Level < RequiredLevel) return CommandResult.Rejected(RejectionReason.LevelTooLow);
            if (Amount.IsPositive && Amount.Cents > long.MaxValue / 2 - receiver.Wallet.Balance.Cents) return CommandResult.Rejected(RejectionReason.InvalidAmount);
            CommandResult result = sender.Wallet.Debit(Amount, TransactionReason.Gift);
            if (result.IsAccepted) receiver.Wallet.Credit(Amount, TransactionReason.Gift);
            return result;
        }
    }
}
