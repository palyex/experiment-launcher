namespace AIIndustry.Core
{
    /// <summary>Acheter le local suivant et y déménager. Le prix et le local viennent de la partie, jamais du joueur.</summary>
    public sealed class MoveCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Move();
    }
}
