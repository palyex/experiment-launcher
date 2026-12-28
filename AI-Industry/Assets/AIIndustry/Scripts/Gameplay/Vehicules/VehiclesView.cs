using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Véhicules sortis dans la rue : celui du joueur, sur son parking, et ceux des autres là où ils les ont laissés.</summary>
    public sealed class VehiclesView : MonoBehaviour
    {
        [SerializeField] private VehicleLibrary library;

        private readonly Dictionary<PlayerId, VehicleView> _vehicles = new Dictionary<PlayerId, VehicleView>();
        private IGameGateway _gateway;
        private Multiplayer _shared;
        private PlayerSpaceView _home;
        private VehicleDriver _driver;
        private SkyView _sky;
        private SoundPlayer _sounds;
        private Func<PlayerId, PlayerSpaceView> _spaceOf;
        private int _calls;
        private Region _region;

        /// <summary>Véhicule du joueur de cet ordinateur, ou null s'il est rangé.</summary>
        public VehicleView Mine => Find(_gateway.LocalPlayer);

        /// <summary>Tous ceux qui sont sortis.</summary>
        public IEnumerable<VehicleView> All => _vehicles.Values;

        public VehicleView Find(PlayerId id) => _vehicles.TryGetValue(id, out VehicleView vehicle) ? vehicle : null;

        private Func<Vector3, float> _snowDepth;

        public void Initialize(IGameGateway gateway, Multiplayer shared, PlayerSpaceView home, VehicleDriver driver, SkyView sky, SoundPlayer sounds, Func<PlayerId, PlayerSpaceView> spaceOf, Region region, Func<Vector3, float> snowDepth)
        {
            _region = region;
            _snowDepth = snowDepth;
            _spaceOf = spaceOf;
            _gateway = gateway;
            _shared = shared;
            _home = home;
            _driver = driver;
            _sky = sky;
            _sounds = sounds;
            _calls = -1;
            driver.Honked += OnHonked;
            gateway.LookChanged += OnLookChanged;
            gateway.HardwareChanged += OnHardwareChanged;
            if (shared != null) shared.PlayersChanged += Refresh;
            Refresh();
        }

        /// <summary>Où est le véhicule du joueur, pour l'envoyer aux autres.</summary>
        public VehiclePose? Pose
        {
            get
            {
                VehicleView vehicle = Mine;
                if (vehicle == null) return null;
                Vector3 position = vehicle.transform.position;
                return new VehiclePose(position.x, position.y, position.z, vehicle.transform.eulerAngles.y, vehicle.Steering, vehicle.IsDriven, vehicle.Trunk.IsOpen);
            }
        }

        private void OnDestroy()
        {
            if (_gateway != null)
            {
                _gateway.LookChanged -= OnLookChanged;
                _gateway.HardwareChanged -= OnHardwareChanged;
            }
            if (_shared != null) _shared.PlayersChanged -= Refresh;
        }

        private void OnLookChanged(LookChanged change)
        {
            if (change.Part == LookPart.Vehicle) Refresh();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            VehicleView vehicle = Find(change.Owner);
            if (vehicle != null && _gateway.TryGetProfile(change.Owner, out IReadOnlyPlayerProfile profile)) ShowCargo(vehicle, profile, change.Change == HardwareChange.Loaded && change.Owner == _gateway.LocalPlayer ? _driver.GetComponent<PlayerRig>().HeldItem.CarryPoint : null);
        }

        private static void ShowCargo(VehicleView vehicle, IReadOnlyPlayerProfile profile, Transform hands) => vehicle.ShowCargo(profile.Hardware, profile.Garage.Out?.Definition.Space ?? 0, hands);

        private void Refresh()
        {
            foreach (PlayerId gone in _vehicles.Keys.Where(id => _shared != null && !_shared.Game.Has(id)).ToArray()) Remove(gone);
            foreach (PlayerId id in _shared != null ? _shared.Game.Players.ToArray() : new[] { _gateway.LocalPlayer })
                if (_gateway.TryGetProfile(id, out IReadOnlyPlayerProfile profile)) Refresh(id, profile);
        }

        private void Refresh(PlayerId id, IReadOnlyPlayerProfile profile)
        {
            IReadOnlyPlayerGarage garage = profile.Garage;
            bool isMine = id == _gateway.LocalPlayer;
            VehicleView vehicle = Find(id);
            if (vehicle != null && vehicle.VehicleId != garage.Out?.Definition.Id)
            {
                if (isMine) _driver.Exit();
                Remove(id);
                vehicle = null;
            }
            if (garage.Out == null) return;
            if (vehicle == null)
            {
                vehicle = Instantiate(library.Vehicle(garage.Out.Definition.Id), transform);
                vehicle.name = $"Vehicule {id.Value}";
                _sky.Follow(vehicle.GetComponentsInChildren<MeshRenderer>(true));
                vehicle.Initialize(() => _sky.AreLampsLit, _sky.IsCold, _snowDepth, () => (float)_gateway.World.Temperature, _sounds);
                if (isMine) vehicle.Give(_driver.Enter, _ => _gateway.Send(new StoreVehicleCommand()), profile.Hardware);
                else vehicle.gameObject.SetActive(false); // jusqu'à ce que l'on sache où il est
                _vehicles[id] = vehicle;
                if (isMine) _calls = -1;
            }
            vehicle.Dress(library, garage.Out.Current);
            ShowCargo(vehicle, profile, null);
            if (!isMine || _calls == garage.Calls) return;
            _calls = garage.Calls;
            _driver.Exit();
            vehicle.PlaceAt(_home.ParkingSpot.position, _home.ParkingSpot.eulerAngles.y);
        }

        private void Remove(PlayerId id)
        {
            VehicleView vehicle = _vehicles[id];
            _vehicles.Remove(id);
            vehicle.Trunk.Empty();
            vehicle.gameObject.SetActive(false); // Destroy n'agit qu'à la fin de l'image
            Destroy(vehicle.gameObject);
        }

        private void Update()
        {
            // Un PC chargé est accroché au coffre par le local de son propriétaire.
            foreach (KeyValuePair<PlayerId, VehicleView> entry in _vehicles)
                if (_spaceOf(entry.Key) is PlayerSpaceView space && space != null) space.Trunk = entry.Value.Trunk;
            if (_shared == null) return;
            foreach (KeyValuePair<PlayerId, VehicleView> entry in _vehicles)
            {
                if (entry.Key == _gateway.LocalPlayer) continue;
                bool isKnown = _shared.TryGetPose(entry.Key, out PlayerPose pose) && pose.Vehicle.HasValue && pose.Region == _region;
                entry.Value.gameObject.SetActive(isKnown);
                if (isKnown) entry.Value.Follow(pose.Vehicle.Value);
            }
        }

        private void OnHonked() => _sounds.PlayAt(SoundId.Klaxon, _driver.Vehicle.transform.position, 1f, _driver.Vehicle.VehicleId == "camion" || _driver.Vehicle.VehicleId == "chenillette" ? 0.72f : _driver.Vehicle.VehicleId == "quad" ? 1.3f : 1f);
    }
}
