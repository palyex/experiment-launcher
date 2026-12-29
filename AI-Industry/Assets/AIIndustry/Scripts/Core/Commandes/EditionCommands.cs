namespace AIIndustry.Core
{
    /// <summary>Recevoir l'exemplaire que le compteur en ligne vient de réserver.</summary>
    public sealed class ReceiveEditionCommand : IGameCommand
    {
        public ReceiveEditionCommand(string edition, int number)
        {
            Edition = edition;
            Number = number;
        }

        public string Edition { get; }
        public int Number { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Editions.Receive(EditionCatalog.Find(Edition), Number);
    }

    /// <summary>Ouvrir le panneau admin : le service en ligne vient d'accepter le code.</summary>
    public sealed class UnlockAdminCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            sender.IsAdmin = true;
            sender.Bonus.Tell(new BonusGift(BonusKind.Admin));
            return CommandResult.Accepted;
        }
    }
}
