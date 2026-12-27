using System;

namespace AIIndustry.Core
{
    /// <summary>Version multijoueur : les demandes partent vers l'hôte, qui décide. Le résultat revient par les événements.</summary>
    public sealed class SharedGateway : SessionGateway
    {
        private readonly Action<IGameCommand> _send;

        public SharedGateway(GameSession session, PlayerId localPlayer, Action<IGameCommand> send) : base(session, localPlayer) => _send = send;

        public override void Send(IGameCommand command) => _send(command);
    }
}
