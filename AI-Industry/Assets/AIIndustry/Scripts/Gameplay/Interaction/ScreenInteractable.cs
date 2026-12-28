using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Objet du décor qui ouvre un écran : comptoir et portants du magasin.</summary>
    public sealed class ScreenInteractable : Interactable
    {
        [SerializeField] private string actionText = "Regarder";
        [SerializeField] private GameScreen screen;

        private ScreenChannel _screens;

        public override string ActionText => actionText;

        public void Initialize(ScreenChannel screens) => _screens = screens;

        public override void Interact(IGameGateway gateway) => _screens?.Open(screen);
    }
}
