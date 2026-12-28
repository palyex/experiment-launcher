namespace AIIndustry.Core
{
    /// <summary>Ce que montre l'écran rond d'une pompe de watercooling.</summary>
    public enum ScreenFace
    {
        Temperature = 0,
        Compute,
        Clock,
        /// <summary>Nom et version de l'IA.</summary>
        Model,
        Income,
        Waves,
        Bars,
        /// <summary>Deux yeux qui clignent.</summary>
        Eyes
    }

    /// <summary>Couleur de cet écran.</summary>
    public enum ScreenTint { Ice = 0, Blue, Violet, Pink, Red, Orange, Green, White }

    /// <summary>Choisir ce que montre l'écran du watercooling d'un PC, et sa couleur.</summary>
    public sealed class SetScreenCommand : IGameCommand
    {
        public SetScreenCommand(int computerId, ScreenFace face, ScreenTint tint)
        {
            ComputerId = computerId;
            Face = face;
            Tint = tint;
        }

        public int ComputerId { get; }
        public ScreenFace Face { get; }
        public ScreenTint Tint { get; }
        public CommandResult Execute(GameSession session, PlayerProfile sender) => sender.Hardware.SetScreen(ComputerId, Face, Tint);
    }
}
