using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Porte d'un client du village. On y remet le PC qu'il a commandé ; un faisceau la signale tant qu'une livraison l'attend.</summary>
    public sealed class CustomerView : Interactable
    {
        [Tooltip("Identifiant du client dans OrderCatalog.")]
        [SerializeField] private string customerId;
        [Tooltip("Faisceau visible de loin.")]
        [SerializeField] private GameObject beacon;

        private IGameGateway _gateway;
        private IReadOnlyPlayerProfile _profile;
        private NotificationChannel _notifications;

        public string CustomerId => customerId;
        private IReadOnlyPcOrder Order => _profile?.Orders.Find(customerId);
        public bool IsWaiting => Order != null && Order.IsAccepted;

        public override string ActionText => IsWaiting ? "Livrer le PC" : "Sonner";

        public void Initialize(IGameGateway gateway, IReadOnlyPlayerProfile profile, NotificationChannel notifications)
        {
            _gateway = gateway;
            _profile = profile;
            _notifications = notifications;
            gateway.ClientsChanged += OnClientsChanged;
            beacon.SetActive(IsWaiting);
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.ClientsChanged -= OnClientsChanged;
        }

        private void OnClientsChanged(ClientsChanged change)
        {
            if (change.Owner == _gateway.LocalPlayer) beacon.SetActive(IsWaiting);
        }

        public override void Interact(IGameGateway gateway)
        {
            if (IsWaiting) gateway.Send(new DeliverOrderCommand(customerId));
            else _notifications?.Post(Order != null ? $"{DisplayName} aimerait un PC. Acceptez sa commande dans l'application Clients." : $"{DisplayName} n'attend pas de PC en ce moment.");
        }
    }
}
