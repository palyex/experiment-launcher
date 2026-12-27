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
        private enum Menu { None, Pause, Debug, Desktop, Storage, Assembly }

        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private InterfaceArt art;

        private LocalGame _game;
        private HudView _hud;
        private NotificationView _notifications;
        private PauseMenuView _pause;
        private DebugPanelView _debug;
        private DesktopView _desktop;
        private StorageScreenView _storage;
        private AssemblyView _assembly;
        private Menu _open;

        private void Awake() => bootstrap.Ready += OnGameReady;

        private void OnDestroy()
        {
            if (bootstrap != null) bootstrap.Ready -= OnGameReady;
            if (_game == null) return;
            _game.Screens.Requested -= OnScreenRequested;
            _hud.Dispose();
            _notifications.Dispose();
            _desktop.Dispose();
            _storage.Dispose();
            _assembly.Dispose();
        }

        private void OnGameReady(LocalGame game)
        {
            if (!game.Gateway.TryGetProfile(game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile)) return;
            _game = game;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Query<Button>().ForEach(button => button.Bare());
            _hud = new HudView(root, game, profile);
            _notifications = new NotificationView(root, game);
            _pause = new PauseMenuView(root, game, CloseMenu);
            _debug = new DebugPanelView(root, game, bootstrap.RestartFromZero);
            _desktop = new DesktopView(root, game, profile, art, CloseMenu);
            _storage = new StorageScreenView(root, game, profile, art, CloseMenu);
            _assembly = new AssemblyView(root, game, profile, art, CloseMenu);
            game.Screens.Requested += OnScreenRequested;
            // Un seul point d'écoute pour tous les boutons, même ceux créés plus tard.
            root.RegisterCallback<ClickEvent>(OnClicked, TrickleDown.TrickleDown);
            game.Notifications.Post("Échap : menu et commandes");
        }

        private void Update()
        {
            if (_game == null) return;

            if (_game.Player.Input.PausePressed) Open(_open == Menu.None ? Menu.Pause : Menu.None);
            else if (_game.Player.Input.DebugPressed && _game.Gateway.AllowDebugCommands && (_open == Menu.None || _open == Menu.Debug))
                Open(_open == Menu.None ? Menu.Debug : Menu.None);
        }

        private void OnScreenRequested(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.PersonalDesktop:
                case GameScreen.WorkbenchDesktop:
                    _desktop.SelectMachine(screen == GameScreen.WorkbenchDesktop);
                    Open(Menu.Desktop);
                    break;
                case GameScreen.Assembly: Open(Menu.Assembly); break;
                case GameScreen.Storage: Open(Menu.Storage); break;
            }
        }

        private void OnClicked(ClickEvent click)
        {
            if (click.target is VisualElement element && (element is Button || element.GetFirstAncestorOfType<Button>() != null)) _game.Sounds.Play(SoundId.Bouton);
        }

        private void CloseMenu() => Open(Menu.None);

        private void Open(Menu menu)
        {
            _open = menu;
            _pause.SetOpen(menu == Menu.Pause);
            _debug.SetOpen(menu == Menu.Debug);
            _desktop.SetOpen(menu == Menu.Desktop);
            _storage.SetOpen(menu == Menu.Storage);
            _assembly.SetOpen(menu == Menu.Assembly);
            _hud.SetVisible(menu != Menu.Desktop && menu != Menu.Assembly);
            _game.Player.Input.SetGameplayEnabled(menu == Menu.None);
        }
    }
}
