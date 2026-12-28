using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Écran du vieil ordinateur : ouvre son bureau en plein écran quand il est allumé.</summary>
    public sealed class ComputerScreenView : HardwareInteractable
    {
        [SerializeField] private DeviceView computer;

        public override bool IsForFriends => false;
        public override bool IsAvailable => Hardware.Hands == HandsContent.Empty;
        public override string ActionText => computer.State.IsRunning ? "Utiliser" : "Regarder";
        public override string DisplayName => "l'ordinateur";

        public override void Interact(IGameGateway gateway)
        {
            if (computer.State.IsRunning) Context.Screens.Open(GameScreen.PersonalDesktop);
            else Context.Notifications.Post("L'écran est noir. Allumez l'ordinateur, à droite de l'écran.");
        }
    }
}
