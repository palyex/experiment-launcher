using System;

namespace AIIndustry.Gameplay
{
    /// <summary>Messages courts destinés au joueur local. L'interface s'y abonne pour les afficher.</summary>
    public sealed class NotificationChannel
    {
        public event Action<string> Posted;

        public void Post(string message)
        {
            if (!string.IsNullOrWhiteSpace(message)) Posted?.Invoke(message);
        }
    }
}
