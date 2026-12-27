using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Messages courts en haut à droite, dont les raisons de refus d'une action.</summary>
    internal sealed class NotificationView
    {
        private const int MaxVisible = 4;
        private const long DurationMs = 4000;
        private const long FadeMs = 220;

        private readonly VisualElement _container;
        private readonly LocalGame _game;

        public NotificationView(VisualElement root, LocalGame game)
        {
            _container = root.Q("notifications");
            _game = game;
            game.Notifications.Posted += Show;
            game.Gateway.CommandRejected += OnRejected;
            game.Gateway.HardwareChanged += OnHardwareChanged;
        }

        public void Dispose()
        {
            _game.Notifications.Posted -= Show;
            _game.Gateway.CommandRejected -= OnRejected;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnRejected(RejectionReason reason) => Show(RejectionTexts.For(reason));

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            switch (change.Change)
            {
                case HardwareChange.Ordered: Show($"{change.Item.Product.Name} commandé. Livraison devant la maison."); break;
                case HardwareChange.Delivered: Show($"{change.Item.Product.Name} livré sur le parking."); break;
                case HardwareChange.Returned: Show($"{change.Item.Product.Name} renvoyé et remboursé."); break;
                case HardwareChange.Started: Show("La machine démarre."); break;
            }
        }

        private void Show(string message)
        {
            // Répéter la même action relance le message au lieu de l'empiler.
            for (int i = _container.childCount - 1; i >= 0; i--)
                if (((Label)_container[i]).text == message) _container.RemoveAt(i);
            while (_container.childCount >= MaxVisible) _container.RemoveAt(0);

            var label = new Label(message) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("notification");
            _container.Add(label);
            label.schedule.Execute(() => label.AddToClassList("notification--visible")).ExecuteLater(20);
            label.schedule.Execute(() => label.RemoveFromClassList("notification--visible")).ExecuteLater(DurationMs);
            label.schedule.Execute(label.RemoveFromHierarchy).ExecuteLater(DurationMs + FadeMs);
        }
    }
}
