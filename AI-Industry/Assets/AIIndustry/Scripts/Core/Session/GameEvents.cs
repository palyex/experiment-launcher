namespace AIIndustry.Core
{
    public readonly struct MoneyChanged
    {
        public MoneyChanged(PlayerId player, Transaction transaction)
        {
            Player = player;
            Transaction = transaction;
        }

        public PlayerId Player { get; }
        public Transaction Transaction { get; }
    }

    public readonly struct DeviceChanged
    {
        public DeviceChanged(PlayerId owner, string deviceId, DeviceState state)
        {
            Owner = owner;
            DeviceId = deviceId;
            State = state;
        }

        public PlayerId Owner { get; }
        public string DeviceId { get; }
        public DeviceState State { get; }
    }
}
