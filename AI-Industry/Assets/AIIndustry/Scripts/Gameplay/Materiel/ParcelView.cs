using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Un emplacement de la zone de livraison, avec son carton quand un colis y est arrivé.</summary>
    public sealed class ParcelView : HardwareInteractable
    {
        [Tooltip("Numéro de l'emplacement, à partir de 0.")]
        [SerializeField] private int slot;
        [SerializeField] private GameObject box;

        private IReadOnlyHardwareItem _parcel;

        public override string ActionText => "Déballer";
        public override string DisplayName => _parcel != null ? _parcel.Product.Name : base.DisplayName;

        public override void Refresh()
        {
            _parcel = Hardware.Items.FirstOrDefault(item => item.Place == ItemPlace.Parcel && item.ParcelSlot == slot);
            box.SetActive(_parcel != null);
        }

        public override void Interact(IGameGateway gateway)
        {
            if (_parcel != null) gateway.Send(new UnpackParcelCommand(_parcel.Id));
        }
    }
}
