namespace AIIndustry.Core
{
    /// <summary>Allumer ou éteindre un appareil. Seul le propriétaire en a le droit, sauf pour les portes : un voisin peut entrer.</summary>
    public sealed class ToggleDeviceCommand : IGameCommand
    {
        public ToggleDeviceCommand(PlayerId spaceOwner, string deviceId)
        {
            SpaceOwner = spaceOwner;
            DeviceId = deviceId;
        }

        public PlayerId SpaceOwner { get; }
        public string DeviceId { get; }

        public CommandResult Execute(GameSession session, PlayerProfile sender)
        {
            if (SpaceOwner == sender.Id) return sender.ToggleDevice(DeviceId);
            return EnergyCatalog.IsDoor(DeviceId) && session.TryGetPlayer(SpaceOwner, out PlayerProfile owner)
                ? owner.ToggleDevice(DeviceId)
                : CommandResult.Rejected(RejectionReason.NotAllowed);
        }
    }
}
