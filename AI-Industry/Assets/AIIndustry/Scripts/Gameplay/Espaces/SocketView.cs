using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Prise murale ou box internet. Elle s'éclaire quand le joueur tient le bon câble : en vert si le câble
    /// peut y relier un PC, en rouge s'il est trop court ou si elle est déjà prise. Une prise ajoutée par
    /// l'électricien reste cachée jusqu'à la fin des travaux.
    /// </summary>
    public sealed class SocketView : HardwareInteractable
    {
        [Tooltip("Identifiant unique dans ce local.")]
        [SerializeField] private string socketId = "";
        [SerializeField] private SocketKind kind;
        [Tooltip("0 : déjà là en arrivant. Sinon, rang dans l'ordre où l'électricien ajoute les prises.")]
        [SerializeField, Min(0)] private int extraRank;
        [Tooltip("Endroit exact où la fiche entre. Sa direction « avant » entre dans la prise.")]
        [SerializeField] private Transform plugPoint;
        [SerializeField] private Renderer marker;
        [SerializeField] private Material reachable;
        [SerializeField] private Material tooFar;

        private SocketDefinition _definition;

        public string SocketId => socketId;
        public Transform PlugPoint => plugPoint;
        public override string ActionText => "Brancher";
        public override string DisplayName => kind == SocketKind.Network ? "à la box internet" : _definition != null && !Hardware.IsFree(_definition) ? "à cette prise, déjà occupée" : "à cette prise";
        public override bool IsAvailable => HeldCord != null;

        private ProductDefinition HeldCord => Hardware.Held?.Product is ProductDefinition product
            && product.Category == (kind == SocketKind.Power ? ComponentCategory.PowerCord : ComponentCategory.NetworkCable) ? product : null;

        public SocketDefinition CreateDefinition(Transform space)
        {
            Vector3 local = space.InverseTransformPoint(plugPoint.position);
            return new SocketDefinition(socketId, kind, local.x, local.y, local.z, extraRank);
        }

        /// <summary>Le PC que ce câble relierait ici : le plus proche de ceux qui l'attendent, ou null.</summary>
        private IReadOnlyComputer FindComputer(ProductDefinition cord) => Hardware.Computers
            .Where(computer => !computer.IsCarried && computer.Build.CanInstall(cord).IsAccepted && Hardware.SocketFor(computer, cord, socketId) != null)
            .OrderBy(computer => SpaceLayout.Distance(_definition, computer.Placement)).FirstOrDefault();

        public override void Refresh()
        {
            _definition ??= Context.Space.Layout.Sockets.First(socket => socket.Id == socketId);
            gameObject.SetActive(Context.Space.Layout.IsInstalled(_definition, Context.Profile.Energy.ExtraSockets));
            ProductDefinition cord = HeldCord;
            marker.gameObject.SetActive(cord != null);
            if (cord == null) return;
            marker.sharedMaterial = FindComputer(cord) != null ? reachable : tooFar;
        }

        public override void Interact(IGameGateway gateway)
        {
            // Sans PC qui convienne, on demande quand même pour celui en montage : la partie dira ce qui ne va pas.
            IReadOnlyComputer computer = FindComputer(HeldCord) ?? Hardware.Current;
            gateway.Send(new InstallHeldCommand(computer?.Id ?? 0, socketId));
        }

        private void Update()
        {
            if (marker.gameObject.activeSelf) marker.transform.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(Time.time * 5f));
        }
    }
}
