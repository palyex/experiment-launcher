using System;

namespace AIIndustry.Core
{
    /// <summary>Passerelle branchée sur une session : elle en relaie les événements au joueur local. Reste à dire où vont ses demandes.</summary>
    public abstract class SessionGateway : IGameGateway, IDisposable
    {
        private readonly GameSession _session;

        protected SessionGateway(GameSession session, PlayerId localPlayer)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            LocalPlayer = localPlayer;
            _session.MoneyChanged += OnMoney;
            _session.DeviceChanged += OnDevice;
            _session.HardwareChanged += OnHardware;
            _session.LabChanged += OnLab;
            _session.ProgressChanged += OnProgress;
            _session.EnergyChanged += OnEnergy;
            _session.PremisesChanged += OnPremises;
            _session.ClientsChanged += OnClients;
            _session.MarketChanged += OnMarket;
            _session.StaffChanged += OnStaff;
            _session.ShowcaseChanged += OnShowcase;
            _session.StyleChanged += OnStyle;
            _session.LookChanged += OnLook;
            _session.BonusReceived += OnBonus;
            _session.RideChanged += OnRide;
            _session.AccessChanged += OnAccess;
            _session.WeatherChanged += OnWeather;
        }

        public event Action<MoneyChanged> MoneyChanged;
        public event Action<DeviceChanged> DeviceChanged;
        public event Action<HardwareChanged> HardwareChanged;
        public event Action<LabChanged> LabChanged;
        public event Action<ProgressChanged> ProgressChanged;
        public event Action<EnergyChanged> EnergyChanged;
        public event Action<PremisesChanged> PremisesChanged;
        public event Action<ClientsChanged> ClientsChanged;
        public event Action<MarketChanged> MarketChanged;
        public event Action<StaffChanged> StaffChanged;
        public event Action<ShowcaseChanged> ShowcaseChanged;
        public event Action<StyleChanged> StyleChanged;
        public event Action<LookChanged> LookChanged;
        public event Action<BonusReceived> BonusReceived;
        public event Action<RideChanged> RideChanged;
        public event Action<AccessChanged> AccessChanged;
        public event Action<Weather> WeatherChanged;
        public event Action<RejectionReason> CommandRejected;

        public PlayerId LocalPlayer { get; }
        public IReadOnlyWorld World => _session.World;
        public IReadOnlyRideBook Rides => _session.Rides;
        public bool AllowDebugCommands => _session.AllowDebugCommands;
        public Work WorkOf(PlayerId player) => _session.WorkOf(player);

        public bool TryGetProfile(PlayerId id, out IReadOnlyPlayerProfile profile)
        {
            bool found = _session.TryGetPlayer(id, out PlayerProfile player);
            profile = player;
            return found;
        }

        public abstract void Send(IGameCommand command);

        /// <summary>Annonce au joueur que sa demande est refusée.</summary>
        public void Reject(RejectionReason reason) => CommandRejected?.Invoke(reason);

        /// <summary>Se détache de la session, qui peut continuer sans cette passerelle (changement de scène en multijoueur).</summary>
        public void Dispose()
        {
            _session.MoneyChanged -= OnMoney;
            _session.DeviceChanged -= OnDevice;
            _session.HardwareChanged -= OnHardware;
            _session.LabChanged -= OnLab;
            _session.ProgressChanged -= OnProgress;
            _session.EnergyChanged -= OnEnergy;
            _session.PremisesChanged -= OnPremises;
            _session.ClientsChanged -= OnClients;
            _session.MarketChanged -= OnMarket;
            _session.StaffChanged -= OnStaff;
            _session.ShowcaseChanged -= OnShowcase;
            _session.StyleChanged -= OnStyle;
            _session.LookChanged -= OnLook;
            _session.BonusReceived -= OnBonus;
            _session.RideChanged -= OnRide;
            _session.AccessChanged -= OnAccess;
            _session.WeatherChanged -= OnWeather;
        }

        private void OnMoney(MoneyChanged change) => MoneyChanged?.Invoke(change);
        private void OnDevice(DeviceChanged change) => DeviceChanged?.Invoke(change);
        private void OnHardware(HardwareChanged change) => HardwareChanged?.Invoke(change);
        private void OnLab(LabChanged change) => LabChanged?.Invoke(change);
        private void OnProgress(ProgressChanged change) => ProgressChanged?.Invoke(change);
        private void OnEnergy(EnergyChanged change) => EnergyChanged?.Invoke(change);
        private void OnPremises(PremisesChanged change) => PremisesChanged?.Invoke(change);
        private void OnClients(ClientsChanged change) => ClientsChanged?.Invoke(change);
        private void OnMarket(MarketChanged change) => MarketChanged?.Invoke(change);
        private void OnShowcase(ShowcaseChanged change) => ShowcaseChanged?.Invoke(change);
        private void OnStaff(StaffChanged change) => StaffChanged?.Invoke(change);
        private void OnStyle(StyleChanged change) => StyleChanged?.Invoke(change);
        private void OnBonus(BonusReceived received) => BonusReceived?.Invoke(received);
        private void OnLook(LookChanged change) => LookChanged?.Invoke(change);
        private void OnRide(RideChanged change) => RideChanged?.Invoke(change);
        private void OnAccess(AccessChanged change) => AccessChanged?.Invoke(change);
        private void OnWeather(Weather weather) => WeatherChanged?.Invoke(weather);
    }
}
