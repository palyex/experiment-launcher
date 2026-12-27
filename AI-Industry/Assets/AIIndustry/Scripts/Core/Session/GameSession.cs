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

        public bool AllowDebugCommands { get; }

        public PlayerProfile AddPlayer(PlayerId id, Money startingMoney, IEnumerable<DeviceDefinition> devices)
        {
            if (_players.ContainsKey(id)) throw new InvalidOperationException($"{id} est déjà dans la partie.");

            var profile = new PlayerProfile(id, devices);
            if (startingMoney.IsPositive) profile.Wallet.Credit(startingMoney, TransactionReason.StartingCapital);
            _players.Add(id, profile);

            // Abonnement après le capital de départ : ce n'est pas un gain à annoncer.
            profile.Wallet.Changed += transaction => MoneyChanged?.Invoke(new MoneyChanged(id, transaction));
            profile.Space.DeviceChanged += (deviceId, state) => DeviceChanged?.Invoke(new DeviceChanged(id, deviceId, state));
            return profile;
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
