using System;

namespace AIIndustry.Gameplay
{
    public enum GameScreen
    {
        None = 0,
        Shop,
        Storage
    }

    /// <summary>Permet à un objet du décor de demander l'ouverture d'un écran, sans connaître l'interface.</summary>
    public sealed class ScreenChannel
    {
        public event Action<GameScreen> Requested;

        public void Open(GameScreen screen) => Requested?.Invoke(screen);
    }
}
