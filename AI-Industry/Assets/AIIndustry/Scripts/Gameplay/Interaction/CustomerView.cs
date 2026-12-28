using System;
using System.Collections.Generic;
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
        private Func<IEnumerable<PlayerId>> _friends;

        public string CustomerId => customerId;
        private IReadOnlyPcOrder Order => _profile?.Orders.Find(customerId);
        public bool IsWaiting => Order != null && Order.IsAccepted || Friend != null;

        /// <summary>Ami dont c'est le client, et pour qui l'on peut livrer. Null s'il n'y en a pas.</summary>
        private PlayerId? Friend
        {
            get
            {
                if (_gateway == null) return null;
                foreach (PlayerId id in _friends())
                    if (id != _gateway.LocalPlayer && _gateway.TryGetProfile(id, out IReadOnlyPlayerProfile host) && host.Access.Allows(_gateway.LocalPlayer, AccessRight.Deliver) && host.Orders.Find(customerId)?.IsAccepted == true) return id;
                return null;
            }
        }

        public override string ActionText => IsWaiting ? "Livrer le PC" : "Sonner";

        public void Initialize(IGameGateway gateway, IReadOnlyPlayerProfile profile, NotificationChannel notifications, Func<IEnumerable<PlayerId>> friends)
        {
            _friends = friends;
            _gateway = gateway;
            _profile = profile;
            _notifications = notifications;
            gateway.ClientsChanged += OnClientsChanged;
            gateway.AccessChanged += OnAccessChanged;
            beacon.SetActive(IsWaiting);
        }

        private void OnDestroy()
        {
            if (_gateway == null) return;
            _gateway.ClientsChanged -= OnClientsChanged;
            _gateway.AccessChanged -= OnAccessChanged;
        }

        private void OnClientsChanged(ClientsChanged change) => beacon.SetActive(IsWaiting);
        private void OnAccessChanged(AccessChanged change) => beacon.SetActive(IsWaiting);

        public override void Interact(IGameGateway gateway)
        {
            // Le PC que l'on porte dit pour qui l'on vient.
            PlayerId seller = gateway.WorkOf(gateway.LocalPlayer).Owner;
            if (seller == gateway.LocalPlayer && (Order == null || !Order.IsAccepted) && Friend.HasValue) seller = Friend.Value;
            if (IsWaiting) gateway.Send(seller == gateway.LocalPlayer ? new DeliverOrderCommand(customerId) : (IGameCommand)new ActForCommand(seller, new DeliverOrderCommand(customerId)));
            else _notifications?.Post(Order != null ? $"{DisplayName} aimerait un PC. Acceptez sa commande dans l'application Clients." : $"{DisplayName} n'attend pas de PC en ce moment.");
        }
    }
}
