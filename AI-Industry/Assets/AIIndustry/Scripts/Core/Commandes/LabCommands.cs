namespace AIIndustry.Core
{
    /// <summary>Lancer l'entraînement d'une nouvelle IA.</summary>
    public sealed class TrainModelCommand : IGameCommand
    {
        public TrainModelCommand(string name, AiKind kind, AiSize size, AiData data)
        {
            Name = name;
            Kind = kind;
            Size = size;
            Data = data;
        }

        public string Name { get; }
        public AiKind Kind { get; }
        public AiSize Size { get; }
        public AiData Data { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Train(Name, Kind, Size, Data);
    }

    /// <summary>Abandonner l'entraînement en cours.</summary>
    public sealed class CancelTrainingCommand : IGameCommand
    {
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.Cancel();
    }

    /// <summary>Mettre une IA en ligne, ou la retirer.</summary>
    public sealed class PublishModelCommand : IGameCommand
    {
        public PublishModelCommand(string name, bool published)
        {
            Name = name;
            Published = published;
        }

        public string Name { get; }
        public bool Published { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Lab.SetPublished(Name, Published);
    }
}
