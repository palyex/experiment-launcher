namespace AIIndustry.Core
{
    /// <summary>
    /// Outil de test (panneau F1) : ajoute ou retire de l'argent. Refusé dans la version finale du jeu.
    /// </summary>
    public sealed class DebugAdjustMoneyCommand : IGameCommand
    {
        public DebugAdjustMoneyCommand(Money amount) => Amount = amount;

        public Money Amount { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (!session.AllowDebugCommands) return CommandResult.Rejected(RejectionReason.NotAllowed);
            return Amount.IsNegative
                ? sender.Wallet.Debit(-Amount, TransactionReason.Debug)
                : sender.Wallet.Credit(Amount, TransactionReason.Debug);
        }
    }

    /// <summary>Outil de test (panneau F1) : fait gagner un niveau. Refusé dans la version finale du jeu.</summary>
    public sealed class DebugLevelUpCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (!session.AllowDebugCommands) return CommandResult.Rejected(RejectionReason.NotAllowed);
            sender.Progress.Add(sender.Progress.ExperienceForNextLevel - sender.Progress.Experience);
            return CommandResult.Accepted;
        }
    }
}
