using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Prise murale ou box internet. Elle s'éclaire quand le joueur tient le bon câble : en vert si le câble
    /// peut aller du PC jusqu'à elle, en rouge s'il est trop court.
    /// </summary>
    public sealed class SocketView : HardwareInteractable
    {
        [Tooltip("Identifiant unique dans ce local.")]
        [SerializeField] private string socketId = "";
        [SerializeField] private SocketKind kind;
        [Tooltip("Endroit exact où la fiche entre. Sa direction « avant » entre dans la prise.")]
        [SerializeField] private Transform plugPoint;
        [SerializeField] private Renderer marker;
        [SerializeField] private Material reachable;
        [SerializeField] private Material tooFar;

        public string SocketId => socketId;
        public Transform PlugPoint => plugPoint;
        public override string ActionText => "Brancher";
        public override string DisplayName => kind == SocketKind.Power ? "à cette prise" : "à la box internet";
        public override bool IsAvailable => HeldCord != null;

        private ProductDefinition HeldCord => Hardware.Held?.Product is ProductDefinition product
            && product.Category == (kind == SocketKind.Power ? ComponentCategory.PowerCord : ComponentCategory.NetworkCable) ? product : null;

        public SocketDefinition CreateDefinition(Transform space)
        {
            Vector3 local = space.InverseTransformPoint(plugPoint.position);
            return new SocketDefinition(socketId, kind, local.x, local.y, local.z);
        }

        public override void Refresh()
        {
            ProductDefinition cord = HeldCord;
            marker.gameObject.SetActive(cord != null);
            if (cord == null) return;
            bool fits = Hardware.Computer.Installed(ComponentCategory.Case) != null && Context.Space.Layout.Reach(kind, Hardware.ComputerPlacement, cord.LengthMm, socketId) != null;
            marker.sharedMaterial = fits ? reachable : tooFar;
        }

        public override void Interact(IGameGateway gateway) => gateway.Send(new InstallHeldCommand(socketId));

        private void Update()
        {
            if (marker.gameObject.activeSelf) marker.transform.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(Time.time * 5f));
        }
    }
}
