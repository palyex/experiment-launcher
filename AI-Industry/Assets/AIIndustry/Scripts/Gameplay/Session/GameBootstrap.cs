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
            FriendsView friends, HomesView homes, VehiclesView vehicles, VehicleStudio studio, PartStudio partStudio, ShopStudio shopStudio, RegionView region)
        {
            Vehicles = vehicles;
            Studio = studio;
            PartStudio = partStudio;
            ShopStudio = shopStudio;
            Region = region;
            Friends = friends;
            Homes = homes;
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

        /// <summary>Base de ce joueur : la sienne, ou celle d'un ami de la rue.</summary>
        public PlayerSpaceView SpaceOf(PlayerId id) => id == Gateway.LocalPlayer || Homes == null ? Space : Homes.Find(id);
        public LocalPreferences Preferences { get; }
        public NotificationChannel Notifications { get; }
        public ScreenChannel Screens { get; }
        public SoundPlayer Sounds { get; }

        /// <summary>Vrai pendant le menu d'accueil : le temps de la partie est arrêté.</summary>
        public bool IsAtTitle { get; internal set; }

        /// <summary>Personnages des amis, ou null en solo.</summary>
        public FriendsView Friends { get; }

        /// <summary>Bases des joueurs dans la rue, ou null en solo.</summary>
        public HomesView Homes { get; }
        public VehiclesView Vehicles { get; }
        public VehicleStudio Studio { get; }
        public PartStudio PartStudio { get; }
        public ShopStudio ShopStudio { get; }

        /// <summary>Carte où se trouve le joueur : celle où il habite, ou l'autre s'il a pris le tunnel.</summary>
        public RegionView Region { get; }

        /// <summary>Portes des habitants à qui livrer des PC. Aucune en ville.</summary>
        public IReadOnlyList<CustomerView> Customers { get; internal set; } = Array.Empty<CustomerView>();

        /// <summary>Ramène le joueur coincé.</summary>
        public Rescue Rescue { get; internal set; }

        /// <summary>Voyage rapide vers une autre région.</summary>
        public Action<Region> TravelTo { get; internal set; }
        public ClothesShop Shop => Region.Shop;

        /// <summary>L'animalerie.</summary>
        public PetShop Pets => Region.PetShop;
    }

    /// <summary>Pourquoi le décor change.</summary>
    public enum Travel { Moved, GameOpened, GameJoined, GameLeft, Relay, Title, Tunnel }

    /// <summary>
    /// Démarre la partie : crée la session, le joueur, puis relie le local où il habite.
    /// C'est le seul endroit qui assemble les systèmes, en solo comme à plusieurs.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Durée de l'écran de déménagement.</summary>
        public const float MovingSeconds = 3.2f, TravelSeconds = 1.1f;
        public const float RelaySeconds = 12f;

        [SerializeField] private GameConfig config;
        [SerializeField] private PlayerRig playerPrefab;
        [Tooltip("Tous les locaux, du plus petit au plus grand.")]
        [SerializeField] private PlayerSpaceView[] spaces = Array.Empty<PlayerSpaceView>();
        [SerializeField] private GameSounds sounds;
        [SerializeField] private OutdoorAmbience ambience;
        [SerializeField] private SkyView sky;
        [SerializeField] private FriendsView friends;
        [SerializeField] private HomesView homes;
        [SerializeField] private VehiclesView vehicles;
        [SerializeField] private CrashEffects crashes;
        [SerializeField] private VehicleStudio studio;
        [SerializeField] private PartStudio partStudio;
        [SerializeField] private ShopStudio shopStudio;
        [Tooltip("Les cartes du jeu. Seule celle où se trouve le joueur est montrée.")]
        [SerializeField] private RegionView[] regions = Array.Empty<RegionView>();
        [Tooltip("Animaux qui suivent les joueurs.")]
        [SerializeField] private PetsView pets;
        [Tooltip("Circulation de chaque région, dans l'ordre de Region.")]
        [SerializeField] private TownLife[] towns;
        [SerializeField] private TitleCamera titleCamera;

        private GameSession _session;
        private PremisesSite[] _sites;
        private Multiplayer _shared, _joining;
        private AutoSave _autoSave;
        private static bool s_hasJustMoved;
        private bool _isMoving;

        /// <summary>Trajet en cours par le tunnel, gardé pendant que la scène se recharge. Toute autre raison de recharger ramène chez soi.</summary>
        private static (Region To, Region From, bool Drives)? s_tunnel;
        private static bool s_isQuick, s_isFlight;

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
            PlayerId localPlayer;
            SessionGateway gateway;
            if (shared != null)
            {
                _session = shared.Game.Session;
                localPlayer = shared.LocalPlayer;
                gateway = shared.CreateGateway();
                _shared = shared;
                shared.Ended += OnSharedGameEnded;
            }
            else
            {
                localPlayer = new PlayerId(0);
                _session = new GameSession(TestToolsEnabled, Environment.TickCount);
                PlayerSave save = store.Load();
                HasSave = save != null;
                _session.RestoreWorld(save);
                _session.AddPlayer(localPlayer, config.StartingMoney, _sites, save);
                gateway = new LocalGameGateway(_session, localPlayer);
            }
            _session.TryGetPlayer(localPlayer, out PlayerProfile profile);
            (Region To, Region From, bool Drives)? arrival = s_tunnel;
            s_tunnel = null;
            Region home = RegionCatalog.Of(profile.Progress.Premises).Region, here = arrival?.To ?? home;
            foreach (RegionView item in regions) item.SetShown(item.Region == here);
            RegionView region = regions.First(item => item.Region == here);
            region.EnterFrom(arrival?.From ?? home);
            homes.Settle(region);
            PlayerSpaceView space;
            if (shared != null)
            {
                foreach (PlayerSpaceView item in spaces) item.gameObject.SetActive(false); // la rue appartient aux joueurs
                space = homes.BuildOwn(shared, profile);
            }
            else
            {
                space = here == home ? spaces.First(item => item.Premises == profile.Progress.Premises) : homes.BuildAway(profile);
                foreach (PlayerSpaceView item in spaces) item.gameObject.SetActive(item == space); // déménager remplace le bâtiment
                if (here == home) homes.ShowAlone(space);
            }

            var notifications = new NotificationChannel();
            var screens = new ScreenChannel();
            var preferences = new LocalPreferences();
            // En solo comme à plusieurs, chacun garde sa progression sur son ordinateur : c'est la même partie.
            _autoSave = gameObject.AddComponent<AutoSave>();
            _autoSave.Initialize(store, () => _session.CreateSave(localPlayer), gateway, notifications);

            SoundPlayer soundPlayer = sounds.GetComponent<SoundPlayer>();
            PlayerRig player = Instantiate(playerPrefab);
            player.name = "Joueur local";
            if (shared != null) friends.Initialize(shared, gateway, vehicles, here);
            Transform handsOf(PlayerId id)
            {
                if (id == localPlayer) return player.HeldItem.CarryPoint;
                FriendView friend = shared != null ? friends.Find(id) : null;
                return friend != null ? friend.Hands : null;
            }
            space.Bind(localPlayer, gateway, notifications, screens, player.HeldItem.CarryPoint, handsOf);
            player.InitializeLocal(gateway, preferences, space, soundPlayer, notifications, id => homes.Find(id));
            if (space.Forklift != null) space.Forklift.Give(player.Driver);

            Game = new LocalGame(gateway, player, space, spaces, preferences, notifications, screens, soundPlayer, shared != null ? friends : null, shared != null ? homes : null, vehicles, studio, partStudio, shopStudio, region);
            Game.Customers = FindObjectsByType<CustomerView>(FindObjectsSortMode.None);
            Entry = new OnlineEntry(this);
            if (shared == null && StartsAtTitle)
            {
                Game.IsAtTitle = true;
                titleCamera.Show(space, player.ViewCamera);
            }
            sounds.Initialize(Game);
            sky.Initialize(Game);
            if (shared == null)
            {
                sky.Adopt(space);
            }
            else
            {
                sky.Adopt(space);
                // Chez les autres, on voit tout ce qui se passe, et l'on aide ceux qui l'ont permis.
                homes.ShowOthers(sky, (id, home) => home.Bind(id, new HelperGateway(gateway, id), notifications, new ScreenChannel(), friends.Find(id).Hands, handsOf));
            }
            sky.AdoptShop(region.Shop.Inside);
            region.Shop.Initialize(gateway, profile, screens);
            sky.AdoptShop(region.PetShop.Inside);
            region.PetShop.Initialize(player.transform, screens);
            vehicles.Initialize(gateway, shared, space, player.Driver, sky, soundPlayer, id => id == localPlayer ? space : homes.Find(id), here, towns[(int)here].SnowAt);
            foreach (TunnelView tunnel in region.Tunnels) sky.AdoptCover(tunnel.Inside);
            crashes.Initialize(soundPlayer);
            pets.Initialize(Game, shared);
            ambience.Initialize(Game, sky);
            towns[(int)here].Initialize(Game, sky);
            if (region.Storm != null) region.Storm.Initialize(Game, sky);
            foreach (CustomerView customer in Game.Customers) customer.Initialize(gateway, profile, notifications, () => shared != null ? shared.Game.Players : (IEnumerable<PlayerId>)Array.Empty<PlayerId>(), soundPlayer);
            foreach (CustomerView customer in Game.Customers)
                if (customer.Room != null && customer.Room.HasDoor) sky.AdoptShop(customer.Room.Inside);
            foreach (InfoInteractable info in FindObjectsByType<InfoInteractable>(FindObjectsSortMode.None)) info.Initialize(notifications);
            gateway.PremisesChanged += OnPremisesChanged;
            Game.Rescue = gameObject.AddComponent<Rescue>();
            Game.Rescue.Initialize(Game);
            Game.TravelTo = TravelTo;
            Game.Region.Airplane.Boarded += Board;
            Ready?.Invoke(Game);
            if (arrival.HasValue) Arrive(arrival.Value.Drives, here == home);
            if (s_hasJustMoved) notifications.Post(profile.Hardware.Computers.Count == 0 ? $"Bienvenue {(here == Region.Mountain ? "à la montagne" : here == Region.Islands ? "sous les tropiques" : here == Region.Japan ? "au Japon" : "chez vous")}. Tout est à reconstruire : commandez votre premier PC dans la boutique."
                : profile.Hardware.Computers.Any(computer => computer.Build.NextPlug != null) ? "Bienvenue chez vous. Certains câbles sont trop courts pour ce local : rebranchez vos PC, puis démarrez-les."
                : "Bienvenue chez vous. Vos PC sont déjà branchés, il reste à les démarrer.");
            s_hasJustMoved = false;
        }

        /// <summary>Le joueur est entré dans un tunnel. Il garde tout : on enregistre, puis la scène se recharge sur l'autre carte.</summary>
        private void TakeTunnel(TunnelView tunnel)
        {
            if (_shared != null) Game.Gateway.Send(new LetGoCommand()); // ce que l'on tenait chez un ami y reste
            VehicleDriver driver = Game.Player.Driver;
            if (vehicles.IsBorrowing) Game.Gateway.Send(new LeaveVehicleCommand()); // le véhicule d'un ami reste dans sa région
            bool drives = driver.Vehicle != null && driver.Vehicle.IsMine && !driver.IsPassenger;
            if (tunnel.TryGetComponent(out FerryView ferry)) StartCoroutine(Embark(ferry, tunnel.LeadsTo, drives));
            else Leave(tunnel.LeadsTo, drives, false);
        }

        private bool _isAboard;

        /// <summary>Vol régulier : à pied, d'un aérodrome à l'autre.</summary>
        private void Board(Region region)
        {
            if (_isMoving || _isAboard || Game.IsAtTitle || Game.Player.Driver.IsDriving || region == Game.Region.Region) return;
            if (_shared != null) Game.Gateway.Send(new LetGoCommand());
            StartCoroutine(TakeOff(region));
        }

        private IEnumerator TakeOff(Region region)
        {
            _isAboard = true;
            yield return Game.Region.Airplane.Fly(Game, region);
            if (_isMoving) yield break;
            IsFlight = s_isFlight = true;
            Leave(region, false, false);
        }

        /// <summary>Le voyage en cours se fait en avion.</summary>
        public bool IsFlight { get; private set; }

        private IEnumerator Embark(FerryView ferry, Region region, bool drives)
        {
            _isAboard = true;
            yield return ferry.Sail(Game);
            if (!_isMoving) Leave(region, drives, false); // sinon le décor change déjà, à cause d'autre chose
        }

        /// <summary>Voyage rapide : à pied, sans chercher de tunnel. De retour dans sa région, on arrive chez soi.</summary>
        private void TravelTo(Region region)
        {
            if (_isMoving || _isAboard || Game.IsAtTitle || region == Game.Region.Region) return;
            if (_shared != null) Game.Gateway.Send(new LetGoCommand());
            if (Game.Player.Driver.IsDriving) Game.Player.Driver.Exit(); // le véhicule rentre sur son parking
            if (vehicles.IsBorrowing) Game.Gateway.Send(new LeaveVehicleCommand());
            Leave(region, false, true);
        }

        private void Leave(Region region, bool drives, bool isQuick)
        {
            _autoSave.SaveNow();
            Destination = region;
            IsQuickTravel = s_isQuick = isQuick;
            s_tunnel = (region, Game.Region.Region, drives);
            Go(Travel.Tunnel, Game.Gateway.LocalPlayer, TravelSeconds);
        }

        /// <summary>Le voyage en cours ne passe par aucun tunnel.</summary>
        public bool IsQuickTravel { get; private set; }

        /// <summary>Région au bout du tunnel que l'on traverse.</summary>
        public Region Destination { get; private set; }

        /// <summary>Sort du tunnel, au volant si l'on y est entré ainsi.</summary>
        private void Arrive(bool drives, bool isBack)
        {
            if (s_isFlight)
            {
                s_isFlight = false;
                Transform exit = Game.Region.Airplane.Exit;
                Game.Player.GetComponent<PlayerMotor>().Teleport(exit.position, exit.eulerAngles.y);
                Game.Notifications.Post(isBack ? "Vous voilà de retour dans votre région." : "Vous avez atterri. Pour repartir, reprenez l'avion ou ouvrez la Carte.");
                return;
            }
            if (isBack && s_isQuick)
            {
                Game.Notifications.Post("Vous voilà de retour chez vous.");
                return;
            }
            TunnelView tunnel = Game.Region.Door;
            VehicleView vehicle = drives ? vehicles.Mine : null;
            Game.Player.GetComponent<PlayerMotor>().Teleport(tunnel.Exit(vehicle != null), tunnel.ExitYaw);
            if (vehicle != null)
            {
                vehicle.PlaceAt(tunnel.Exit(true), tunnel.ExitYaw);
                if (!Game.Player.Driver.IsDriving) Game.Gateway.Send(new BoardVehicleCommand(Game.Gateway.LocalPlayer, 0));
            }
            Game.Notifications.Post(isBack ? "Vous voilà de retour dans votre région."
                : Game.Region.Region == Region.Mountain ? "Vous visitez la montagne. Pour repartir, reprenez le tunnel ou ouvrez la Carte."
                : Game.Region.Region == Region.Japan ? "Vous visitez le Japon. Pour repartir, reprenez l'avion ou ouvrez la Carte."
                : Game.Region.Region == Region.Islands ? "Vous visitez les îles. Pour repartir, prenez le ferry du port ou ouvrez la Carte."
                : "Vous visitez la ville. La montagne est au bout du tunnel est, les îles au bout du tunnel ouest.");
        }

        /// <summary>La partie est déjà dans le nouveau local : on l'enregistre, puis on recharge la scène pour l'y montrer.</summary>
        private void OnPremisesChanged(PremisesChanged change)
        {
            if (change.Owner != Game.Gateway.LocalPlayer)
            {
                homes.Rebuild(change.Owner);
                return;
            }
            _autoSave.SaveNow();
            s_hasJustMoved = true;
            Go(Travel.Moved, change.Owner, MovingSeconds);
        }

        private void OnSharedGameEnded(FarewellReason reason, IOnlineRoom room)
        {
            _autoSave.SaveNow(); // ce qu'il a gagné le suit
            if (room != null && room.IsOpen && reason == FarewellReason.Closed && !_isMoving)
            {
                StartCoroutine(TakeOver(room));
                return;
            }
            Multiplayer.LastFarewell = room != null && room.WasExpelled ? FarewellReason.Kicked : reason;
            room?.Dispose();
            BackToSolo();
        }

        /// <summary>
        /// L'ordinateur qui faisait tourner la partie est parti. Le salon en désigne un autre : si c'est celui-ci,
        /// la partie reprend ici ; sinon on le rejoint. Personne ne perd rien, chacun a sa progression.
        /// </summary>
        private IEnumerator TakeOver(IOnlineRoom room)
        {
            _isMoving = true;
            Traveling?.Invoke(Travel.Relay, Game.Gateway.LocalPlayer);
            int relay = _shared.StartedRelay;
            bool? isIn = null;
            for (float left = RelaySeconds; left > 0f && room.IsOpen && room.Relay == relay; left -= Time.unscaledDeltaTime) yield return null;
            if (room.IsOpen && room.Relay != relay)
            {
                if (room.IsMine)
                {
                    StartHostIn(room);
                    isIn = true;
                }
                else
                {
                    _joining = StartJoinIn(room, () => isIn = true, _ => isIn = false);
                    while (!isIn.HasValue) yield return null;
                    _joining = null;
                }
            }
            if (isIn != true)
            {
                // Exclu, ou plus personne : retour en solo.
                Multiplayer.LastFarewell = room.WasExpelled ? FarewellReason.Kicked : FarewellReason.Closed;
                room.Dispose();
            }
            StartsAtTitle = false;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private void BackToSolo()
        {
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
            if (!_isMoving && !_isAboard && !Game.IsAtTitle && Array.Find(Game.Region.Tunnels, item => item.Contains(Game.Player.transform.position)) is TunnelView tunnel) TakeTunnel(tunnel);
            if (Multiplayer.Current == null)
            {
                if (!_isMoving && !Game.IsAtTitle) _session.Advance(Time.deltaTime);
                return;
            }
            if (_isMoving) return;
            Transform body = Game.Player.transform;
            Multiplayer.Current.ReportPose(body.position, body.eulerAngles.y, Mathf.DeltaAngle(0f, Game.Player.ViewCamera.transform.localEulerAngles.x), Game.Region.Region, vehicles.Pose, vehicles.Borrowed);
        }

        private void OnDestroy()
        {
            if (_shared != null)
            {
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

        /// <summary>Entrée dans les parties en ligne.</summary>
        public OnlineEntry Entry { get; private set; }

        /// <summary>Fait tourner la partie d'un salon que l'on vient d'ouvrir.</summary>
        internal void OpenRoom(IOnlineRoom room)
        {
            if (Multiplayer.Current != null || _isMoving)
            {
                room.Dispose();
                return;
            }
            _autoSave.SaveNow();
            StartHostIn(room);
            Go(Travel.GameOpened, Game.Gateway.LocalPlayer, TravelSeconds);
        }

        /// <summary>Entre dans la partie d'un salon où l'on a trouvé une place.</summary>
        internal void JoinRoom(IOnlineRoom room, Action joined, Action<FarewellReason> refused)
        {
            if (Multiplayer.Current != null || _isMoving || _joining != null)
            {
                refused(FarewellReason.Closed);
                return;
            }
            _joining = StartJoinIn(room, () =>
            {
                _joining = null;
                _autoSave.SaveNow();
                Go(Travel.GameJoined, Game.Gateway.LocalPlayer, TravelSeconds);
                joined();
            }, reason =>
            {
                _joining = null;
                refused(reason);
            });
        }

        private void StartHostIn(IOnlineRoom room) => Multiplayer.StartHost(room, Application.version, Game.Preferences.PlayerName, LocalSave, config.StartingMoney, _sites);

        private Multiplayer StartJoinIn(IOnlineRoom room, Action joined, Action<FarewellReason> refused) =>
            Multiplayer.StartJoin(room, Application.version, Game.Preferences.FriendKey, Game.Preferences.PlayerName, LocalSave, config.StartingMoney, _sites, joined, refused);

        /// <summary>Ouvre sa partie sur le réseau de la maison. Elle reprend exactement là où elle en est.</summary>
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

        /// <summary>Entre dans une partie du réseau de la maison, avec sa propre progression. « refused » est appelé si la porte reste fermée.</summary>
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

        /// <summary>Revient en solo. En ligne, la partie continue sans lui.</summary>
        public void LeaveFriends()
        {
            if (Multiplayer.Current == null || _isMoving) return;
            Multiplayer.Current.Close();
            _autoSave.SaveNow();
            BackToSolo();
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
