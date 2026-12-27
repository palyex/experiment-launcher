using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Objet qui affiche simplement un message, comme la porte tant qu'aucun autre local n'est débloqué.</summary>
    public sealed class InfoInteractable : Interactable
    {
        [SerializeField] private string actionText = "Examiner";
        [SerializeField, TextArea] private string message = "";

        private NotificationChannel _notifications;

        public override string ActionText => actionText;

        public void Initialize(NotificationChannel notifications) => _notifications = notifications;

        public override void Interact(IGameGateway gateway) => _notifications?.Post(message);
    }
}
