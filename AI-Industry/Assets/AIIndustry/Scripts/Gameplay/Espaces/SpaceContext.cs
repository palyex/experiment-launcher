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
            Hardware = IsGuest ? profile.Hardware.HandsOf(gateway.LocalPlayer) : profile.Hardware;
        }

        public PlayerId Owner { get; }
        public IReadOnlyPlayerProfile Profile { get; }
        public IGameGateway Gateway { get; }
        public NotificationChannel Notifications { get; }
        public ScreenChannel Screens { get; }
        public PlayerSpaceView Space { get; }

        /// <summary>Vrai si le joueur de cet ordinateur n'est pas chez lui.</summary>
        public bool IsGuest => Owner != Gateway.LocalPlayer;

        /// <summary>Matériel du propriétaire, avec les mains du joueur de cet ordinateur.</summary>
        public IReadOnlyPlayerHardware Hardware { get; }
    }
}
