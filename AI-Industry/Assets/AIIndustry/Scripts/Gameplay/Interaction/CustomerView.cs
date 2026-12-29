using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Porte d'un client. Au village, on y remet le PC qu'il a commandé ; aux îles, on sonne et il fait entrer pour l'installer (voir CustomerRoom).
    /// Un faisceau la signale de loin tant qu'une livraison l'attend.
    /// </summary>
    public sealed class CustomerView : Interactable
    {
        private const float BeaconDistance = 11f;

        [Tooltip("Identifiant du client dans OrderCatalog.")]
        [SerializeField] private string customerId;
        [Tooltip("Faisceau visible de loin.")]
        [SerializeField] private GameObject beacon;
        [Tooltip("Pièce où l'on installe son PC. Vide : on le remet à la porte.")]
        [SerializeField] private CustomerRoom room;

        private IGameGateway _gateway;
        private IReadOnlyPlayerProfile _profile;
        private NotificationChannel _notifications;
        private Func<IEnumerable<PlayerId>> _friends;
        private SoundPlayer _sounds;
        private Collider _shape;

        public string CustomerId => customerId;

        /// <summary>Pièce où l'on installe son PC, ou null s'il le prend sur le pas de la porte.</summary>
        public CustomerRoom Room => room;
        private IReadOnlyPcOrder Order => _profile?.Orders.Find(customerId);
        public bool IsWaiting => Seller.HasValue && CanAct;

        /// <summary>Joueur dont c'est le client : soi d'abord, puis un ami que l'on peut aider, puis celui dont le PC est déjà installé ici.</summary>
        public PlayerId? Seller
        {
            get
            {
                if (_gateway == null) return null;
                // Le PC que l'on porte dit pour qui l'on vient.
                PlayerId carrier = _gateway.WorkOf(_gateway.LocalPlayer).Owner, me = _gateway.LocalPlayer;
                if (carrier != me && _gateway.TryGetProfile(carrier, out IReadOnlyPlayerProfile friend) && friend.Orders.Find(customerId)?.IsAccepted == true && friend.Access.Allows(me, AccessRight.Deliver)) return carrier;
                if (Order != null && Order.IsAccepted) return me;
                PlayerId? shown = null;
                foreach (PlayerId id in _friends())
                {
                    if (id == me || !_gateway.TryGetProfile(id, out IReadOnlyPlayerProfile host) || host.Orders.Find(customerId) is not IReadOnlyPcOrder order || !order.IsAccepted) continue;
                    if (host.Access.Allows(me, AccessRight.Deliver)) return id;
                    if (order.Installed != null) shown ??= id;
                }
                return shown;
            }
        }

        internal IReadOnlyPlayerProfile SellerProfile => Seller is PlayerId id && _gateway.TryGetProfile(id, out IReadOnlyPlayerProfile host) ? host : null;
        internal IReadOnlyPcOrder SellerOrder => SellerProfile?.Orders.Find(customerId);

        /// <summary>Vrai si le joueur de cet ordinateur peut faire cette livraison.</summary>
        internal bool CanAct => Seller is PlayerId id && (id == _gateway.LocalPlayer || SellerProfile?.Access.Allows(_gateway.LocalPlayer, AccessRight.Deliver) == true);
        internal bool IsCarrying => _gateway != null && _gateway.WorkOf(_gateway.LocalPlayer).Hardware.CarriedMachine != null;

        public override bool IsAvailable => room == null || (room.HasDoor ? !room.IsOpen : room.Step == InstallStep.None);
        public override string ActionText => room == null && IsWaiting ? "Livrer le PC" : "Sonner";

        public void Initialize(IGameGateway gateway, IReadOnlyPlayerProfile profile, NotificationChannel notifications, Func<IEnumerable<PlayerId>> friends, SoundPlayer sounds)
        {
            _friends = friends;
            _gateway = gateway;
            _profile = profile;
            _notifications = notifications;
            _sounds = sounds;
            _shape = GetComponent<Collider>();
            if (room != null) room.Initialize(this, notifications, sounds);
            gateway.ClientsChanged += OnClientsChanged;
            beacon.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.ClientsChanged -= OnClientsChanged;
        }

        private void OnClientsChanged(ClientsChanged change)
        {
            if (room != null && change.Change == ClientChange.OrderDelivered && change.Customer?.Id == customerId) room.Finish();
        }

        private void Update()
        {
            if (_gateway == null) return;
            // De près, le faisceau éblouirait : la porte se voit toute seule.
            Vector3 away = Camera.main != null ? Camera.main.transform.position - transform.position : Vector3.zero;
            away.y = 0f;
            bool isShown = IsWaiting && away.sqrMagnitude > BeaconDistance * BeaconDistance;
            if (beacon.activeSelf != isShown) beacon.SetActive(isShown);
            if (room != null && room.HasDoor && _shape.enabled == room.IsOpen) _shape.enabled = !room.IsOpen;
        }

        internal void Send(IGameCommand command)
        {
            if (Seller is PlayerId seller) _gateway.Send(seller == _gateway.LocalPlayer ? command : new ActForCommand(seller, command));
        }

        public override void Interact(IGameGateway gateway)
        {
            if (room != null) _sounds.PlayAt(SoundId.Sonnette, transform.position);
            if (!IsWaiting) _notifications?.Post(Order != null ? $"{DisplayName} aimerait un PC. Acceptez sa commande dans l'application Clients." : $"{DisplayName} n'attend pas de PC en ce moment.");
            else if (room != null) room.Ring();
            else Send(new DeliverOrderCommand(customerId));
        }
    }
}
