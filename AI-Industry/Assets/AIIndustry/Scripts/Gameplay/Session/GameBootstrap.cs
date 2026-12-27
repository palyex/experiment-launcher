using System;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce dont l'interface a besoin pour s'afficher.</summary>
    public sealed class LocalGame
    {
        public LocalGame(IGameGateway gateway, PlayerRig player, PlayerSpaceView space,
            LocalPreferences preferences, NotificationChannel notifications, ScreenChannel screens, SoundPlayer sounds)
        {
            Gateway = gateway;
            Player = player;
            Space = space;
            Preferences = preferences;
            Notifications = notifications;
            Screens = screens;
            Sounds = sounds;
        }

        public IGameGateway Gateway { get; }
        public PlayerRig Player { get; }
        public PlayerSpaceView Space { get; }
        public LocalPreferences Preferences { get; }
        public NotificationChannel Notifications { get; }
        public ScreenChannel Screens { get; }
        public SoundPlayer Sounds { get; }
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
        [SerializeField] private GameSounds sounds;
        [SerializeField] private OutdoorAmbience ambience;

        private GameSession _session;
        private AutoSave _autoSave;

        /// <summary>Panneau F1 : présent dans l'éditeur et les versions d'essai (OUTILS_DE_TEST), absent de la version finale.</summary>
        private static bool TestToolsEnabled =>
#if OUTILS_DE_TEST
            true;
#else
            Debug.isDebugBuild;
#endif

        /// <summary>Dossier de la sauvegarde. Les tests automatiques en choisissent un autre pour ne pas toucher à la vôtre.</summary>
        public static string SaveDirectory { get; set; }

        /// <summary>Déclenché une fois la partie prête.</summary>
        public event Action<LocalGame> Ready;

        public LocalGame Game { get; private set; }

        private void Start()
        {
            var localPlayer = new PlayerId(0);
            var store = new SaveStore(SaveDirectory ?? Application.persistentDataPath);
            _session = new GameSession(allowDebugCommands: TestToolsEnabled);
            PlayerProfile profile = _session.AddPlayer(localPlayer, config.StartingMoney, space.CreateDeviceDefinitions(), store.Load(), space.CreateLayout());

            var gateway = new LocalGameGateway(_session, localPlayer);
            var notifications = new NotificationChannel();
            var screens = new ScreenChannel();
            var preferences = new LocalPreferences();
            _autoSave = gameObject.AddComponent<AutoSave>();
            _autoSave.Initialize(store, profile.CreateSave, gateway, notifications);

            space.Bind(localPlayer, gateway, notifications, screens);
            SoundPlayer soundPlayer = sounds.GetComponent<SoundPlayer>();
            PlayerRig player = Instantiate(playerPrefab);
            player.name = "Joueur local";
            player.InitializeLocal(gateway, preferences, space, soundPlayer);

            Game = new LocalGame(gateway, player, space, preferences, notifications, screens, soundPlayer);
            sounds.Initialize(Game);
            ambience.Initialize(Game);
            Ready?.Invoke(Game);
        }

        private void Update() => _session.Advance(Time.deltaTime);

        /// <summary>Efface la sauvegarde et recommence avec le capital de départ.</summary>
        public void RestartFromZero()
        {
            _autoSave.Erase();
            SceneManager.LoadScene(gameObject.scene.name);
        }
    }
}
