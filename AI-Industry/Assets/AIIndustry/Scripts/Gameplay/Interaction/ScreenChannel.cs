using System;

namespace AIIndustry.Gameplay
{
    public enum GameScreen
    {
        None = 0,
        /// <summary>Vieil ordinateur du bureau.</summary>
        PersonalDesktop,
        /// <summary>Machine montée par le joueur.</summary>
        BuiltDesktop,
        /// <summary>Tablette que le joueur a toujours sur lui.</summary>
        Tablet,
        Storage,
        /// <summary>Fiche du PC monté : pièces, état, réglages.</summary>
        ComputerSheet
    }

    /// <summary>Permet à un objet du décor de demander l'ouverture d'un écran, sans connaître l'interface.</summary>
    public sealed class ScreenChannel
    {
        public event Action<GameScreen> Requested;

        public void Open(GameScreen screen) => Requested?.Invoke(screen);
    }
}
