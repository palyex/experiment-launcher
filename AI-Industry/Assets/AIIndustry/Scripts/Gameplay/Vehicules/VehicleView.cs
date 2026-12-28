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
    [RequireComponent(typeof(BoxCollider))]
    public sealed class VehicleView : Interactable
    {
        private const float Smoothing = 12f, TeleportDistance = 9f, MaxStep = 0.18f, MaxSteering = 34f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Metallic = Shader.PropertyToID("_Metallic"), Smoothness = Shader.PropertyToID("_Smoothness"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly Collider[] s_touching = new Collider[24];

        [SerializeField] private string vehicleId = "";
        [Tooltip("Carrosserie : elle penche dans les virages et suit les bosses.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.31f;
        [Tooltip("Là où s'assoit le conducteur : le point entre ses pieds quand il est debout.")]
        [SerializeField] private Transform seat;
        [Tooltip("Vrai si le conducteur se voit de dehors.")]
        [SerializeField] private bool isOpen;
        [SerializeField, Min(1f)] private float cameraDistance = 6f;
        [SerializeField] private Light beam;
        [SerializeField] private Light underGlow;
        [SerializeField] private AudioSource engine;
        [SerializeField, Range(0.4f, 2f)] private float enginePitch = 1f;
        [SerializeField] private Material paint;
        [SerializeField] private Material rims;
        [SerializeField] private Material glow;

        private readonly List<Material> _copies = new List<Material>();
        private Material _paint, _rims, _glow;
        private BoxCollider _box;
        private Action<VehicleView> _drive, _store;
        private Func<bool> _isNight;
        private float _spin, _steering, _speed, _pitch, _roll, _lean, _dive, _lastSpeed, _engineLevel;
        private float _targetYaw, _targetSteering;
        private Vector3 _target, _lastPosition;
        private bool _hasPose;

        public string VehicleId => vehicleId;
        public Transform Seat => seat;
        public bool IsOpen => isOpen;
        public float CameraDistance => cameraDistance;
        public BoxCollider Box => _box != null ? _box : _box = GetComponent<BoxCollider>();

        /// <summary>Vitesse vers l'avant, en mètres par seconde.</summary>
        public float Speed => _speed;
        public float Steering => _steering;
        public bool IsDriven { get; private set; }

        /// <summary>Vrai pour le véhicule du joueur de cet ordinateur.</summary>
        public bool IsMine => _drive != null;

        /// <summary>Force d'un choc, en mètres par seconde perdus.</summary>
        public event Action<float> Bumped;

        public override string ActionText => "Conduire";
        public override string SecondaryText => IsMine && !IsDriven ? "Rentrer au garage" : null;
        public override bool IsAvailable => IsMine && !IsDriven;
        public override void Interact(IGameGateway gateway) => _drive(this);
        public override void InteractSecondary(IGameGateway gateway) => _store(this);

        public void Initialize(Func<bool> isNight) => _isNight = isNight;

        /// <summary>Remet ce véhicule au joueur de cet ordinateur.</summary>
        public void Give(Action<VehicleView> drive, Action<VehicleView> store)
        {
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

        public void SetDriven(bool driven)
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

        /// <summary>Une image de conduite.</summary>
        /// <param name="throttle">De -1 (freiner, reculer) à 1.</param>
        /// <param name="turn">De -1 (gauche) à 1.</param>
        public void Drive(IReadOnlyVehicle data, float throttle, float turn, bool handbrake, float seconds)
        {
            float top = data.TopSpeed / 3.6f, reverse = Mathf.Min(6f, top * 0.4f), grip = data.Grip;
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
            if (before - after > 2.5f) Bumped?.Invoke(before - after);
        }

        /// <summary>Écarte le véhicule des murs, des arbres et des autres véhicules.</summary>
        private Vector3 PushOut(Vector3 position, Quaternion rotation)
        {
            BoxCollider box = Box;
            for (int turn = 0; turn < 3; turn++)
            {
                int count = Physics.OverlapBoxNonAlloc(position + rotation * box.center, box.size / 2f, s_touching, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    Collider other = s_touching[i];
                    if (other == box || !Physics.ComputePenetration(box, position, rotation, other, other.transform.position, other.transform.rotation, out Vector3 away, out float depth)) continue;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.1f) continue; // un sol, pas un mur
                    position += away.normalized * (depth + 0.002f);
                    moved = true;
                }
                if (!moved) break;
            }
            return position;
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
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(0f, wheel.localPosition.z > 0f ? _steering : 0f, 0f) * Quaternion.Euler(_spin, 0f, 0f);
            Sound();
            if (beam != null) beam.enabled = IsDriven && _isNight != null && _isNight();
        }

        /// <summary>Pose les quatre roues sur le sol et incline la carrosserie.</summary>
        private void Settle(float blend)
        {
            float front = 0f, back = 0f, left = 0f, right = 0f, length = 1f, width = 1f;
            foreach (Transform wheel in wheels)
            {
                Vector3 place = wheel.localPosition;
                float height = GroundAt(transform.TransformPoint(new Vector3(place.x, 0f, place.z)));
                if (place.z > 0f) front += height / 2f; else back += height / 2f;
                if (place.x < 0f) left += height / 2f; else right += height / 2f;
                length = Mathf.Abs(place.z) * 2f;
                width = Mathf.Abs(place.x) * 2f;
            }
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
            engine.volume = _engineLevel * Mathf.Lerp(0.22f, 0.5f, effort);
            engine.pitch = enginePitch * Mathf.Lerp(0.6f, 0.75f + effort * 0.95f, _engineLevel);
            if (_engineLevel > 0f && !engine.isPlaying) engine.Play();
            else if (_engineLevel <= 0f && engine.isPlaying) engine.Stop();
        }
    }
}
