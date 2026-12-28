using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Un véhicule dans la rue. Le sien se conduit avec VehicleDriver ; celui d'un autre joueur suit la position reçue.
    /// L'avant est vers +Z, l'origine au sol, entre les roues.
    /// </summary>
    public sealed class VehicleView : DrivableView
    {
        private const float Smoothing = 12f, TeleportDistance = 9f, MaxStep = 0.18f, MaxSteering = 34f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Metallic = Shader.PropertyToID("_Metallic"), Smoothness = Shader.PropertyToID("_Smoothness"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private string vehicleId = "";
        [Tooltip("Carrosserie : elle penche dans les virages et suit les bosses.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.31f;
        [Tooltip("Chenilles. Un véhicule à chenilles ne braque pas ses roues.")]
        [SerializeField] private TrackView[] tracks = Array.Empty<TrackView>();
        [Tooltip("Cartons que l'on voit dans une benne ou sur un porte-bagages, un par place du coffre.")]
        [SerializeField] private GameObject[] cargo = Array.Empty<GameObject>();
        [SerializeField] private Light beam;
        [SerializeField] private Light underGlow;
        [SerializeField] private AudioSource engine;
        [SerializeField, Range(0.4f, 2f)] private float enginePitch = 1f;
        [SerializeField] private Material paint;
        [SerializeField] private Material rims;
        [SerializeField] private Material glow;

        private readonly List<Material> _copies = new List<Material>();
        private Material _paint, _rims, _glow;
        private Action<VehicleView> _drive, _store;
        private Action _openTrunk;
        private IReadOnlyPlayerHardware _hardware;
        private Func<bool> _isNight;
        private float _spin, _steering, _speed, _pitch, _roll, _lean, _dive, _lastSpeed, _engineLevel;
        private float _targetYaw, _targetSteering;
        private Vector3 _target, _lastPosition;
        private bool _hasPose, _isOnSnow;
        private Func<Vector3, float> _snowDepth;

        public string VehicleId => vehicleId;
        public override float Speed => _speed;
        public float Steering => _steering;
        public bool IsDriven { get; private set; }

        /// <summary>Vrai pour le véhicule du joueur de cet ordinateur.</summary>
        public bool IsMine => _drive != null;

        /// <summary>Vrai si le joueur porte quelque chose qui se met dans un coffre.</summary>
        private bool IsLoading => _hardware != null && (_hardware.Hands == HandsContent.Computer || _hardware.Hands == HandsContent.Part || _hardware.Hands == HandsContent.Parcels);

        public override string DisplayName => IsLoading ? "dans le coffre" : base.DisplayName;
        public override string ActionText => IsLoading ? "Ranger" : "Conduire";
        public override string SecondaryText => IsMine && !IsDriven && !IsLoading ? "Rentrer au garage" : null;
        public override string TertiaryText => IsMine && !IsDriven && !IsLoading ? "Ouvrir le coffre" : null;
        public override bool IsAvailable => IsMine && !IsDriven;
        public override void InteractSecondary(IGameGateway gateway) => _store(this);
        public override void InteractTertiary(IGameGateway gateway) => _openTrunk();

        public override void Interact(IGameGateway gateway)
        {
            if (IsLoading) gateway.Send(new LoadVehicleCommand());
            else _drive(this);
        }

        /// <param name="isOnSnow">Vrai si les routes de cette région sont enneigées.</param>
        /// <param name="snowDepth">Neige tombée à cet endroit, de 0 (dégagé) à 1.</param>
        public void Initialize(Func<bool> isNight, bool isOnSnow, Func<Vector3, float> snowDepth)
        {
            _isNight = isNight;
            _isOnSnow = isOnSnow;
            _snowDepth = snowDepth;
        }

        /// <summary>Remet ce véhicule au joueur de cet ordinateur.</summary>
        public void Give(Action<VehicleView> drive, Action<VehicleView> store, Action openTrunk, IReadOnlyPlayerHardware hardware)
        {
            _openTrunk = openTrunk;
            _hardware = hardware;
            _drive = drive;
            _store = store;
        }

        public void Dress(VehicleLibrary library, Func<VehicleSlot, VehicleOption> current)
        {
            if (_paint == null)
            {
                _paint = Copy(paint);
                _rims = Copy(rims);
                _glow = Copy(glow);
            }
            Tint(_paint, library.Find(current(VehicleSlot.Paint).Id));
            Tint(_rims, library.Find(current(VehicleSlot.Rims).Id));
            VehicleOption light = current(VehicleSlot.Glow);
            bool isLit = light.Id != VehicleCatalog.NoGlow;
            Color color = isLit ? library.Find(light.Id).color : new Color(0.05f, 0.05f, 0.06f);
            _glow.SetColor(BaseColor, color);
            _glow.SetColor(EmissionColor, isLit ? color.linear * 5f : Color.black);
            underGlow.color = color;
            underGlow.enabled = isLit;
        }

        /// <summary>Montre ce qui est chargé, sur les véhicules dont le coffre est ouvert.</summary>
        public void ShowCargo(int places)
        {
            for (int i = 0; i < cargo.Length; i++) cargo[i].SetActive(i < places);
        }

        private static void Tint(Material target, VehicleLibrary.Entry look)
        {
            target.SetColor(BaseColor, look.color);
            target.SetFloat(Metallic, look.metallic);
            target.SetFloat(Smoothness, look.smoothness);
        }

        private Material Copy(Material source)
        {
            var copy = new Material(source);
            _copies.Add(copy);
            foreach (Renderer item in body.parent.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = item.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == source) materials[i] = copy;
                item.sharedMaterials = materials;
            }
            return copy;
        }

        private void OnDestroy()
        {
            foreach (Material copy in _copies) Destroy(copy);
        }

        // ---------- Place et mouvement ----------

        public override void SetDriven(bool driven)
        {
            if (IsDriven == driven) return;
            IsDriven = driven;
            if (!driven) _speed = 0f;
        }

        public void PlaceAt(Vector3 position, float yaw)
        {
            _speed = _lastSpeed = _pitch = _roll = _lean = _dive = 0f;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _lastPosition = position;
            Settle(1f);
        }

        /// <summary>Position reçue d'un autre joueur.</summary>
        public void Follow(VehiclePose pose)
        {
            _target = new Vector3(pose.X, pose.Y, pose.Z);
            _targetYaw = pose.Yaw;
            _targetSteering = Mathf.Clamp(pose.Steering, -MaxSteering, MaxSteering);
            SetDriven(pose.IsDriven);
            if (_hasPose && (transform.position - _target).sqrMagnitude < TeleportDistance * TeleportDistance) return;
            _hasPose = true;
            PlaceAt(_target, _targetYaw);
        }

        public override void Drive(IReadOnlyPlayerProfile profile, Vector2 move, bool handbrake, float seconds)
        {
            IReadOnlyVehicle data = profile.Garage.Out;
            if (data == null) return;
            float throttle = move.y, turn = move.x;
            float top = data.TopSpeed / 3.6f, reverse = Mathf.Min(6f, top * 0.4f), deep = _snowDepth(transform.position), snowGrip = data.Definition.SnowGrip;
            // La neige fraîche freine et fait glisser, moins avec de bons pneus. Derrière la déneigeuse, tout redevient normal.
            top *= Mathf.Lerp(1f, 0.45f + 0.35f * snowGrip, deep);
            float grip = data.Grip * (_isOnSnow ? snowGrip * Mathf.Lerp(1f, 0.55f + 0.3f * snowGrip, deep) : 1f);
            if (handbrake) _speed = Mathf.MoveTowards(_speed, 0f, 13f * grip * seconds);
            else if (throttle * _speed < -0.05f) _speed = Mathf.MoveTowards(_speed, 0f, 11f * grip * seconds);
            else if (Mathf.Abs(throttle) > 0.01f)
            {
                float limit = throttle > 0f ? top : reverse, room = 1f - Mathf.Clamp01(Mathf.Abs(_speed) / limit);
                _speed = Mathf.Clamp(_speed + throttle * data.Acceleration * (0.12f + 1.15f * Mathf.Sqrt(room)) * seconds, -reverse, top);
            }
            else _speed = Mathf.MoveTowards(_speed, 0f, 1.8f * seconds);

            // Plus on va vite, moins les roues tournent : la citadine reste facile à tenir.
            float angle = Mathf.Lerp(MaxSteering, 5f, Mathf.Sqrt(Mathf.Clamp01(Mathf.Abs(_speed) / 24f)));
            _steering = Mathf.MoveTowards(_steering, turn * angle, 130f * seconds);
            float wheelBase = Mathf.Abs(wheels[0].localPosition.z - wheels[wheels.Length - 1].localPosition.z);
            float most = 8.5f * grip / Mathf.Max(1f, Mathf.Abs(_speed)); // au-delà, il glisserait
            float turned = Mathf.Clamp(_speed * Mathf.Tan(_steering * Mathf.Deg2Rad) / wheelBase, -most, most) * Mathf.Rad2Deg * seconds;

            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(_speed) * seconds / MaxStep));
            float wanted = _speed * seconds / steps, lost = 0f;
            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            for (int i = 0; i < steps; i++)
            {
                rotation *= Quaternion.Euler(0f, turned / steps, 0f);
                Vector3 forward = rotation * Vector3.forward, start = position;
                position = PushOut(position + forward * wanted, rotation);
                lost += Mathf.Abs(wanted) - Mathf.Abs(Vector3.Dot(position - start, forward));
            }
            transform.SetPositionAndRotation(position, rotation);
            if (lost <= 0.002f) return;
            float before = Mathf.Abs(_speed), after = Mathf.Max(0f, before - lost / seconds);
            _speed = Mathf.Sign(_speed) * after;
            if (before - after > 2.5f) Bump(before - after);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            float blend = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
            if (_hasPose)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, new Vector3(_target.x, transform.position.y, _target.z), blend), Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), blend));
                _steering = Mathf.Lerp(_steering, _targetSteering, blend);
                Vector3 moved = transform.position - _lastPosition;
                _speed = Mathf.Lerp(_speed, Vector3.Dot(moved, transform.forward) / Time.deltaTime, blend);
            }
            _lastPosition = transform.position;
            Settle(blend);

            _spin = Mathf.Repeat(_spin + _speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg, 360f);
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(0f, wheel.localPosition.z > 0f && tracks.Length == 0 ? _steering : 0f, 0f) * Quaternion.Euler(_spin, 0f, 0f);
            foreach (TrackView track in tracks) track.Turn(_speed * Time.deltaTime);
            Sound();
            if (beam != null) beam.enabled = IsDriven && _isNight != null && _isNight();
        }

        /// <summary>Pose les quatre roues sur le sol et incline la carrosserie.</summary>
        private void Settle(float blend)
        {
            float front = 0f, back = 0f, left = 0f, right = 0f, length = 1f, width = 1f;
            int half = 0; // autant de roues devant que derrière, et à gauche qu'à droite
            foreach (Transform wheel in wheels)
            {
                Vector3 place = wheel.localPosition;
                if (Mathf.Abs(place.z) < 0.5f) continue; // le galet du milieu ne porte rien
                half++;
                float height = GroundAt(transform.TransformPoint(new Vector3(place.x, 0f, place.z)));
                if (place.z > 0f) front += height; else back += height;
                if (place.x < 0f) left += height; else right += height;
                length = Mathf.Abs(place.z) * 2f;
                width = Mathf.Abs(place.x) * 2f;
            }
            half = Mathf.Max(1, half / 2);
            (front, back, left, right) = (front / half, back / half, left / half, right / half);
            Vector3 position = transform.position;
            position.y = Mathf.Lerp(position.y, (front + back) / 2f, blend);
            transform.position = position;
            _pitch = Mathf.Lerp(_pitch, Mathf.Atan2(back - front, length) * Mathf.Rad2Deg, blend);
            _roll = Mathf.Lerp(_roll, Mathf.Atan2(right - left, width) * Mathf.Rad2Deg, blend);
            float pull = Time.deltaTime > 0f ? Mathf.Clamp((_speed - _lastSpeed) / Time.deltaTime, -10f, 10f) : 0f;
            _lastSpeed = _speed;
            _dive = Mathf.Lerp(_dive, -pull * 0.25f, blend * 0.5f);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(_speed * _steering * 0.02f, -4.5f, 4.5f), blend * 0.6f);
            body.parent.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
            body.localRotation = Quaternion.Euler(_dive, 0f, _lean);
        }

        /// <summary>Hauteur du sol sous une roue. Le rayon part de l'intérieur du véhicule : il ne se touche pas lui-même.</summary>
        private static float GroundAt(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 0.55f, Vector3.down, out RaycastHit hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : point.y;

        private void Sound()
        {
            _engineLevel = Mathf.MoveTowards(_engineLevel, IsDriven ? 1f : 0f, Time.deltaTime * 2.2f);
            float effort = Mathf.Clamp01(Mathf.Abs(_speed) / 20f);
            engine.volume = _engineLevel * Mathf.Lerp(0.22f, 0.5f, effort) * LocalPreferences.MachinesLevel;
            engine.pitch = enginePitch * Mathf.Lerp(0.6f, 0.75f + effort * 0.95f, _engineLevel);
            if (_engineLevel > 0f && !engine.isPlaying) engine.Play();
            else if (_engineLevel <= 0f && engine.isPlaying) engine.Stop();
        }
    }
}
