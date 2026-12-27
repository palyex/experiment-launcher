namespace AIIndustry.Core
{
    /// <summary>Allumer ou éteindre un appareil. Seul le propriétaire de l'espace en a le droit.</summary>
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
            return SpaceOwner == sender.Id
                ? sender.ToggleDevice(DeviceId)
                : CommandResult.Rejected(RejectionReason.NotAllowed);
        }
    }
}
