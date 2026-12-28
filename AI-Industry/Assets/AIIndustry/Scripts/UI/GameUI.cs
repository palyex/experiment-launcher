using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Racine de l'interface : crée chaque vue quand la partie est prête et décide
    /// quel menu est ouvert, donc si la souris est libre.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameUI : MonoBehaviour
    {
        private enum Menu { None, Pause, Debug, Desktop, Storage, ComputerSheet, Friends, Moving, Title, Wardrobe, PetShop, Trunk }

        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private InterfaceArt art;

        private LocalGame _game;
        private HudView _hud;
        private NotificationView _notifications;
        private PauseMenuView _pause;
        private DebugPanelView _debug;
        private DesktopView _desktop;
        private StorageScreenView _storage;
        private TrunkView _trunk;
        private ComputerSheetView _sheet;
        private WardrobeView _wardrobe;
        private PetShopView _petShop;
        private DrivingView _driving;
        private MovingView _moving;
        private FriendsPanelView _friends;
        private FriendNamesView _names;
        private TitleView _title;
        private Menu _open;

        private void Awake() => bootstrap.Ready += OnGameReady;

        private void OnDestroy()
        {
            if (bootstrap != null) bootstrap.Ready -= OnGameReady;
            if (_game == null) return;
            _game.Screens.Requested -= OnScreenRequested;
            _game.Preferences.Changed -= ApplyScale;
            _pause.Dispose();
            _hud.Dispose();
            _notifications.Dispose();
            _desktop.Dispose();
            _storage.Dispose();
            _trunk.Dispose();
            _sheet.Dispose();
            _wardrobe.Dispose();
            _petShop.Dispose();
            _driving.Dispose();
            _moving.Dispose();
            _friends.Dispose();
        }

        private void OnGameReady(LocalGame game)
        {
            if (!game.Gateway.TryGetProfile(game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile)) return;
            _game = game;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Query<Button>().ForEach(button => button.Bare());
            _hud = new HudView(root, game, profile);
            _notifications = new NotificationView(root, game);
            _pause = new PauseMenuView(root, game, profile, art, CloseMenu, () => Open(Menu.Friends), bootstrap.ReturnToTitle);
            _ = new AssemblyStripView(root, game, profile);
            _debug = new DebugPanelView(root, game, bootstrap.RestartFromZero);
            _desktop = new DesktopView(root, game, profile, art, CloseMenu);
            _storage = new StorageScreenView(root, game, profile, art, CloseMenu);
            _trunk = new TrunkView(root, game.Gateway, profile, art, CloseMenu);
            _sheet = new ComputerSheetView(root, game, profile, art, CloseMenu);
            _wardrobe = new WardrobeView(root, game, profile, art, CloseMenu);
            _petShop = new PetShopView(root, game, profile, art, CloseMenu);
            _driving = new DrivingView(root, game);
            _moving = new MovingView(root, bootstrap, art, () => Open(Menu.Moving));
            _friends = new FriendsPanelView(root, bootstrap, CloseMenu);
            _names = new FriendNamesView(root, game);
            _title = new TitleView(root, bootstrap, profile, () =>
            {
                bootstrap.Play();
                CloseMenu();
            }, () => Open(Menu.Friends), () => Open(Menu.Pause));
            CloseMenu();
            game.Preferences.Changed += ApplyScale;
            ApplyScale();
            game.Screens.Requested += OnScreenRequested;
            // Un seul point d'écoute pour tous les boutons, même ceux créés plus tard.
            root.RegisterCallback<ClickEvent>(OnClicked, TrickleDown.TrickleDown);
            if (!Multiplayer.LastFarewell.HasValue) return;
            game.Notifications.Post(FriendTexts.For(Multiplayer.LastFarewell.Value));
            Multiplayer.LastFarewell = null;
        }

        private void Update()
        {
            if (_game == null || _open == Menu.Moving) return;

            if (_game.IsAtTitle)
            {
                if (_open != Menu.Title && _game.Player.Input.PausePressed) CloseMenu();
                return;
            }
            if (_open == Menu.None && _game.Player.Input.TabletPressed) _game.Screens.Open(GameScreen.Tablet);
            else if (_open == Menu.None && _game.Player.Input.FriendsPressed) Open(Menu.Friends);
            else if (_game.Player.Input.PausePressed) Open(_open == Menu.None ? Menu.Pause : Menu.None);
            else if (_game.Player.Input.DebugPressed && _game.Gateway.AllowDebugCommands && (_open == Menu.None || _open == Menu.Debug))
                Open(_open == Menu.None ? Menu.Debug : Menu.None);
        }

        /// <summary>Une interface plus grande revient à dessiner pour un écran plus petit.</summary>
        private void ApplyScale() => GetComponent<UIDocument>().panelSettings.referenceResolution = Vector2Int.RoundToInt(new Vector2(1920f, 1080f) * 100f / _game.Preferences.InterfaceScale);

        private void LateUpdate() => _names?.Refresh();

        private void OnScreenRequested(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.PersonalDesktop:
                case GameScreen.Tablet:
                    _desktop.SelectMachine(screen);
                    Open(Menu.Desktop);
                    break;
                case GameScreen.ComputerSheet: Open(Menu.ComputerSheet); break;
                case GameScreen.Wardrobe: Open(Menu.Wardrobe); break;
                case GameScreen.PetShop: Open(Menu.PetShop); break;
                case GameScreen.Trunk: Open(Menu.Trunk); break;
                case GameScreen.Storage: Open(Menu.Storage); break;
            }
        }

        private void OnClicked(ClickEvent click)
        {
            if (click.target is VisualElement element && (element is Button || element.GetFirstAncestorOfType<Button>() != null)) _game.Sounds.Play(SoundId.Bouton);
        }

        /// <summary>Ferme le menu ouvert : on retrouve la partie, ou le menu d'accueil.</summary>
        private void CloseMenu() => Open(_game.IsAtTitle ? Menu.Title : Menu.None);

        private void Open(Menu menu)
        {
            _open = menu;
            _pause.SetOpen(menu == Menu.Pause);
            _debug.SetOpen(menu == Menu.Debug);
            _desktop.SetOpen(menu == Menu.Desktop);
            _storage.SetOpen(menu == Menu.Storage);
            _sheet.SetOpen(menu == Menu.ComputerSheet);
            _trunk.SetOpen(menu == Menu.Trunk);
            _wardrobe.SetOpen(menu == Menu.Wardrobe);
            _petShop.SetOpen(menu == Menu.PetShop);
            _friends.SetOpen(menu == Menu.Friends);
            _title.SetOpen(_game.IsAtTitle && menu != Menu.Moving);
            _hud.SetVisible(!_game.IsAtTitle && menu != Menu.Desktop && menu != Menu.ComputerSheet && menu != Menu.Moving && menu != Menu.Wardrobe && menu != Menu.PetShop);
            _game.Player.Input.SetGameplayEnabled(menu == Menu.None);
        }
    }
}
