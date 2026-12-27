using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce dont l'interface a besoin pour s'afficher.</summary>
    public sealed class LocalGame
    {
        public LocalGame(IGameGateway gateway, PlayerRig player, PlayerSpaceView space, IReadOnlyList<PlayerSpaceView> spaces,
            LocalPreferences preferences, NotificationChannel notifications, ScreenChannel screens, SoundPlayer sounds)
        {
            Gateway = gateway;
            Player = player;
            Space = space;
            Spaces = spaces;
            Preferences = preferences;
            Notifications = notifications;
            Screens = screens;
            Sounds = sounds;
        }

        public IGameGateway Gateway { get; }
        public PlayerRig Player { get; }
        public PlayerSpaceView Space { get; }

        /// <summary>Tous les locaux du quartier, habités ou non.</summary>
        public IReadOnlyList<PlayerSpaceView> Spaces { get; }
        public LocalPreferences Preferences { get; }
        public NotificationChannel Notifications { get; }
        public ScreenChannel Screens { get; }
        public SoundPlayer Sounds { get; }
    }

    /// <summary>
    /// Démarre la partie : crée la session, le joueur, puis relie le local où il habite.
    /// C'est le seul endroit qui assemble les systèmes ; en Phase 6 il choisira la passerelle réseau.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Durée de l'écran de déménagement.</summary>
        public const float MovingSeconds = 3.2f;

        [SerializeField] private GameConfig config;
        [SerializeField] private PlayerRig playerPrefab;
        [Tooltip("Tous les locaux, du plus petit au plus grand.")]
        [SerializeField] private PlayerSpaceView[] spaces = Array.Empty<PlayerSpaceView>();
        [SerializeField] private GameSounds sounds;
        [SerializeField] private OutdoorAmbience ambience;
        [SerializeField] private SkyView sky;

        private GameSession _session;
        private AutoSave _autoSave;
        private static bool s_hasJustMoved;
        private bool _isMoving;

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
            _session = new GameSession(TestToolsEnabled, Environment.TickCount);
            PlayerSave save = store.Load();
            _session.RestoreWorld(save);
            PlayerProfile profile = _session.AddPlayer(localPlayer, config.StartingMoney, spaces.Select(item => item.CreateSite()).ToArray(), save);
            PlayerSpaceView space = spaces.First(item => item.Premises == profile.Progress.Premises);
            foreach (PlayerSpaceView item in spaces) item.SetOccupied(item == space);

            var gateway = new LocalGameGateway(_session, localPlayer);
            var notifications = new NotificationChannel();
            var screens = new ScreenChannel();
            var preferences = new LocalPreferences();
            _autoSave = gameObject.AddComponent<AutoSave>();
            _autoSave.Initialize(store, () => _session.CreateSave(localPlayer), gateway, notifications);

            SoundPlayer soundPlayer = sounds.GetComponent<SoundPlayer>();
            PlayerRig player = Instantiate(playerPrefab);
            player.name = "Joueur local";
            space.Bind(localPlayer, gateway, notifications, screens, player.HeldItem.CarryPoint);
            player.InitializeLocal(gateway, preferences, space, soundPlayer);

            Game = new LocalGame(gateway, player, space, spaces, preferences, notifications, screens, soundPlayer);
            sounds.Initialize(Game);
            sky.Initialize(Game);
            ambience.Initialize(Game, sky);
            foreach (InfoInteractable info in FindObjectsByType<InfoInteractable>(FindObjectsSortMode.None)) info.Initialize(notifications);
            gateway.PremisesChanged += OnPremisesChanged;
            Ready?.Invoke(Game);
            if (s_hasJustMoved) notifications.Post(profile.Hardware.Computers.Any(computer => computer.Build.NextPlug != null) ? "Bienvenue chez vous. Certains câbles sont trop courts pour ce local : rebranchez vos PC, puis démarrez-les."
                : "Bienvenue chez vous. Vos PC sont déjà branchés, il reste à les démarrer.");
            s_hasJustMoved = false;
        }

        /// <summary>La partie est déjà dans le nouveau local : on l'enregistre, puis on recharge la scène pour l'y montrer.</summary>
        private void OnPremisesChanged(PremisesChanged change)
        {
            if (change.Owner != Game.Gateway.LocalPlayer) return;
            _autoSave.SaveNow();
            _isMoving = s_hasJustMoved = true;
            StartCoroutine(ReloadScene());
        }

        private IEnumerator ReloadScene()
        {
            yield return new WaitForSecondsRealtime(MovingSeconds);
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private void Update()
        {
            if (!_isMoving) _session.Advance(Time.deltaTime);
        }

        /// <summary>Efface la sauvegarde et recommence avec le capital de départ.</summary>
        public void RestartFromZero()
        {
            _autoSave.Erase();
            SceneManager.LoadScene(gameObject.scene.name);
        }
    }
}
