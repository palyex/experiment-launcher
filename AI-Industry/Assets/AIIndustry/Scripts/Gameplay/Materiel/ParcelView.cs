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
        [SerializeField] private GameObject box;

        private int _waiting;

        public override string ActionText => "Ramasser";
        public override string DisplayName => _waiting > 1 ? $"les {_waiting} colis" : "le colis";

        public override void Refresh()
        {
            _waiting = Hardware.Items.Count(item => item.Place == ItemPlace.Parcel);
            box.SetActive(Hardware.Items.Any(item => item.Place == ItemPlace.Parcel && item.ParcelSlot == slot));
        }

        public override void Interact(IGameGateway gateway) => gateway.Send(new PickUpParcelsCommand());
    }
}
