namespace AIIndustry.Core
{
    /// <summary>Acheter un style et le poser.</summary>
    public sealed class BuyStyleCommand : IGameCommand
    {
        public BuyStyleCommand(string styleId) => StyleId = styleId;

        public string StyleId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Style.Buy(StyleId);
    }

    /// <summary>Poser un style déjà acheté, ou revenir à l'aspect d'origine avec un identifiant null.</summary>
    public sealed class ApplyStyleCommand : IGameCommand
    {
        public ApplyStyleCommand(StyleTarget target, string styleId)
        {
            Target = target;
            StyleId = styleId;
        }

        public StyleTarget Target { get; }
        public string StyleId { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Style.Apply(Target, StyleId);
    }
}
