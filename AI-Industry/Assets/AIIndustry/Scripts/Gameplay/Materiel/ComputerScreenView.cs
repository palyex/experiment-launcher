using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Écran d'un ordinateur : ouvre son bureau en plein écran quand la machine est allumée.</summary>
    public sealed class ComputerScreenView : HardwareInteractable
    {
        [Tooltip("Ordinateur personnel relié à cet écran. Vide = la machine montée sur l'établi.")]
        [SerializeField] private DeviceView computer;

        private bool IsRunning => computer != null ? computer.State.IsRunning : Hardware.Computer.IsRunning;

        public override string ActionText => IsRunning ? "Utiliser" : "Regarder";
        public override string DisplayName => computer != null ? "l'ordinateur" : "votre PC";

        public override void Interact(IGameGateway gateway)
        {
            if (IsRunning) Context.Screens.Open(computer != null ? GameScreen.PersonalDesktop : GameScreen.WorkbenchDesktop);
            else Context.Notifications.Post(computer != null
                ? "L'écran est noir. Allumez l'ordinateur, à droite de l'écran."
                : "L'écran est noir. Montez et démarrez votre PC sur l'établi.");
        }
    }
}
