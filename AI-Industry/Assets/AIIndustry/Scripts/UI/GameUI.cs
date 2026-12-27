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
        private enum Menu { None, Pause, Debug, Shop, Storage }

        [SerializeField] private GameBootstrap bootstrap;

        private LocalGame _game;
        private HudView _hud;
        private BuildSheetView _buildSheet;
        private NotificationView _notifications;
        private PauseMenuView _pause;
        private DebugPanelView _debug;
        private ShopView _shop;
        private StorageScreenView _storage;
        private Menu _open;

        private void Awake() => bootstrap.Ready += OnGameReady;

        private void OnDestroy()
        {
            if (bootstrap != null) bootstrap.Ready -= OnGameReady;
            if (_game == null) return;
            _game.Screens.Requested -= OnScreenRequested;
            _hud.Dispose();
            _buildSheet.Dispose();
            _notifications.Dispose();
            _shop.Dispose();
            _storage.Dispose();
        }

        private void OnGameReady(LocalGame game)
        {
            if (!game.Gateway.TryGetProfile(game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile)) return;
            _game = game;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _hud = new HudView(root, game, profile);
            _buildSheet = new BuildSheetView(root, game, profile);
            _notifications = new NotificationView(root, game);
            _pause = new PauseMenuView(root, game, CloseMenu);
            _debug = new DebugPanelView(root, game, bootstrap.RestartFromZero);
            _shop = new ShopView(root, game, profile, CloseMenu);
            _storage = new StorageScreenView(root, game, profile, CloseMenu);
            game.Screens.Requested += OnScreenRequested;
            root.Query<Button>().ForEach(button => button.clicked += PlayClick);
            game.Notifications.Post("Échap : menu et commandes");
        }

        private void Update()
        {
            if (_game == null) return;

            if (_game.Player.Input.PausePressed) Open(_open == Menu.None ? Menu.Pause : Menu.None);
            else if (_game.Player.Input.DebugPressed && _game.Gateway.AllowDebugCommands && (_open == Menu.None || _open == Menu.Debug))
                Open(_open == Menu.None ? Menu.Debug : Menu.None);
        }

        private void OnScreenRequested(GameScreen screen) => Open(screen == GameScreen.Shop ? Menu.Shop : Menu.Storage);

        private void PlayClick() => _game.Sounds.Play(SoundId.Bouton);

        private void CloseMenu() => Open(Menu.None);

        private void Open(Menu menu)
        {
            _open = menu;
            _pause.SetOpen(menu == Menu.Pause);
            _debug.SetOpen(menu == Menu.Debug);
            _shop.SetOpen(menu == Menu.Shop);
            _storage.SetOpen(menu == Menu.Storage);
            _game.Player.Input.SetGameplayEnabled(menu == Menu.None);
        }
    }
}
