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
        [SerializeField] private ParticleSystem haze;
        [SerializeField] private Light glow;

        private const float WarmSeconds = 9f, GlowFrom = 42f;

        private IReadOnlyHardwareItem _item;
        private ProductModel _model;
        private Transform[] _outlets;
        private Transform _cable;
        private SocketView _wall;
        private bool _isReady, _isHot;
        private float _heat;

        /// <summary>Encombrement : largeur, hauteur, profondeur.</summary>
        public Vector3 Size { get; private set; }

        /// <summary>Vrai si son voyant est allumé.</summary>
        public bool IsPowered => _item.WallSocket != null;
        public CordView Cord => cord;

        /// <summary>Sa température, qui monte et descend doucement. Plus on y branche de PC allumés, plus elle chauffe.</summary>
        public float Temperature => (float)Context.Profile.Energy.RoomTemperature + _heat;

        private IEnumerable<IReadOnlyComputer> Users => Hardware.Computers.Where(computer => computer.Build.PluggedInto(ComponentCategory.PowerCord) == SocketId);
        private int Free => _item.Product.Outlets - Users.Count();
        private bool IsUsed => Users.Any(computer => !computer.IsCarried);

        public override bool IsAvailable => IsWanted || IsTooEarly || Hardware.Hands == HandsContent.Empty;
        public override string ActionText => IsWanted || IsTooEarly ? "Brancher" : IsUsed ? "Débrancher" : "Prendre";
        public override string DisplayName => !IsWanted && !IsTooEarly ? IsUsed ? $"{HardwareTexts.Name(Hardware, Last)}, multiprise à {Mathf.RoundToInt(Temperature)}\u00A0°C" : "la multiprise"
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

        private void Warm()
        {
            float heat = (float)Context.Profile.Energy.StripHeat(_item.StripId);
            _heat = _isReady ? Mathf.Lerp(_heat, heat, 1f - Mathf.Exp(-Time.deltaTime / WarmSeconds)) : heat;
            float share = Mathf.InverseLerp(GlowFrom, 80f, Temperature);
            glow.intensity = share * 0.5f;
            glow.enabled = share > 0.01f;
            ParticleSystem.EmissionModule emission = haze.emission;
            emission.rateOverTime = Temperature > EnergyCatalog.HotStrip ? 6f * share : 0f;
            bool isHot = Temperature > EnergyCatalog.HotStrip - (_isHot ? 4f : 0f);
            if (isHot && !_isHot && _isReady && Context.Owner == Context.Gateway.LocalPlayer) Context.Notifications.Post("Votre multiprise est brûlante : ses PC chauffent davantage. Répartissez-les sur plusieurs prises.");
            _isHot = isHot;
        }

        private void LateUpdate()
        {
            if (Context == null || _item.StripId == null) return;
            Warm();
            cord.Body = body;
            cord.Follow(new Pose(_cable.position, Quaternion.LookRotation(-transform.right)), _wall != null ? _wall.PlugPose(0) : default, _wall, _item.Product.LengthMm / 1000f,
                Context.Space.FloorUnder(transform.position), _item.Product.Id == "multiprise-4" ? lightSleeve : darkSleeve, !_isReady);
            _isReady = true;
        }
    }
}
