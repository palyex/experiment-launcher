namespace AIIndustry.Core
{
    /// <summary>Version solo : exécute les demandes directement dans la session locale.</summary>
    public sealed class LocalGameGateway : SessionGateway
    {
        private readonly GameSession _session;

        public LocalGameGateway(GameSession session, PlayerId localPlayer) : base(session, localPlayer) => _session = session;

        public override void Send(IGameCommand command)
        {
            CommandResult result = _session.Execute(LocalPlayer, command);
            if (!result.IsAccepted) Reject(result.Reason);
        }
    }
}
