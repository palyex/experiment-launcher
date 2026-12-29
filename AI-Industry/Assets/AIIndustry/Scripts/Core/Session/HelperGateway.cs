using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Passerelle d'un visiteur : il voit tout ce qui se passe chez son ami. Ce qu'il demande est fait pour cet ami,
    /// si celui-ci l'y a autorisé.
    /// </summary>
    public sealed class HelperGateway : IGameGateway
    {
        private readonly IGameGateway _gateway;

        private readonly PlayerId _owner;

        public HelperGateway(IGameGateway gateway, PlayerId owner)
        {
            _gateway = gateway;
            _owner = owner;
        }

        public event Action<MoneyChanged> MoneyChanged { add => _gateway.MoneyChanged += value; remove => _gateway.MoneyChanged -= value; }
        public event Action<DeviceChanged> DeviceChanged { add => _gateway.DeviceChanged += value; remove => _gateway.DeviceChanged -= value; }
        public event Action<HardwareChanged> HardwareChanged { add => _gateway.HardwareChanged += value; remove => _gateway.HardwareChanged -= value; }
        public event Action<LabChanged> LabChanged { add => _gateway.LabChanged += value; remove => _gateway.LabChanged -= value; }
        public event Action<ProgressChanged> ProgressChanged { add => _gateway.ProgressChanged += value; remove => _gateway.ProgressChanged -= value; }
        public event Action<EnergyChanged> EnergyChanged { add => _gateway.EnergyChanged += value; remove => _gateway.EnergyChanged -= value; }
        public event Action<PremisesChanged> PremisesChanged { add => _gateway.PremisesChanged += value; remove => _gateway.PremisesChanged -= value; }
        public event Action<ClientsChanged> ClientsChanged { add => _gateway.ClientsChanged += value; remove => _gateway.ClientsChanged -= value; }
        public event Action<MarketChanged> MarketChanged { add => _gateway.MarketChanged += value; remove => _gateway.MarketChanged -= value; }
        public event Action<ShowcaseChanged> ShowcaseChanged { add => _gateway.ShowcaseChanged += value; remove => _gateway.ShowcaseChanged -= value; }
        public event Action<StaffChanged> StaffChanged { add => _gateway.StaffChanged += value; remove => _gateway.StaffChanged -= value; }
        public event Action<StyleChanged> StyleChanged { add => _gateway.StyleChanged += value; remove => _gateway.StyleChanged -= value; }
        public event Action<BonusReceived> BonusReceived { add => _gateway.BonusReceived += value; remove => _gateway.BonusReceived -= value; }
        public event Action<LookChanged> LookChanged { add => _gateway.LookChanged += value; remove => _gateway.LookChanged -= value; }
        public event Action<RideChanged> RideChanged { add => _gateway.RideChanged += value; remove => _gateway.RideChanged -= value; }
        public event Action<AccessChanged> AccessChanged { add => _gateway.AccessChanged += value; remove => _gateway.AccessChanged -= value; }
        public event Action<Weather> WeatherChanged { add => _gateway.WeatherChanged += value; remove => _gateway.WeatherChanged -= value; }
        public event Action<RejectionReason> CommandRejected { add => _gateway.CommandRejected += value; remove => _gateway.CommandRejected -= value; }

        public PlayerId LocalPlayer => _gateway.LocalPlayer;
        public IReadOnlyWorld World => _gateway.World;
        public IReadOnlyRideBook Rides => _gateway.Rides;
        public bool AllowDebugCommands => false;

        public bool TryGetProfile(PlayerId id, out IReadOnlyPlayerProfile profile) => _gateway.TryGetProfile(id, out profile);
        public Work WorkOf(PlayerId player) => _gateway.WorkOf(player);

        public void Send(IGameCommand command)
        {
            if (command is ToggleDeviceCommand) _gateway.Send(command); // une porte s'ouvre sans autorisation ; la partie refuse le reste
            else if (ActForCommand.CanAsk(command)) _gateway.Send(new ActForCommand(_owner, command));
        }
    }
}
