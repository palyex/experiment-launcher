namespace AIIndustry.Core
{
    /// <summary>Créer son IA. Chaque joueur n'en a qu'une.</summary>
    public sealed class CreateModelCommand : IGameCommand
    {
        public CreateModelCommand(string name, AiKind kind)
        {
            Name = name;
            Kind = kind;
        }

        public string Name { get; }
        public AiKind Kind { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Create(Name, Kind);
    }

    public sealed class RenameModelCommand : IGameCommand
    {
        public RenameModelCommand(string name) => Name = name;

        public string Name { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Rename(Name);
    }

    /// <summary>Changer l'apparence et le caractère de son IA.</summary>
    public sealed class DressModelCommand : IGameCommand
    {
        public DressModelCommand(AiLook look) => Look = look;

        public AiLook Look { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Dress(Look);
    }

    /// <summary>Entraîner la version suivante.</summary>
    public sealed class TrainVersionCommand : IGameCommand
    {
        public TrainVersionCommand(AiData data) => Data = data;

        public AiData Data { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Train(Data);
    }

    /// <summary>Abandonner l'entraînement en cours.</summary>
    public sealed class CancelTrainingCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Cancel();
    }

    /// <summary>Faire passer le test à la version entraînée, pour la mettre en service.</summary>
    public sealed class TestVersionCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Test();
    }
}
