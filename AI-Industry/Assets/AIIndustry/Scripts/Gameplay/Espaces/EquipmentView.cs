using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Appareil qui n'apparaît qu'une fois acheté. Le ventilateur se porte et se pose où l'on veut ;
    /// un climatiseur reste fixé à son mur.
    /// </summary>
    [RequireComponent(typeof(DeviceView))]
    public sealed class EquipmentView : EnergyView
    {
        [SerializeField] private Equipment equipment;
        [Tooltip("Où il est tenu, par rapport aux mains.")]
        [SerializeField] private Vector3 heldAt = new Vector3(0.06f, -0.78f, 0.28f);
        [Tooltip("Cachés pendant qu'on le porte, comme le câble posé par terre.")]
        [SerializeField] private GameObject[] onFloor = System.Array.Empty<GameObject>();

        private SpaceContext _context;
        private DeviceView _device;
        private Transform _parent;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public ProductModel Model => GetComponentInChildren<ProductModel>(true);

        private bool IsMovable => EnergyCatalog.IsMovable(_device.DeviceId);

        public override void Bind(SpaceContext context)
        {
            _context = context;
            _device = GetComponent<DeviceView>();
            _parent = transform.parent;
            (_homePosition, _homeRotation) = (transform.localPosition, transform.localRotation);
            _context.Gateway.EnergyChanged += OnEnergyChanged;
            _context.Gateway.HardwareChanged += OnHardwareChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_context == null) return;
            _context.Gateway.EnergyChanged -= OnEnergyChanged;
            _context.Gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnEnergyChanged(EnergyChanged change)
        {
            if (change.Owner == _context.Owner && change.Change == EnergyChange.Installed) Refresh();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner == _context.Owner && change.Change != HardwareChange.Moved && IsMovable) Refresh();
        }

        private void Refresh()
        {
            gameObject.SetActive(_context.Profile.Energy.Owns(equipment));
            if (!IsMovable) return;
            IReadOnlyPlayerHardware hardware = _context.Profile.Hardware;
            bool carried = hardware.CarriedDevice == _device.DeviceId && _context.Space.Hands != null;
            _device.CanMove = hardware.Hands == HandsContent.Empty;
            transform.SetParent(carried ? _context.Space.Hands : _parent, false);
            if (carried) transform.SetLocalPositionAndRotation(heldAt, Quaternion.Euler(0f, 18f, 0f));
            else if (hardware.TryGetDevicePlacement(_device.DeviceId, out Placement place)) _context.Space.Apply(place, transform);
            else transform.SetLocalPositionAndRotation(_homePosition, _homeRotation);
            foreach (Collider item in GetComponentsInChildren<Collider>(true)) item.enabled = !carried;
            foreach (GameObject item in onFloor) item.SetActive(!carried);
        }
    }
}
