using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Bouton du boîtier monté. Il se place sur le boîtier choisi et s'éclaire en marche.</summary>
    public sealed class PowerButtonView : WorkbenchInteractable
    {
        [SerializeField] private WorkbenchSlotView caseSlot;
        [SerializeField] private GameObject button;
        [SerializeField] private Renderer ring;
        [SerializeField] private Material runningMaterial;
        [SerializeField] private Material stoppedMaterial;

        protected override string EmptyHandsAction => Computer.IsRunning ? "Arrêter" : "Démarrer";

        public override void Refresh()
        {
            caseSlot.Refresh(); // le boîtier doit être en place avant d'y poser le bouton
            Transform point = caseSlot.Model != null ? caseSlot.Model.PowerButtonPoint : null;
            button.SetActive(point != null);
            if (point != null) transform.position = point.position;
            ring.sharedMaterial = Computer.IsRunning ? runningMaterial : stoppedMaterial;
        }

        protected override void InteractEmptyHands(IGameGateway gateway) => gateway.Send(new ToggleComputerCommand());
    }
}
