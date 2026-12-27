using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Racine d'un espace (la chambre). Elle recense les appareils placés dans la scène
    /// et les relie aux données de leur propriétaire.
    /// </summary>
    public sealed class PlayerSpaceView : MonoBehaviour
    {
        [Tooltip("Nom affiché à l'écran.")]
        [SerializeField] private string displayName = "Chambre";
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Dimensions intérieures, centrées sur cet objet au sol.")]
        [SerializeField] private Vector3 interiorSize = new Vector3(4.4f, 2.5f, 3.8f);

        private readonly Dictionary<string, DeviceView> _devices = new Dictionary<string, DeviceView>();
        private IGameGateway _gateway;
        private PlayerId _owner;
        private HardwareInteractable[] _hardware = System.Array.Empty<HardwareInteractable>();

        public string DisplayName => displayName;
        public Transform SpawnPoint => spawnPoint;
        public WorkbenchView Workbench { get; private set; }

        /// <summary>Vrai si ce point est à l'intérieur du local.</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= interiorSize.x / 2f && Mathf.Abs(local.z) <= interiorSize.z / 2f && local.y < interiorSize.y && local.y > -0.5f;
        }

        public bool TryGetDevice(string deviceId, out DeviceView device) => _devices.TryGetValue(deviceId, out device);

        public DeviceDefinition[] CreateDeviceDefinitions() =>
            GetComponentsInChildren<DeviceView>(true).Select(device => device.CreateDefinition()).ToArray();

        public void Bind(PlayerId owner, IGameGateway gateway, NotificationChannel notifications, ScreenChannel screens)
        {
            Unbind();
            if (!gateway.TryGetProfile(owner, out IReadOnlyPlayerProfile profile))
            {
                Debug.LogError($"Impossible de relier « {displayName} » : {owner} n'est pas dans la partie.", this);
                return;
            }

            _owner = owner;
            _gateway = gateway;
            foreach (DeviceView device in GetComponentsInChildren<DeviceView>(true))
            {
                _devices.Add(device.DeviceId, device);
                if (profile.Space.TryGetDevice(device.DeviceId, out DeviceState state)) device.Bind(owner, state);
            }
            foreach (InfoInteractable info in GetComponentsInChildren<InfoInteractable>(true)) info.Initialize(notifications);
            _hardware = GetComponentsInChildren<HardwareInteractable>(true);
            Workbench = GetComponentInChildren<WorkbenchView>(true);
            var context = new SpaceContext(owner, profile, gateway, notifications, screens);
            foreach (HardwareInteractable item in _hardware) item.Bind(context);
            foreach (EnergyView item in GetComponentsInChildren<EnergyView>(true)) item.Bind(context);
            _gateway.DeviceChanged += OnDeviceChanged;
            _gateway.HardwareChanged += OnHardwareChanged;
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (_gateway != null)
            {
                _gateway.DeviceChanged -= OnDeviceChanged;
                _gateway.HardwareChanged -= OnHardwareChanged;
            }
            _gateway = null;
            _devices.Clear();
        }

        private void OnDeviceChanged(DeviceChanged change)
        {
            if (change.Owner == _owner && _devices.TryGetValue(change.DeviceId, out DeviceView device))
                device.ApplyState(change.State);
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner != _owner) return;
            foreach (HardwareInteractable item in _hardware) item.Refresh();
        }
    }
}
