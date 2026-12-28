using System;

namespace AIIndustry.Gameplay
{
    public enum GameScreen
    {
        None = 0,
        /// <summary>Vieil ordinateur du bureau.</summary>
        PersonalDesktop,
        /// <summary>Tablette que le joueur a toujours sur lui.</summary>
        Tablet,
        Storage,
        /// <summary>Fiche du PC monté : pièces, état, réglages.</summary>
        ComputerSheet,
        /// <summary>Essayage du magasin de vêtements.</summary>
        Wardrobe,
        PetShop,
        /// <summary>Coffre de son véhicule.</summary>
        Trunk
    }

    /// <summary>Permet à un objet du décor de demander l'ouverture d'un écran, sans connaître l'interface.</summary>
    public sealed class ScreenChannel
    {
        public event Action<GameScreen> Requested;

        public void Open(GameScreen screen) => Requested?.Invoke(screen);
    }
}
