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
            LocalPreferences preferences, NotificationChannel notifications, ScreenChannel screens, SoundPlayer sounds,
            PlayerId street, FriendsView friends)
        {
            Street = street;
            Friends = friends;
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

        /// <summary>Joueur dont on voit le local : soi-même, sauf en visite.</summary>
        public PlayerId Street { get; }
        /// <summary>Vrai pendant le menu d'accueil : le temps de la partie est arrêté.</summary>
        public bool IsAtTitle { get; internal set; }
        public bool IsVisiting => Street != Gateway.LocalPlayer;

        /// <summary>Personnages des amis, ou null en solo.</summary>
        public FriendsView Friends { get; }
    }

    /// <summary>Pourquoi le décor change.</summary>
    public enum Travel { Moved, Visit, Home, GameOpened, GameJoined, GameLeft, Title }

    /// <summary>
    /// Démarre la partie : crée la session, le joueur, puis relie le local où il habite.
    /// C'est le seul endroit qui assemble les systèmes, en solo comme à plusieurs.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Durée de l'écran de déménagement.</summary>
        public const float MovingSeconds = 3.2f, TravelSeconds = 1.1f;

        [SerializeField] private GameConfig config;
        [SerializeField] private PlayerRig playerPrefab;
        [Tooltip("Tous les locaux, du plus petit au plus grand.")]
        [SerializeField] private PlayerSpaceView[] spaces = Array.Empty<PlayerSpaceView>();
        [SerializeField] private GameSounds sounds;
        [SerializeField] private OutdoorAmbience ambience;
        [SerializeField] private SkyView sky;
        [SerializeField] private FriendsView friends;
        [SerializeField] private TitleCamera titleCamera;

        private GameSession _session;
        private PremisesSite[] _sites;
        private Multiplayer _shared, _joining;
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

        /// <summary>Commencer par le menu d'accueil. Les tests automatiques entrent directement dans la partie.</summary>
        public static bool StartsAtTitle { get; set; } = true;

        /// <summary>Vrai s'il y a déjà une partie à continuer.</summary>
        public bool HasSave { get; private set; }
        public bool IsAtTitle => Game != null && Game.IsAtTitle;

        /// <summary>Déclenché une fois la partie prête.</summary>
        public event Action<LocalGame> Ready;

        /// <summary>La scène va se recharger. Donne la raison, et le joueur concerné.</summary>
        public event Action<Travel, PlayerId> Traveling;

        public LocalGame Game { get; private set; }
        private static string Directory => SaveDirectory ?? Application.persistentDataPath;

        private void Start()
        {
            _sites = spaces.Select(item => item.CreateSite()).ToArray();
            var store = new SaveStore(Directory);
            Multiplayer shared = Multiplayer.Current;
            PlayerId localPlayer, street;
            SessionGateway gateway;
            if (shared != null)
            {
                _session = shared.Game.Session;
                localPlayer = shared.LocalPlayer;
                street = shared.Street;
                gateway = shared.CreateGateway();
                _shared = shared;
                shared.StreetChanged += OnStreetChanged;
                shared.Ended += OnSharedGameEnded;
            }
            else
            {
                localPlayer = street = new PlayerId(0);
                _session = new GameSession(TestToolsEnabled, Environment.TickCount);
                PlayerSave save = store.Load();
                HasSave = save != null;
                _session.RestoreWorld(save);
                _session.AddPlayer(localPlayer, config.StartingMoney, _sites, save);
                gateway = new LocalGameGateway(_session, localPlayer);
            }
            _session.TryGetPlayer(localPlayer, out PlayerProfile profile);
            _session.TryGetPlayer(street, out PlayerProfile owner);
            PlayerSpaceView space = spaces.First(item => item.Premises == owner.Progress.Premises);
            foreach (PlayerSpaceView item in spaces) item.SetOccupied(item == space);

            var notifications = new NotificationChannel();
            var screens = new ScreenChannel();
            var preferences = new LocalPreferences();
            // En solo comme à plusieurs, chacun garde sa progression sur son ordinateur : c'est la même partie.
            _autoSave = gameObject.AddComponent<AutoSave>();
            _autoSave.Initialize(store, () => _session.CreateSave(localPlayer), gateway, notifications);

            SoundPlayer soundPlayer = sounds.GetComponent<SoundPlayer>();
            PlayerRig player = Instantiate(playerPrefab);
            player.name = "Joueur local";
            if (shared != null) friends.Initialize(shared, gateway);
            bool isVisitor = street != localPlayer;
            space.Bind(street, isVisitor ? (IGameGateway)new SpectatorGateway(gateway) : gateway, notifications, screens, isVisitor ? friends.Find(street).Hands : player.HeldItem.CarryPoint);
            player.InitializeLocal(gateway, preferences, space, soundPlayer, isVisitor);

            Game = new LocalGame(gateway, player, space, spaces, preferences, notifications, screens, soundPlayer, street, shared != null ? friends : null);
            if (shared == null && StartsAtTitle)
            {
                Game.IsAtTitle = true;
                titleCamera.Show(space, player.ViewCamera);
            }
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
            if (change.Owner != Game.Street) return;
            _autoSave.SaveNow();
            s_hasJustMoved = !Game.IsVisiting;
            Go(Travel.Moved, change.Owner, MovingSeconds);
        }

        private void OnStreetChanged() => Go(Multiplayer.Current.Street == Game.Gateway.LocalPlayer ? Travel.Home : Travel.Visit, Multiplayer.Current.Street, TravelSeconds);

        private void OnSharedGameEnded()
        {
            _autoSave.SaveNow(); // ce qu'il a gagné chez son ami le suit
            Go(Travel.GameLeft, Game.Gateway.LocalPlayer, TravelSeconds);
        }

        /// <summary>Annonce le changement de décor, puis recharge la scène.</summary>
        private void Go(Travel travel, PlayerId who, float seconds)
        {
            StartsAtTitle = travel == Travel.Title;
            Traveling?.Invoke(travel, who);
            if (_isMoving) return;
            _isMoving = true;
            StartCoroutine(ReloadScene(seconds));
        }

        private IEnumerator ReloadScene(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private void Update()
        {
            if (Game == null) return;
            if (Multiplayer.Current == null)
            {
                if (!_isMoving && !Game.IsAtTitle) _session.Advance(Time.deltaTime);
                return;
            }
            if (_isMoving) return;
            Transform body = Game.Player.transform;
            Multiplayer.Current.ReportPose(body.position, body.eulerAngles.y, Mathf.DeltaAngle(0f, Game.Player.ViewCamera.transform.localEulerAngles.x));
        }

        private void OnDestroy()
        {
            if (_shared != null)
            {
                _shared.StreetChanged -= OnStreetChanged;
                _shared.Ended -= OnSharedGameEnded;
            }
            if (_joining != null && _joining != Multiplayer.Current) _joining.Close();
        }

        // ---------- Menu d'accueil ----------

        /// <summary>Quitte le menu d'accueil et entre dans la partie, seul.</summary>
        public void Play()
        {
            if (!IsAtTitle) return;
            StartsAtTitle = Game.IsAtTitle = false;
            titleCamera.Hide();
        }

        /// <summary>Enregistre et revient au menu d'accueil. À plusieurs, on quitte la partie.</summary>
        public void ReturnToTitle()
        {
            if (_isMoving || IsAtTitle) return;
            _autoSave.SaveNow();
            if (Multiplayer.Current != null) Multiplayer.Current.Close();
            Go(Travel.Title, Game.Gateway.LocalPlayer, TravelSeconds);
        }

        // ---------- Partie à plusieurs ----------

        /// <summary>La partie du joueur, qu'il emporte à plusieurs.</summary>
        private string LocalSave => JsonUtility.ToJson(_session.CreateSave(Game.Gateway.LocalPlayer));

        /// <summary>Ouvre sa partie à ses amis. Elle reprend exactement là où elle en est.</summary>
        /// <returns>Faux si le réseau n'est pas disponible.</returns>
        public bool OpenToFriends()
        {
            if (Multiplayer.Current != null || _isMoving) return false;
            _autoSave.SaveNow();
            try
            {
                Multiplayer.StartHost(Application.version, Game.Preferences.PlayerName, LocalSave, config.StartingMoney, _sites);
            }
            catch (System.Net.Sockets.SocketException error)
            {
                Debug.LogWarning($"Partie impossible à ouvrir : {error.Message}");
                return false;
            }
            Go(Travel.GameOpened, Game.Gateway.LocalPlayer, TravelSeconds);
            return true;
        }

        /// <summary>Entre dans la partie d'un ami, avec sa propre progression. « refused » est appelé si la porte reste fermée.</summary>
        public void JoinFriend(string address, int port, string code, Action<FarewellReason> refused)
        {
            if (Multiplayer.Current != null || _isMoving || _joining != null) return;
            _joining = Multiplayer.StartJoin(address, port, Application.version, code, Game.Preferences.FriendKey, Game.Preferences.PlayerName, LocalSave, config.StartingMoney, _sites, () =>
            {
                _joining = null;
                _autoSave.SaveNow();
                Go(Travel.GameJoined, Game.Gateway.LocalPlayer, TravelSeconds);
            }, reason =>
            {
                _joining = null;
                refused(reason);
            });
        }

        /// <summary>Revient en solo. L'hôte ferme la partie pour tout le monde.</summary>
        public void LeaveFriends()
        {
            if (Multiplayer.Current == null || _isMoving) return;
            Multiplayer.Current.Close();
            OnSharedGameEnded();
        }

        /// <summary>Efface la sauvegarde et recommence avec le capital de départ.</summary>
        public void RestartFromZero()
        {
            if (Multiplayer.Current != null) return;
            _autoSave.Erase();
            SceneManager.LoadScene(gameObject.scene.name);
        }
    }
}
