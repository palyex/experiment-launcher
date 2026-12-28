using System;

namespace AIIndustry.Core
{
    /// <summary>Outil de test (panneau F1) : avance l'heure. Réservé au panneau admin dans la version finale du jeu.</summary>
    public sealed class DebugSkipHoursCommand : IGameCommand
    {
        public DebugSkipHoursCommand(double hours) => Hours = hours;

        public double Hours { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (!session.CanDebug(sender) || !(Hours > 0 && Hours <= 24)) return CommandResult.Rejected(RejectionReason.NotAllowed);
            session.World.Skip(Hours);
            return CommandResult.Accepted;
        }
    }

    /// <summary>Outil de test (panneau F1) : choisit le temps qu'il fait. Réservé au panneau admin dans la version finale du jeu.</summary>
    public sealed class DebugWeatherCommand : IGameCommand
    {
        private const double Hours = 4;

        public DebugWeatherCommand(Weather weather) => Weather = weather;

        public Weather Weather { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (!session.CanDebug(sender) || !Enum.IsDefined(typeof(Weather), Weather)) return CommandResult.Rejected(RejectionReason.NotAllowed);
            session.World.SetWeather(Weather, Hours);
            return CommandResult.Accepted;
        }
    }
}
