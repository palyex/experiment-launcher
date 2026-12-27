using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce que reçoivent les objets d'un espace pour fonctionner.</summary>
    public sealed class SpaceContext
    {
        public SpaceContext(PlayerId owner, IReadOnlyPlayerProfile profile, IGameGateway gateway,
            NotificationChannel notifications, ScreenChannel screens, PlayerSpaceView space)
        {
            Owner = owner;
            Profile = profile;
            Gateway = gateway;
            Notifications = notifications;
            Screens = screens;
            Space = space;
        }

        public PlayerId Owner { get; }
        public IReadOnlyPlayerProfile Profile { get; }
        public IGameGateway Gateway { get; }
        public NotificationChannel Notifications { get; }
        public ScreenChannel Screens { get; }
        public PlayerSpaceView Space { get; }
    }
}
