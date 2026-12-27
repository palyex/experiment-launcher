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

        private readonly Dictionary<string, DeviceView> _devices = new Dictionary<string, DeviceView>();
        private IGameGateway _gateway;
        private PlayerId _owner;

        public string DisplayName => displayName;
        public Transform SpawnPoint => spawnPoint;

        public DeviceDefinition[] CreateDeviceDefinitions() =>
            GetComponentsInChildren<DeviceView>(true).Select(device => device.CreateDefinition()).ToArray();

        public void Bind(PlayerId owner, IGameGateway gateway, NotificationChannel notifications)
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
            _gateway.DeviceChanged += OnDeviceChanged;
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (_gateway != null) _gateway.DeviceChanged -= OnDeviceChanged;
            _gateway = null;
            _devices.Clear();
        }

        private void OnDeviceChanged(DeviceChanged change)
        {
            if (change.Owner == _owner && _devices.TryGetValue(change.DeviceId, out DeviceView device))
                device.ApplyState(change.State);
        }
    }
}
