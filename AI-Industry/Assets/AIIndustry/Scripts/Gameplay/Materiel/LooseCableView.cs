using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Câble en attente à côté de l'alimentation, visible tant qu'il reste quelque chose à brancher.</summary>
    public sealed class LooseCableView : WorkbenchInteractable
    {
        [SerializeField] private GameObject coil;

        protected override string EmptyHandsAction => "Brancher";
        protected override string EmptyHandsName => Computer.NextCable is CableKind cable ? HardwareTexts.Name(cable) : base.EmptyHandsName;

        public override void Refresh() => coil.SetActive(Computer.NextCable != null);

        protected override void InteractEmptyHands(IGameGateway gateway) => gateway.Send(new ConnectCableCommand());
    }
}
