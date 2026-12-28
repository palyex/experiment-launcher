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
    public class SocketView : HardwareInteractable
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

        [Tooltip("Ports côte à côte, écartés de « portGap » mètres.")]
        [SerializeField, Min(1)] private int ports = 1;
        [SerializeField] private float portGap = 0.017f;

        private SocketDefinition _definition;

        public string SocketId { get => socketId; protected set => socketId = value; }
        public Transform PlugPoint => plugPoint;

        private ComponentCategory Cord => kind == SocketKind.Power ? ComponentCategory.PowerCord : ComponentCategory.NetworkCable;

        /// <summary>Le joueur tient par le bout un câble qui va dans ce genre de prise.</summary>
        protected bool IsWanted => Hardware.Hands == HandsContent.CableEnd && Hardware.EndCord == Cord;

        /// <summary>Le joueur tient un câble neuf, pas encore fixé à un PC.</summary>
        protected bool IsTooEarly => Hardware.Held?.Product.Category == Cord;

        private IReadOnlyComputer Plugged => Hardware.Computers.LastOrDefault(computer => !computer.IsCarried && computer.Build.PluggedInto(Cord) == socketId);

        public override string ActionText => IsWanted || IsTooEarly ? "Brancher" : "Débrancher";
        public override string DisplayName => !IsWanted && !IsTooEarly ? HardwareTexts.WithArticle(Cord)
            : kind == SocketKind.Network ? "à la box internet" : _definition != null && !Hardware.IsFree(_definition) ? "à cette prise, déjà occupée" : "à cette prise";
        public override bool IsAvailable => IsWanted || IsTooEarly || Hardware.Hands == HandsContent.Empty && Plugged != null;

        public SocketDefinition CreateDefinition(Transform space)
        {
            Vector3 local = space.InverseTransformPoint(plugPoint.position);
            return new SocketDefinition(socketId, kind, local.x, local.y, local.z, extraRank);
        }

        /// <summary>Où entre la fiche du PC de ce rang. L'avant sort de la prise.</summary>
        public virtual Pose PlugPose(int rank) => new Pose(plugPoint.position + plugPoint.right * (rank % ports * portGap), Quaternion.LookRotation(-plugPoint.forward, plugPoint.up));

        public override void Refresh()
        {
            _definition ??= Context.Space.Layout.Sockets.First(socket => socket.Id == socketId);
            gameObject.SetActive(Context.Space.Layout.IsInstalled(_definition, Context.Profile.Energy.ExtraSockets));
            ShowMarker(IsWanted, IsWanted && IsInReach);
        }

        /// <summary>Le câble tenu peut relier son PC à cette prise.</summary>
        protected bool IsInReach => Hardware.SocketFor(Hardware.EndComputer, Hardware.EndComputer.Build.Installed(Cord).Product, socketId) != null;

        protected void ShowMarker(bool isShown, bool isGood)
        {
            marker.gameObject.SetActive(isShown);
            marker.sharedMaterial = isGood ? reachable : tooFar;
        }

        public override void Interact(IGameGateway gateway)
        {
            if (IsWanted) gateway.Send(new PlugEndCommand(socketId));
            else if (IsTooEarly) Context.Notifications.Post("Fixez d'abord ce câble à votre PC, puis revenez brancher l'autre bout ici.");
            else gateway.Send(new TakeCableEndCommand(Plugged.Id, Cord));
        }

        private void Update()
        {
            if (marker.gameObject.activeSelf) marker.transform.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(Time.time * 5f));
        }
    }
}
