using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// État complet d'une partie : la seule source de vérité. Elle ne connaît ni Unity ni le réseau.
    /// En solo elle tourne sur la machine du joueur ; en multijoueur l'hôte décide et ses amis la rejouent (voir SharedGame).
    /// </summary>
    public sealed class GameSession
    {
        private readonly Dictionary<PlayerId, PlayerProfile> _players = new Dictionary<PlayerId, PlayerProfile>();

        /// <param name="seed">Décide de la suite des temps. Une partie enregistrée garde la sienne.</param>
        public GameSession(bool allowDebugCommands, int seed = 1)
        {
            AllowDebugCommands = allowDebugCommands;
            World = new GameWorld(seed);
            World.WeatherChanged += weather => WeatherChanged?.Invoke(weather);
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
        public event Action<Weather> WeatherChanged;

        public GameWorld World { get; }

        public bool AllowDebugCommands { get; }

        /// <summary>Joueur qui n'a qu'un local, sa chambre.</summary>
        /// <param name="layout">Dimensions et prises du local, ou null pour une chambre sans prise.</param>
        public PlayerProfile AddPlayer(PlayerId id, Money startingMoney, IEnumerable<DeviceDefinition> devices, PlayerSave save = null, SpaceLayout layout = null) =>
            AddPlayer(id, startingMoney, new[] { new PremisesSite(Premises.Bedroom, new List<DeviceDefinition>(devices), layout ?? SpaceLayout.Default) }, save);

        /// <param name="sites">Locaux que le joueur pourra occuper, au moins un.</param>
        /// <param name="save">Progression à reprendre, ou null pour une nouvelle partie.</param>
        public PlayerProfile AddPlayer(PlayerId id, Money startingMoney, IReadOnlyList<PremisesSite> sites, PlayerSave save)
        {
            if (_players.ContainsKey(id)) throw new InvalidOperationException($"{id} est déjà dans la partie.");

            var profile = new PlayerProfile(id, sites, save != null ? (Premises)save.premises : Premises.Bedroom);
            if (save != null) profile.Restore(save);
            else if (startingMoney.IsPositive) profile.Wallet.Credit(startingMoney, TransactionReason.StartingCapital);
            _players.Add(id, profile);

            // Abonnement après le capital de départ : ce n'est pas un gain à annoncer.
            profile.Wallet.Changed += transaction => MoneyChanged?.Invoke(new MoneyChanged(id, transaction));
            profile.Space.DeviceChanged += (deviceId, state) => DeviceChanged?.Invoke(new DeviceChanged(id, deviceId, state));
            profile.Hardware.Changed += (change, item) => HardwareChanged?.Invoke(new HardwareChanged(id, change, item));
            profile.Lab.Changed += (change, model) => LabChanged?.Invoke(new LabChanged(id, change, model));
            profile.Progress.Changed += levelUp => ProgressChanged?.Invoke(new ProgressChanged(id, levelUp));
            profile.Moved += premises => PremisesChanged?.Invoke(new PremisesChanged(id, premises));
            profile.Clients.Changed += (change, client, reward) => ClientsChanged?.Invoke(new ClientsChanged(id, change, client, reward));
            profile.Orders.Changed += (change, customer, reward) => ClientsChanged?.Invoke(new ClientsChanged(id, change, null, reward, customer));
            profile.Market.Changed += (change, buyer, amount) => MarketChanged?.Invoke(new MarketChanged(id, change, buyer, amount));
            profile.Staff.Changed += (change, employee, customer, amount) => StaffChanged?.Invoke(new StaffChanged(id, change, employee, customer, amount));
            profile.Showcases.Changed += (change, showcase) => ShowcaseChanged?.Invoke(new ShowcaseChanged(id, change, showcase));
            profile.Style.Changed += target => StyleChanged?.Invoke(new StyleChanged(id, target));
            profile.Avatar.Changed += () => LookChanged?.Invoke(new LookChanged(id, LookPart.Avatar));
            profile.Garage.Changed += () => LookChanged?.Invoke(new LookChanged(id, LookPart.Vehicle));
            profile.Pets.Changed += () => LookChanged?.Invoke(new LookChanged(id, LookPart.Pet));
            profile.Bonus.Received += gift => BonusReceived?.Invoke(new BonusReceived(id, gift));
            profile.Energy.Changed += change => EnergyChanged?.Invoke(new EnergyChanged(id, change));
            return profile;
        }

        /// <summary>Fait passer le temps de la partie : livraisons, électricité, chaleur, entraînements et revenus.</summary>
        public void Advance(double seconds)
        {
            if (seconds <= 0) return;
            World.Advance(seconds);
            foreach (PlayerProfile profile in _players.Values) profile.Advance(seconds);
        }

        /// <summary>Sauvegarde d'un joueur, avec l'heure et la météo de la partie.</summary>
        public PlayerSave CreateSave(PlayerId id)
        {
            PlayerSave save = _players[id].CreateSave();
            save.world = World.CreateSave();
            return save;
        }

        /// <summary>Reprend l'heure et la météo d'une partie enregistrée.</summary>
        public void RestoreWorld(PlayerSave save) => World.Restore(save?.world);

        /// <summary>Retire un joueur qui quitte la partie. Sa progression doit avoir été enregistrée avant.</summary>
        public bool RemovePlayer(PlayerId id) => _players.Remove(id);

        /// <summary>Joueurs présents, dans l'ordre de leur arrivée.</summary>
        public IReadOnlyCollection<PlayerProfile> Players => _players.Values;

        public bool TryGetPlayer(PlayerId id, out PlayerProfile profile) => _players.TryGetValue(id, out profile);

        public CommandResult Execute(PlayerId senderId, IGameCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            return _players.TryGetValue(senderId, out PlayerProfile sender)
                ? command.Execute(this, sender)
                : CommandResult.Rejected(RejectionReason.UnknownPlayer);
        }
    }
}
