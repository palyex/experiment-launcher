using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Place d'un PC dans une vitrine ouverte. On ne la vise que si elle est vide et que l'on porte un PC.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ShowcaseSlot : HardwareInteractable
    {
        [SerializeField] private ShowcaseView showcase;
        [SerializeField] private int slot;

        private BoxCollider _volume;

        public bool IsWanted => Hardware != null && Hardware.Hands == HandsContent.Computer && showcase.IsInstalled && showcase.ComputerIn(slot) == null;
        public override string DisplayName => "le PC dans la vitrine";
        public override string ActionText => "Exposer";
        public override bool IsAvailable => IsWanted;

        public override void Refresh()
        {
            if (_volume == null) _volume = GetComponent<BoxCollider>();
            _volume.enabled = IsWanted;
        }

        public override void Interact(IGameGateway gateway) => Fill(gateway);

        /// <summary>Pose le PC exactement à sa place, bien droit, côté vitré vers la pièce.</summary>
        public void Fill(IGameGateway gateway)
        {
            showcase.Doors[slot].SetOpen(true);
            gateway.Send(new PlaceHeldCommand(showcase.SlotPlacement(slot)));
        }
    }
}
