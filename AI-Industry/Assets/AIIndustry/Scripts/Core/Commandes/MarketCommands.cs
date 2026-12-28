namespace AIIndustry.Core
{
    /// <summary>Mettre un PC en vente d'occasion, ou changer le prix de son annonce.</summary>
    public sealed class ListComputerCommand : IGameCommand
    {
        public ListComputerCommand(int computerId, AskingPrice asking)
        {
            ComputerId = computerId;
            Asking = asking;
        }

        public int ComputerId { get; }
        public AskingPrice Asking { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Market.List(ComputerId, Asking);
    }

    /// <summary>Retirer une annonce.</summary>
    public sealed class WithdrawListingCommand : IGameCommand
    {
        public WithdrawListingCommand(int computerId) => ComputerId = computerId;

        public int ComputerId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Market.Withdraw(ComputerId);
    }

    /// <summary>Vendre le PC à cet acheteur.</summary>
    public sealed class AcceptOfferCommand : IGameCommand
    {
        public AcceptOfferCommand(int offerId) => OfferId = offerId;

        public int OfferId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Market.Accept(OfferId);
    }

    /// <summary>Refuser l'offre d'un acheteur.</summary>
    public sealed class DeclineOfferCommand : IGameCommand
    {
        public DeclineOfferCommand(int offerId) => OfferId = offerId;

        public int OfferId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Market.Decline(OfferId);
    }

    /// <summary>Demander un meilleur prix à un acheteur.</summary>
    public sealed class NegotiateOfferCommand : IGameCommand
    {
        public NegotiateOfferCommand(int offerId) => OfferId = offerId;

        public int OfferId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Market.Negotiate(OfferId);
    }
}
