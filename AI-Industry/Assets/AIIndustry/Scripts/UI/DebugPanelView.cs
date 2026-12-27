using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Panneau F1 : essaie l'argent et recommence une partie sans attendre les contrats.
    /// N'existe pas dans la version finale, où la partie refuserait de toute façon ces commandes.
    /// </summary>
    internal sealed class DebugPanelView
    {
        private readonly VisualElement _panel;
        private readonly bool _available;

        public DebugPanelView(VisualElement root, LocalGame game, System.Action restart)
        {
            _panel = root.Q("test");
            _available = game.Gateway.AllowDebugCommands;
            if (!_available)
            {
                _panel.RemoveFromHierarchy();
                return;
            }
            root.Q<Button>("test-gagner").clicked += () => game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(100)));
            root.Q<Button>("test-depenser").clicked += () => game.Gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(-150)));
            root.Q<Button>("test-niveau").clicked += () => game.Gateway.Send(new DebugLevelUpCommand());
            root.Q<Button>("test-heure").clicked += () => game.Gateway.Send(new DebugSkipHoursCommand(3));
            root.Q<Button>("test-meteo").clicked += () =>
                game.Gateway.Send(new DebugWeatherCommand((Weather)(((int)game.Gateway.World.Weather + 1) % System.Enum.GetValues(typeof(Weather)).Length)));
            root.Q<Button>("test-recommencer").clicked += restart;
        }

        public bool IsOpen { get; private set; }

        public void SetOpen(bool open)
        {
            IsOpen = open && _available;
            _panel.EnableInClassList("test--visible", IsOpen);
        }
    }
}
