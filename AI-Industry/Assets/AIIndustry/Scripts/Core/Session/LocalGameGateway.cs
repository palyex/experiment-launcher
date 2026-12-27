using System;

namespace AIIndustry.Core
{
    /// <summary>
    /// Version solo : exécute les commandes directement dans la session locale.
    /// La Phase 6 ajoutera une version réseau qui les enverra à l'hôte.
    /// </summary>
    public sealed class LocalGameGateway : IGameGateway
    {
        private readonly GameSession _session;

        public LocalGameGateway(GameSession session, PlayerId localPlayer)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            LocalPlayer = localPlayer;
            _session.MoneyChanged += change => MoneyChanged?.Invoke(change);
            _session.DeviceChanged += change => DeviceChanged?.Invoke(change);
            _session.HardwareChanged += change => HardwareChanged?.Invoke(change);
            _session.LabChanged += change => LabChanged?.Invoke(change);
            _session.ProgressChanged += change => ProgressChanged?.Invoke(change);
            _session.EnergyChanged += change => EnergyChanged?.Invoke(change);
            _session.PremisesChanged += change => PremisesChanged?.Invoke(change);
            _session.WeatherChanged += weather => WeatherChanged?.Invoke(weather);
        }

        public event Action<MoneyChanged> MoneyChanged;
        public event Action<DeviceChanged> DeviceChanged;
        public event Action<HardwareChanged> HardwareChanged;
        public event Action<LabChanged> LabChanged;
        public event Action<ProgressChanged> ProgressChanged;
        public event Action<EnergyChanged> EnergyChanged;
        public event Action<PremisesChanged> PremisesChanged;
        public event Action<Weather> WeatherChanged;
        public event Action<RejectionReason> CommandRejected;

        public PlayerId LocalPlayer { get; }
        public IReadOnlyWorld World => _session.World;
        public bool AllowDebugCommands => _session.AllowDebugCommands;

        public bool TryGetProfile(PlayerId id, out IReadOnlyPlayerProfile profile)
        {
            bool found = _session.TryGetPlayer(id, out PlayerProfile player);
            profile = player;
            return found;
        }

        public void Send(IGameCommand command)
        {
            CommandResult result = _session.Execute(LocalPlayer, command);
            if (!result.IsAccepted) CommandRejected?.Invoke(result.Reason);
        }
    }
}
