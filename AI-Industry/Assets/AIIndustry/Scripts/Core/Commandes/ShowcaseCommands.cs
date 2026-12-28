namespace AIIndustry.Core
{
    /// <summary>Faire poser une vitrine par le menuisier.</summary>
    public sealed class OrderShowcaseCommand : IGameCommand
    {
        public OrderShowcaseCommand(string spotId, ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back)
        {
            SpotId = spotId;
            Finish = finish;
            Light = light;
            Back = back;
        }

        public string SpotId { get; }
        public ShowcaseFinish Finish { get; }
        public ShowcaseLight Light { get; }
        public ShowcaseBack Back { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Showcases.Order(SpotId, Finish, Light, Back);
    }

    /// <summary>Changer l'apparence d'une vitrine posée.</summary>
    public sealed class CustomizeShowcaseCommand : IGameCommand
    {
        public CustomizeShowcaseCommand(string spotId, ShowcaseFinish finish, ShowcaseLight light, ShowcaseBack back)
        {
            SpotId = spotId;
            Finish = finish;
            Light = light;
            Back = back;
        }

        public string SpotId { get; }
        public ShowcaseFinish Finish { get; }
        public ShowcaseLight Light { get; }
        public ShowcaseBack Back { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Showcases.Customize(SpotId, Finish, Light, Back);
    }
}
