using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce dont l'interface a besoin pour s'afficher.</summary>
    public sealed class LocalGame
    {
        public LocalGame(IGameGateway gateway, PlayerRig player, PlayerSpaceView space,
            LocalPreferences preferences, NotificationChannel notifications)
        {
            Gateway = gateway;
            Player = player;
            Space = space;
            Preferences = preferences;
            Notifications = notifications;
        }

        public IGameGateway Gateway { get; }
        public PlayerRig Player { get; }
        public PlayerSpaceView Space { get; }
        public LocalPreferences Preferences { get; }
        public NotificationChannel Notifications { get; }
    }

    /// <summary>
    /// Démarre la partie : crée la session, le joueur, puis relie la chambre.
    /// C'est le seul endroit qui assemble les systèmes ; en Phase 6 il choisira la passerelle réseau.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private PlayerRig playerPrefab;
        [SerializeField] private PlayerSpaceView space;

        /// <summary>Panneau F1 : présent dans l'éditeur et les versions d'essai (OUTILS_DE_TEST), absent de la version finale.</summary>
        private static bool TestToolsEnabled =>
#if OUTILS_DE_TEST
            true;
#else
            Debug.isDebugBuild;
#endif

        /// <summary>Déclenché une fois la partie prête.</summary>
        public event Action<LocalGame> Ready;

        public LocalGame Game { get; private set; }

        private void Start()
        {
            var localPlayer = new PlayerId(0);
            var session = new GameSession(allowDebugCommands: TestToolsEnabled);
            session.AddPlayer(localPlayer, config.StartingMoney, space.CreateDeviceDefinitions());

            var gateway = new LocalGameGateway(session, localPlayer);
            var notifications = new NotificationChannel();
            var preferences = new LocalPreferences();

            space.Bind(localPlayer, gateway, notifications);
            PlayerRig player = Instantiate(playerPrefab);
            player.name = "Joueur local";
            player.InitializeLocal(gateway, preferences, space.SpawnPoint);

            Game = new LocalGame(gateway, player, space, preferences, notifications);
            Ready?.Invoke(Game);
        }
    }
}
