namespace AIIndustry.Core
{
    /// <summary>Ouvrir la caisse du jour.</summary>
    public sealed class OpenCrateCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Bonus.OpenCrate();
    }

    /// <summary>Utiliser un code bonus.</summary>
    public sealed class UseCodeCommand : IGameCommand
    {
        public UseCodeCommand(string code) => Code = code;

        public string Code { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Bonus.UseCode(Code);
    }
}
