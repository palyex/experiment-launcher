using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerSpace
    {
        bool TryGetDevice(string deviceId, out DeviceState state);

        IEnumerable<DeviceDefinition> Devices { get; }

        /// <summary>Watts consommés par les appareils en marche, sans compter le PC.</summary>
        int WattsUsed { get; }
    }

    /// <summary>
    /// Espace d'un joueur (sa chambre, son garage...) : ses appareils, ce qui les alimente et ce qu'ils consomment.
    /// </summary>
    public sealed class PlayerSpace : IReadOnlyPlayerSpace
    {
        private sealed class Device
        {
            public DeviceDefinition Definition;
            public Device Source;
            public bool IsOn;
            public DeviceState LastPublished;

            public bool HasPower => Source == null || Source.IsRunning;
            public bool IsRunning => IsOn && HasPower;
            public DeviceState State => new DeviceState(IsOn, IsRunning);
        }

        private readonly Dictionary<string, Device> _devices = new Dictionary<string, Device>();

        /// <summary>Déclenché une fois par appareil dont l'état a réellement changé.</summary>
        public event Action<string, DeviceState> DeviceChanged;

        public PlayerSpace(IEnumerable<DeviceDefinition> definitions) => Load(definitions);

        /// <summary>Remplace tous les appareils : c'est ce qui change quand on déménage.</summary>
        internal void Load(IEnumerable<DeviceDefinition> definitions)
        {
            _devices.Clear();
            foreach (DeviceDefinition definition in definitions)
            {
                if (_devices.ContainsKey(definition.Id))
                    throw new ArgumentException($"Deux appareils portent l'identifiant « {definition.Id} ».");
                _devices.Add(definition.Id, new Device { Definition = definition, IsOn = definition.StartsOn });
            }

            foreach (Device device in _devices.Values)
            {
                string sourceId = device.Definition.PowerSourceId;
                if (sourceId == null) continue;
                if (!_devices.TryGetValue(sourceId, out device.Source))
                    throw new ArgumentException($"« {device.Definition.Id} » est branché sur « {sourceId} », qui n'existe pas.");
            }

            foreach (Device device in _devices.Values) CheckNoLoop(device);

            ShutDownUnpowered();
            foreach (Device device in _devices.Values) device.LastPublished = device.State;
        }

        public bool TryGetDevice(string deviceId, out DeviceState state)
        {
            if (deviceId != null && _devices.TryGetValue(deviceId, out Device device))
            {
                state = device.State;
                return true;
            }
            state = default;
            return false;
        }

        public IEnumerable<DeviceDefinition> Devices
        {
            get
            {
                foreach (Device device in _devices.Values) yield return device.Definition;
            }
        }

        public int WattsUsed
        {
            get
            {
                int watts = 0;
                foreach (Device device in _devices.Values) if (device.IsRunning) watts += device.Definition.Watts;
                return watts;
            }
        }

        /// <summary>Coupe un appareil sans que le joueur l'ait demandé.</summary>
        internal void SwitchOff(string deviceId)
        {
            if (_devices.TryGetValue(deviceId, out Device device) && device.IsOn) Toggle(deviceId);
        }

        public CommandResult Toggle(string deviceId)
        {
            if (deviceId == null || !_devices.TryGetValue(deviceId, out Device device))
                return CommandResult.Rejected(RejectionReason.UnknownDevice);

            // Un appareil qui ne redémarre pas seul (ordinateur) refuse de s'allumer sans courant.
            if (!device.IsOn && !device.HasPower && !device.Definition.RestartsWithPower)
                return CommandResult.Rejected(RejectionReason.NoPower);

            device.IsOn = !device.IsOn;
            ShutDownUnpowered();
            PublishChanges();
            return CommandResult.Accepted;
        }

        internal List<DeviceSave> CreateSave()
        {
            var save = new List<DeviceSave>();
            foreach (KeyValuePair<string, Device> pair in _devices) save.Add(new DeviceSave { id = pair.Key, isOn = pair.Value.IsOn });
            return save;
        }

        internal void Restore(List<DeviceSave> save)
        {
            if (save == null) return;
            foreach (DeviceSave entry in save)
                if (entry?.id != null && _devices.TryGetValue(entry.id, out Device device)) device.IsOn = entry.isOn;
            ShutDownUnpowered();
            foreach (Device device in _devices.Values) device.LastPublished = device.State;
        }

        private void ShutDownUnpowered()
        {
            // Éteindre un appareil peut en priver d'autres de courant : on recommence jusqu'à stabilité.
            bool changed;
            do
            {
                changed = false;
                foreach (Device device in _devices.Values)
                {
                    if (!device.IsOn || device.HasPower || device.Definition.RestartsWithPower) continue;
                    device.IsOn = false;
                    changed = true;
                }
            } while (changed);
        }

        private void PublishChanges()
        {
            foreach (KeyValuePair<string, Device> pair in _devices)
            {
                DeviceState state = pair.Value.State;
                DeviceState last = pair.Value.LastPublished;
                if (state.IsOn == last.IsOn && state.IsRunning == last.IsRunning) continue;
                pair.Value.LastPublished = state;
                DeviceChanged?.Invoke(pair.Key, state);
            }
        }

        private void CheckNoLoop(Device start)
        {
            int steps = 0;
            for (Device source = start.Source; source != null; source = source.Source)
            {
                if (++steps > _devices.Count)
                    throw new ArgumentException($"Branchement en boucle détecté à partir de « {start.Definition.Id} ».");
            }
        }
    }
}
