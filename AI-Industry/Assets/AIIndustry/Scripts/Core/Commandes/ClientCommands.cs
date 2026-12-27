namespace AIIndustry.Core
{
    /// <summary>Accepter la demande d'un client.</summary>
    public sealed class AcceptContractCommand : IGameCommand
    {
        public AcceptContractCommand(string clientId) => ClientId = clientId;

        public string ClientId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Clients.Accept(ClientId);
    }

    /// <summary>Renoncer au contrat en cours. Les clients font alors un peu moins confiance au joueur.</summary>
    public sealed class AbandonContractCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Clients.Abandon();
    }
}
