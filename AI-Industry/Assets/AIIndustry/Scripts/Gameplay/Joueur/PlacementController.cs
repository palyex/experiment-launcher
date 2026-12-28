using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    public enum PlacementState
    {
        /// <summary>Rien à poser, ou rien à viser.</summary>
        None = 0,
        Valid,
        /// <summary>La place est prise.</summary>
        Blocked,
        /// <summary>Hors du local.</summary>
        Outside
    }

    /// <summary>
    /// Pose ce que le joueur tient là où il regarde. Un aperçu transparent montre l'endroit exact :
    /// vert si la place est libre, rouge sinon.
    /// </summary>
    public sealed class PlacementController : MonoBehaviour
    {
        private const float KeyTurn = 45f, WheelTurn = 15f, MinSurface = 0.7f, Lift = 0.015f, BodyRadius = 0.2f;

        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform viewPoint;
        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private CartonView carton;
        [SerializeField] private Material free;
        [SerializeField] private Material blocked;
        [SerializeField] private LayerMask surfaces = ~(1 << 2);

        private readonly Collider[] _hits = new Collider[8];
        private PlayerInputReader _input;
        private IGameGateway _gateway;
        private PlayerSpaceView _home, _space;
        private Func<PlayerId, PlayerSpaceView> _spaceOf;
        private IReadOnlyPlayerHardware _hardware;
        private PlayerInteractor _interactor;
        private GameObject _preview;
        private Vector3 _size;
        private float _turn;
        private Material _painted;
        private int _changedFrame;

        public PlacementState State { get; private set; }

        /// <summary>Multiprise tenue : vrai si, posée là où l'on vise, elle trouve une prise murale libre.</summary>
        public bool FindsWallSocket { get; private set; }

        public void Initialize(PlayerInputReader input, IGameGateway gateway, PlayerSpaceView space, PlayerInteractor interactor, Func<PlayerId, PlayerSpaceView> spaceOf)
        {
            _input = input;
            _gateway = gateway;
            _home = _space = space;
            _spaceOf = spaceOf;
            _interactor = interactor;
            _gateway.HardwareChanged += OnHardwareChanged;
            BuildPreview();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.HardwareChanged -= OnHardwareChanged;
            if (_preview != null) Destroy(_preview);
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if ((change.By == _gateway.LocalPlayer || change.Owner == _gateway.LocalPlayer || change.Change == HardwareChange.HelperGone || change.Change == HardwareChange.Moved) && change.Change != HardwareChange.Delivered && change.Change != HardwareChange.Ordered) BuildPreview();
        }

        private void BuildPreview()
        {
            if (_preview != null) Destroy(_preview);
            _preview = null;
            _painted = null;
            _changedFrame = Time.frameCount;
            Work work = _gateway.WorkOf(_gateway.LocalPlayer);
            IReadOnlyPlayerHardware hardware = _hardware = work.Hardware;
            _space = work.Owner == _gateway.LocalPlayer ? _home : _spaceOf(work.Owner);
            if (_space == null) return; // cet ami est dans une autre région
            if (hardware.Hands == HandsContent.Empty || hardware.Hands == HandsContent.CableEnd) return;
            _preview = new GameObject("Apercu_Pose");
            switch (hardware.Hands)
            {
                case HandsContent.Parcels:
                    ProductDefinition parcel = hardware.CarriedParcels[0].Product;
                    _size = AddCarton().Show(parcel.Category, parcel.IsServer, CartonState.Closed, null);
                    break;
                case HandsContent.EmptyBoxes:
                    IReadOnlyEmptyBox empty = hardware.CarriedBoxes[0];
                    _size = AddCarton().Show(empty.Content, empty.IsLarge, CartonState.Open, null);
                    break;
                case HandsContent.Computer:
                    IReadOnlyComputer carried = hardware.CarriedMachine;
                    ProductDefinition tower = carried.Build.Installed(ComponentCategory.Case).Product;
                    _preview.transform.localScale = Vector3.one * tower.Scale;
                    _size = models.Create(tower, _preview.transform).Rest(!_space.Machines.Find(carried.Id).IsClosed) * tower.Scale;
                    break;
                case HandsContent.Device:
                    EquipmentView device = _space.Equipment(hardware.CarriedDevice);
                    _preview.transform.localScale = device.transform.localScale;
                    _size = Vector3.Scale(Instantiate(device.Model, _preview.transform, false).Rest(false), device.transform.localScale);
                    break;
                default:
                    ProductModel model = models.Create(hardware.Held.Product, _preview.transform);
                    if (model != null) _size = model.Rest(true);
                    break;
            }
            _preview.SetActive(false);
        }

        private CartonView AddCarton()
        {
            CartonView copy = Instantiate(carton, _preview.transform, false);
            copy.gameObject.SetActive(true);
            return copy;
        }

        private void OnDisable()
        {
            State = PlacementState.None;
            if (_preview != null) _preview.SetActive(false);
        }

        // Après le regard et la recherche de la cible : l'aperçu ne traîne pas derrière la souris.
        private void LateUpdate()
        {
            if (_gateway == null || _space == null) return;
            State = PlacementState.None;
            bool isFree = _interactor.Target == null || !_interactor.Target.IsAvailable;
            if (_preview != null && _input.GameplayEnabled && isFree)
            {
                if (_input.TurnPressed && Time.frameCount > _changedFrame) _turn += KeyTurn;
                _turn += _input.WheelSteps * WheelTurn;
                State = Find(out Vector3 position, out float yaw);
                if (State == PlacementState.Valid || State == PlacementState.Blocked)
                {
                    _preview.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                    IReadOnlyHardwareItem held = _hardware.Held;
                    FindsWallSocket = held == null || held.Product.Category != ComponentCategory.PowerStrip || _hardware.WallSocketFor(held.Product, _space.ToPlacement(position, yaw)) != null;
                    Paint(State == PlacementState.Valid && FindsWallSocket ? free : blocked);
                }
                // La touche qui vient de prendre un objet ne doit pas le reposer aussitôt.
                if (State == PlacementState.Valid && _input.InteractPressed && Time.frameCount > _changedFrame) _space.Gateway.Send(new PlaceHeldCommand(_space.ToPlacement(position, yaw)));
            }
            // Le bout d'un câble se lâche n'importe où, sauf en visant une prise qui l'accepte.
            if (_hardware.Hands == HandsContent.CableEnd && isFree && _input.GameplayEnabled && _input.InteractPressed && Time.frameCount > _changedFrame) _space.Gateway.Send(new DropCableEndCommand());
            if (_preview != null) _preview.SetActive(State == PlacementState.Valid || State == PlacementState.Blocked);
        }

        private void Paint(Material material)
        {
            if (_painted == material) return;
            _painted = material;
            Hologram.Paint(_preview, material);
        }

        private PlacementState Find(out Vector3 position, out float yaw)
        {
            // L'objet fait face au joueur, à 15 degrés près : tout s'aligne facilement.
            yaw = Mathf.Round((transform.eulerAngles.y + _turn) / WheelTurn) * WheelTurn;
            position = default;
            if (!_space.Contains(transform.position + Vector3.up * 0.5f)) return PlacementState.Outside;
            if (!FindSurface(out RaycastHit surface)) return PlacementState.None;
            position = surface.point;
            if (!_space.Layout.Contains(_space.ToPlacement(position, yaw))) return PlacementState.None;
            return IsFree(surface, position, Quaternion.Euler(0f, yaw, 0f)) ? PlacementState.Valid : PlacementState.Blocked;
        }

        /// <summary>Surface horizontale visée. En visant un mur ou le vide, on obtient le sol juste devant.</summary>
        private bool FindSurface(out RaycastHit surface)
        {
            float range = config.InteractionDistance + 0.3f;
            bool found = Physics.Raycast(viewPoint.position, viewPoint.forward, out surface, range, surfaces, QueryTriggerInteraction.Ignore);
            if (found && surface.normal.y >= MinSurface) return true;
            Vector3 above = found ? surface.point + surface.normal * (Mathf.Min(_size.x, _size.z) / 2f + 0.03f) : viewPoint.position + viewPoint.forward * range * 0.8f;
            return Physics.Raycast(above + Vector3.up * 0.05f, Vector3.down, out surface, 3f, surfaces, QueryTriggerInteraction.Ignore) && surface.normal.y >= MinSurface;
        }

        private bool IsFree(RaycastHit surface, Vector3 position, Quaternion rotation)
        {
            Interactable below = surface.collider.GetComponentInParent<Interactable>();
            HandsContent hands = _hardware.Hands;
            bool isStack = below is RoomItemView item && item.IsStackable && hands == HandsContent.Parcels;
            if (below != null && !isStack) return false;

            Vector3 away = Quaternion.Inverse(rotation) * (transform.position - position);
            if (position.y < viewPoint.position.y - 1f && Mathf.Abs(away.x) < _size.x / 2f + BodyRadius && Mathf.Abs(away.z) < _size.z / 2f + BodyRadius) return false; // sur ses pieds
            Vector3 half = new Vector3(_size.x * 0.48f, Mathf.Max(0.005f, _size.y / 2f - Lift), _size.z * 0.48f);
            return Physics.OverlapBoxNonAlloc(position + Vector3.up * (half.y + Lift), half, _hits, rotation, surfaces, QueryTriggerInteraction.Ignore) == 0;
        }
    }
}
