using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Un emplacement de la zone de livraison. Viser un carton permet de ramasser tous ceux qui sont arrivés.</summary>
    public sealed class ParcelView : HardwareInteractable
    {
        [Tooltip("Numéro de l'emplacement, à partir de 0.")]
        [SerializeField] private int slot;
        [SerializeField] private CartonView box;
        [SerializeField] private BoxCollider body;

        private int _waiting;

        public override string ActionText => "Ramasser";
        public override string DisplayName => _waiting > 1 ? $"les {_waiting} colis" : "le colis";

        public override bool IsAvailable => Hardware.Hands == HandsContent.Empty || Hardware.Hands == HandsContent.Parcels;

        public override void Refresh()
        {
            _waiting = Hardware.Items.Count(item => item.Place == ItemPlace.Parcel);
            IReadOnlyHardwareItem item = Hardware.Items.FirstOrDefault(candidate => candidate.Place == ItemPlace.Parcel && candidate.ParcelSlot == slot);
            box.gameObject.SetActive(item != null);
            if (item == null) return;
            body.size = box.Show(item.Product.Category, item.Product.IsServer, CartonState.Closed, item.Product);
            body.center = new Vector3(0f, body.size.y / 2f, 0f);
        }

        public override void Interact(IGameGateway gateway) => gateway.Send(new PickUpParcelsCommand());
    }
}
