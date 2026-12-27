using UnityEngine;
using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Écran de l'ordinateur personnel : ouvre la boutique quand l'ordinateur est allumé.</summary>
    public sealed class ShopTerminalView : HardwareInteractable
    {
        [Tooltip("Ordinateur qui doit être allumé.")]
        [SerializeField] private DeviceView computer;

        public override string ActionText => computer.State.IsRunning ? "Ouvrir" : "Regarder";
        public override string DisplayName => computer.State.IsRunning ? "Boutique en ligne" : base.DisplayName;

        public override void Interact(IGameGateway gateway)
        {
            if (computer.State.IsRunning) Context.Screens.Open(GameScreen.Shop);
            else Context.Notifications.Post("L'écran est noir. Allumez l'ordinateur, à droite de l'écran.");
        }
    }
}
