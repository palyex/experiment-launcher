using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Multiprise posée dans le local. Son câble rejoint tout seul la prise murale, son voyant s'allume, et l'on branche
    /// un PC sur chacune de ses prises. On la reprend quand plus rien n'y est branché.
    /// </summary>
    public sealed class PowerStripView : SocketView
    {
        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private BoxCollider body;
        [SerializeField] private CordView cord;
        [SerializeField] private Material darkSleeve;
        [SerializeField] private Material lightSleeve;

        private IReadOnlyHardwareItem _item;
        private ProductModel _model;
        private Transform[] _outlets;
        private Transform _cable;
        private SocketView _wall;
        private bool _isReady;

        /// <summary>Encombrement : largeur, hauteur, profondeur.</summary>
        public Vector3 Size { get; private set; }

        /// <summary>Vrai si son voyant est allumé.</summary>
        public bool IsPowered => _item.WallSocket != null;
        public CordView Cord => cord;

        private IEnumerable<IReadOnlyComputer> Users => Hardware.Computers.Where(computer => computer.Build.PluggedInto(ComponentCategory.PowerCord) == SocketId);
        private int Free => _item.Product.Outlets - Users.Count();
        private bool IsUsed => Users.Any(computer => !computer.IsCarried);

        public override bool IsAvailable => IsWanted || IsTooEarly || Hardware.Hands == HandsContent.Empty;
        public override string ActionText => IsWanted || IsTooEarly ? "Brancher" : IsUsed ? "Débrancher" : "Prendre";
        public override string DisplayName => !IsWanted && !IsTooEarly ? IsUsed ? HardwareTexts.Name(Hardware, Last) : "la multiprise"
            : !IsPowered ? "à la multiprise, sans courant" : Free == 0 ? "à la multiprise, complète" : $"à la multiprise, {Free} {(Free > 1 ? "prises libres" : "prise libre")}";

        private IReadOnlyComputer Last => Users.Last(computer => !computer.IsCarried);

        public void Show(SpaceContext context, IReadOnlyHardwareItem item, bool isNew)
        {
            _item = item;
            _isReady = isNew;
            _model = models.Create(item.Product, transform);
            foreach (Collider own in _model.GetComponentsInChildren<Collider>()) own.enabled = false;
            Size = _model.Rest(true);
            body.size = Size + new Vector3(0.02f, 0.02f, 0.02f);
            body.center = new Vector3(0f, Size.y / 2f, 0f);
            _outlets = Enumerable.Range(1, item.Product.Outlets).Select(i => _model.Point("Prise" + i)).ToArray();
            _cable = _model.Point("Cable");
            context.Space.Apply(item.Placement, transform);
            SetHighlightRenderers(_model.GetComponentsInChildren<Renderer>());
            Bind(context);
        }

        /// <summary>Chaque PC a sa prise, dans l'ordre où ils ont été posés.</summary>
        public override Pose PlugPose(int rank) => new Pose(_outlets[Mathf.Clamp(rank, 0, _outlets.Length - 1)].position, Quaternion.LookRotation(transform.up, transform.forward));

        public override void Refresh()
        {
            SocketId = _item.StripId ?? "";
            _wall = _item.WallSocket != null ? Context.Space.Socket(_item.WallSocket) : null;
            _model.SetRunning(IsPowered, 0.25f);
            ShowMarker(IsWanted, IsWanted && IsInReach);
        }

        public override void Interact(IGameGateway gateway)
        {
            if (IsWanted || IsTooEarly) base.Interact(gateway);
            else if (IsUsed) gateway.Send(new TakeCableEndCommand(Last.Id, ComponentCategory.PowerCord));
            else gateway.Send(new TakeItemCommand(_item.Id));
        }

        private void LateUpdate()
        {
            if (Context == null || _item.StripId == null) return;
            cord.Body = body;
            cord.Follow(new Pose(_cable.position, Quaternion.LookRotation(-transform.right)), _wall != null ? _wall.PlugPose(0) : default, _wall, _item.Product.LengthMm / 1000f,
                Context.Space.FloorUnder(transform.position), _item.Product.Id == "multiprise-4" ? lightSleeve : darkSleeve, !_isReady);
            _isReady = true;
        }
    }
}
