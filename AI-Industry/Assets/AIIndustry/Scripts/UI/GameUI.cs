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
        [SerializeField] private GameBootstrap bootstrap;

        private LocalGame _game;
        private HudView _hud;
        private NotificationView _notifications;
        private PauseMenuView _pause;
        private DebugPanelView _debug;

        private void Awake() => bootstrap.Ready += OnGameReady;

        private void OnDestroy()
        {
            if (bootstrap != null) bootstrap.Ready -= OnGameReady;
            _hud?.Dispose();
            _notifications?.Dispose();
        }

        private void OnGameReady(LocalGame game)
        {
            _game = game;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _hud = new HudView(root, game);
            _notifications = new NotificationView(root, game);
            _pause = new PauseMenuView(root, game, () => OpenMenus(pause: false, debug: false));
            _debug = new DebugPanelView(root, game);
            game.Notifications.Post("Échap : menu et commandes");
        }

        private void Update()
        {
            if (_game == null) return;

            if (_game.Player.Input.PausePressed)
            {
                bool anyOpen = _pause.IsOpen || _debug.IsOpen;
                OpenMenus(pause: !anyOpen, debug: false);
            }
            else if (_game.Player.Input.DebugPressed && !_pause.IsOpen)
            {
                OpenMenus(pause: false, debug: !_debug.IsOpen);
            }
        }

        private void OpenMenus(bool pause, bool debug)
        {
            _pause.SetOpen(pause);
            _debug.SetOpen(debug);
            _game.Player.Input.SetGameplayEnabled(!_pause.IsOpen && !_debug.IsOpen);
        }
    }
}
