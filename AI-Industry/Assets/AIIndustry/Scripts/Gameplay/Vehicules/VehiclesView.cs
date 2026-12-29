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
        /// <summary>Force d'un choc sans conséquence, puis d'un choc terrible, en mètres par seconde.</summary>
        private const float SoftBump = 3f, HardBump = 17f;
        private const float JoltPause = 0.4f;
        private float _nextJolt;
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
            driver.Bumped += OnBumped;
            driver.LeaveAsked += OnLeaveAsked;
            gateway.RideChanged += OnRideChanged;
            gateway.LookChanged += OnLookChanged;
            gateway.HardwareChanged += OnHardwareChanged;
            if (shared != null) shared.PlayersChanged += Refresh;
            Refresh();
            TakeSeat();
        }

        /// <summary>Où est le véhicule du joueur, pour l'envoyer aux autres.</summary>
        public VehiclePose? Pose => PoseOf(Mine);

        /// <summary>Où est le véhicule d'un autre, quand c'est ce joueur qui le conduit.</summary>
        public VehiclePose? Borrowed => IsBorrowing ? PoseOf(_driver.Vehicle) : null;

        /// <summary>Vrai si le joueur conduit le véhicule de quelqu'un d'autre.</summary>
        public bool IsBorrowing => _driver.Vehicle != null && !_driver.IsPassenger && _driver.Vehicle.Owner != _gateway.LocalPlayer;

        private static VehiclePose? PoseOf(VehicleView vehicle)
        {
            if (vehicle == null || !vehicle.gameObject.activeSelf) return null;
            Vector3 position = vehicle.transform.position;
            return new VehiclePose(position.x, position.y, position.z, vehicle.transform.eulerAngles.y, vehicle.Steering, vehicle.IsDriven, vehicle.Trunk.IsOpen);
        }

        private void OnRideChanged(RideChanged change) => TakeSeat();

        /// <summary>Un choc abîme les PC transportés. En dessous de ce seuil, ce n'est qu'un trottoir ou une vague.</summary>
        private void OnBumped(float strength)
        {
            if (strength < SoftBump || Time.time < _nextJolt || _driver.IsPassenger || _driver.Vehicle == null) return;
            if (!_gateway.TryGetProfile(_driver.Vehicle.Owner, out IReadOnlyPlayerProfile owner) || !owner.Hardware.Computers.Any(computer => computer.IsLoaded)) return;
            _nextJolt = Time.time + JoltPause;
            _gateway.Send(new JoltCargoCommand(_driver.Vehicle.Owner, Mathf.Clamp01((strength - SoftBump) / (HardBump - SoftBump))));
        }
        private void OnLeaveAsked() => _gateway.Send(new LeaveVehicleCommand());

        /// <summary>Installe le joueur à la place que la partie lui donne, ou le fait descendre.</summary>
        private void TakeSeat()
        {
            RideSeat? wanted = _gateway.Rides.SeatOf(_gateway.LocalPlayer);
            VehicleView vehicle = wanted.HasValue ? Find(wanted.Value.Owner) : null;
            if (_driver.Vehicle != null && (vehicle != _driver.Vehicle || wanted.Value.Seat != _driver.Seat)) _driver.Exit();
            if (vehicle == null || !vehicle.gameObject.activeSelf || _driver.IsDriving || !_gateway.TryGetProfile(wanted.Value.Owner, out IReadOnlyPlayerProfile owner)) return;
            if (wanted.Value.IsDriver) vehicle.Release();
            _driver.Enter(vehicle, wanted.Value.Seat, owner);
        }

        private void OnDestroy()
        {
            if (_gateway != null)
            {
                _gateway.RideChanged -= OnRideChanged;
                _gateway.LookChanged -= OnLookChanged;
                _gateway.HardwareChanged -= OnHardwareChanged;
            }
            if (_shared != null) _shared.PlayersChanged -= Refresh;
            if (_driver != null) _driver.Bumped -= OnBumped;
        }

        private void OnLookChanged(LookChanged change)
        {
            if (change.Part == LookPart.Vehicle) Refresh();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            VehicleView vehicle = Find(change.Owner);
            if (vehicle != null && _gateway.TryGetProfile(change.Owner, out IReadOnlyPlayerProfile profile)) ShowCargo(vehicle, profile, change.Change == HardwareChange.Loaded && change.By == _gateway.LocalPlayer ? _driver.GetComponent<PlayerRig>().HeldItem.CarryPoint : null);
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
                if (_driver.Vehicle == vehicle) _driver.Exit();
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
                vehicle.Belong(id, _gateway, profile);
                if (!isMine) vehicle.gameObject.SetActive(false); // jusqu'à ce que l'on sache où il est
                _vehicles[id] = vehicle;
                if (isMine) _calls = -1;
            }
            vehicle.Dress(library, garage.Out.Current);
            ShowCargo(vehicle, profile, null);
            if (!isMine || _calls == garage.Calls) return;
            _calls = garage.Calls;
            if (_driver.Vehicle == vehicle) _driver.Exit();
            vehicle.Release();
            Transform spot = vehicle.IsBoat && _home.MooringSpot != null ? _home.MooringSpot : _home.ParkingSpot;
            vehicle.PlaceAt(spot.position, spot.eulerAngles.y);
            vehicle.gameObject.SetActive(CanStay(vehicle));
        }

        /// <summary>Un bateau ne suit pas son propriétaire à terre : il l'attend aux îles.</summary>
        private bool CanStay(VehicleView vehicle) => !vehicle.IsBoat || RegionCatalog.Get(_region).HasSea;

        private void Remove(PlayerId id)
        {
            VehicleView vehicle = _vehicles[id];
            if (_driver.Vehicle == vehicle) _driver.Exit();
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
            foreach (KeyValuePair<PlayerId, VehicleView> entry in _vehicles) Follow(entry.Key, entry.Value);
            if (_gateway.Rides.SeatOf(_gateway.LocalPlayer) is RideSeat seat && _driver.Vehicle == null) TakeSeat(); // son véhicule vient d'apparaître
            _lost = _gateway.Rides.SeatOf(_gateway.LocalPlayer).HasValue && (_driver.Vehicle == null || !_driver.Vehicle.gameObject.activeSelf) ? _lost + Time.deltaTime : 0f;
            if (_lost > LostSeconds)
            {
                _lost = 0f;
                OnLeaveAsked(); // le conducteur est parti dans une autre région sans nous
            }
            if (Mine != null && !Mine.IsDriven) FeelCrash(Mine);
        }

        private const float LostSeconds = 6f;
        private float _lost;

        /// <summary>Un véhicule suit celui qui le conduit ; garé, c'est l'ordinateur de son propriétaire qui dit où il est.</summary>
        private void Follow(PlayerId owner, VehicleView vehicle)
        {
            PlayerId? driver = _gateway.Rides.At(owner, 0);
            if (driver == _gateway.LocalPlayer) return; // c'est nous
            bool isBorrowed = driver.HasValue && driver.Value != owner;
            if (!isBorrowed && owner == _gateway.LocalPlayer)
            {
                vehicle.Release();
                vehicle.SetDriven(false);
                vehicle.gameObject.SetActive(CanStay(vehicle));
                return;
            }
            bool isKnown = _shared.TryGetPose(isBorrowed ? driver.Value : owner, out PlayerPose pose) && pose.Region == _region;
            VehiclePose? place = isBorrowed ? pose.Borrowed : pose.Vehicle;
            if (isKnown && place.HasValue)
            {
                vehicle.gameObject.SetActive(true);
                vehicle.Follow(place.Value);
            }
            else if (owner != _gateway.LocalPlayer && !isBorrowed) vehicle.gameObject.SetActive(false);
        }

        /// <summary>Un autre joueur rentre dans notre véhicule garé : c'est nous qui le faisons reculer, et tout le monde le voit.</summary>
        private void FeelCrash(VehicleView mine)
        {
            foreach (VehicleView other in _vehicles.Values)
            {
                if (other == mine || !other.gameObject.activeSelf || other.RecentSpeed < 3f) continue;
                BoxCollider box = mine.Box;
                if (!Physics.ComputePenetration(box, mine.transform.position, mine.transform.rotation, other.Box, other.transform.position + other.transform.forward * (0.25f * Mathf.Sign(other.Speed)), other.transform.rotation, out _, out _)) continue;
                Vector3 velocity = other.transform.forward * (Mathf.Sign(other.Speed) * other.RecentSpeed);
                if (Vector3.Dot(velocity, mine.transform.position - other.transform.position) <= 0f) continue;
                mine.Shove(velocity * 0.6f, box.ClosestPoint(other.transform.TransformPoint(other.Box.center)));
                _sounds.PlayAt(SoundId.Choc, mine.transform.position, Mathf.Clamp01(other.RecentSpeed / 12f));
            }
        }

        private void OnHonked() => _sounds.PlayAt(SoundId.Klaxon, _driver.Vehicle.transform.position, 1f, _driver.Vehicle.IsBoat ? _driver.Vehicle.VehicleId == "caboteur" ? 0.42f : 0.6f : _driver.Vehicle.VehicleId == "camion" || _driver.Vehicle.VehicleId == "chenillette" ? 0.72f : _driver.Vehicle.VehicleId == "quad" ? 1.3f : 1f);
    }
}
