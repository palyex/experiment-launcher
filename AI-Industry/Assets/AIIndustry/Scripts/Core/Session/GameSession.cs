using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// État complet d'une partie : la seule source de vérité. Elle ne connaît ni Unity ni le réseau.
    /// En solo elle tourne sur la machine du joueur ; en Phase 6 elle tournera uniquement chez l'hôte.
    /// </summary>
    public sealed class GameSession
    {
        private readonly Dictionary<PlayerId, PlayerProfile> _players = new Dictionary<PlayerId, PlayerProfile>();

        public GameSession(bool allowDebugCommands) => AllowDebugCommands = allowDebugCommands;

        public event Action<MoneyChanged> MoneyChanged;
        public event Action<DeviceChanged> DeviceChanged;
        public event Action<HardwareChanged> HardwareChanged;
        public event Action<LabChanged> LabChanged;
        public event Action<ProgressChanged> ProgressChanged;
        public event Action<EnergyChanged> EnergyChanged;
        public event Action<PremisesChanged> PremisesChanged;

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
            profile.Energy.Changed += change => EnergyChanged?.Invoke(new EnergyChanged(id, change));
            return profile;
        }

        /// <summary>Fait passer le temps de la partie : livraisons, électricité, chaleur, entraînements et revenus.</summary>
        public void Advance(double seconds)
        {
            if (seconds <= 0) return;
            foreach (PlayerProfile profile in _players.Values) profile.Advance(seconds);
        }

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
