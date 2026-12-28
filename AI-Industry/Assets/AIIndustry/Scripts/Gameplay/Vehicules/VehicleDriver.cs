using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Met le joueur au volant : il ne marche plus, il conduit, et la caméra passe derrière le véhicule.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class VehicleDriver : MonoBehaviour
    {
        private const float RecenterDelay = 1.3f;

        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform head;
        [Tooltip("Ce qui s'arrête pendant que l'on conduit : marche, regard, interactions, bruits de pas.")]
        [SerializeField] private Behaviour[] onFoot = Array.Empty<Behaviour>();
        [SerializeField] private AvatarView avatarPrefab;

        private PlayerInputReader _input;
        private LocalPreferences _preferences;
        private NotificationChannel _notifications;
        private SoundPlayer _sounds;
        private IReadOnlyPlayerProfile _profile;
        private PlayerMotor _motor;
        private AvatarView _avatar;
        private Vector3 _headPlace;
        private float _yaw, _turn, _tilt = 12f, _still, _distance;
        private int _enteredFrame;

        /// <summary>Ce que l'on conduit, ou null à pied.</summary>
        public DrivableView Ride { get; private set; }

        /// <summary>Véhicule de la rue que l'on conduit, ou null.</summary>
        public VehicleView Vehicle => Ride as VehicleView;
        public bool IsDriving => Ride != null;

        /// <summary>Le joueur monte ou descend.</summary>
        public event Action Changed;

        /// <summary>Le joueur klaxonne.</summary>
        public event Action Honked;

        public void Initialize(PlayerInputReader input, LocalPreferences preferences, NotificationChannel notifications, SoundPlayer sounds, IReadOnlyPlayerProfile profile)
        {
            _input = input;
            _preferences = preferences;
            _notifications = notifications;
            _sounds = sounds;
            _profile = profile;
            _motor = GetComponent<PlayerMotor>();
            _headPlace = head.localPosition;
        }

        public void Enter(DrivableView vehicle)
        {
            if (IsDriving) return;
            if (_profile.Hardware.Hands != HandsContent.Empty)
            {
                _notifications.Post("Posez d'abord ce que vous tenez.");
                return;
            }
            Ride = vehicle;
            _enteredFrame = Time.frameCount;
            foreach (Behaviour item in onFoot) item.enabled = false;
            GetComponent<CharacterController>().enabled = false;
            vehicle.SetDriven(true);
            vehicle.Bumped += OnBumped;
            _yaw = vehicle.transform.eulerAngles.y;
            _turn = vehicle.CameraTurn;
            _tilt = vehicle.CameraTilt;
            _still = RecenterDelay;
            _distance = vehicle.CameraDistance;
            if (vehicle.IsOpen)
            {
                _avatar = Instantiate(avatarPrefab, vehicle.Seat);
                _avatar.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _avatar.Dress(_profile.Avatar);
                if (!vehicle.IsStanding) _avatar.Sit();
            }
            _sounds.Play(vehicle.IsStanding ? SoundId.Interrupteur : SoundId.PorteFerme);
            Changed?.Invoke();
        }

        /// <summary>Descend du côté où il y a la place.</summary>
        public void Exit()
        {
            if (!IsDriving) return;
            DrivableView vehicle = Ride;
            Ride = null;
            vehicle.Bumped -= OnBumped;
            vehicle.SetDriven(false);
            if (_avatar != null) Destroy(_avatar.gameObject);
            _avatar = null;
            head.localPosition = _headPlace;
            head.localRotation = Quaternion.identity;
            GetComponent<CharacterController>().enabled = true;
            foreach (Behaviour item in onFoot) item.enabled = true;
            _motor.Teleport(WayOut(vehicle), vehicle.transform.eulerAngles.y);
            _sounds.Play(vehicle.IsStanding ? SoundId.Interrupteur : SoundId.PorteOuvre);
            Changed?.Invoke();
        }

        private static Vector3 WayOut(DrivableView vehicle)
        {
            Vector3 half = vehicle.Box.size / 2f + Vector3.one * 0.42f;
            foreach (Vector3 side in new[] { new Vector3(-half.x, 0f, 0.3f), new Vector3(half.x, 0f, 0.3f), new Vector3(0f, 0f, -half.z), new Vector3(0f, 0f, half.z) })
            {
                Vector3 place = vehicle.transform.TransformPoint(side) + Vector3.up * 0.12f;
                if (!Physics.CheckCapsule(place + Vector3.up * 0.35f, place + Vector3.up * 1.5f, 0.26f, Physics.DefaultRaycastLayers | Physics.IgnoreRaycastLayer, QueryTriggerInteraction.Ignore)) return place;
            }
            return vehicle.transform.position + Vector3.up * (vehicle.Box.center.y + half.y);
        }

        private void Update()
        {
            if (!IsDriving) return;
            bool controlled = _input.GameplayEnabled;
            if (controlled && _input.InteractPressed && Time.frameCount > _enteredFrame)
            {
                if (!Ride.Act()) Exit();
                return;
            }
            if (controlled && _input.SecondaryPressed && Time.frameCount > _enteredFrame && !Ride.ActSecondary()) Honked?.Invoke();
            if (Ride == null || Time.deltaTime <= 0f) return;
            Vector2 move = controlled ? _input.Move : Vector2.zero;
            // Menu ouvert : le véhicule s'arrête tout seul.
            Ride.Drive(_profile, move, !controlled || _input.JumpHeld, Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!IsDriving) return;
            Transform vehicle = Ride.transform;
            transform.SetPositionAndRotation(vehicle.position, vehicle.rotation);
            if (_input.GameplayEnabled)
            {
                Vector2 delta = _input.LookDelta * (config.DegreesPerPixel * _preferences.MouseSensitivity);
                _still = delta.sqrMagnitude > 0.0001f ? 0f : _still + Time.deltaTime;
                _turn = Mathf.DeltaAngle(0f, _turn + delta.x);
                _tilt = Mathf.Clamp(_tilt - delta.y, -4f, 60f);
            }
            // La vue revient derrière le véhicule quand on ne touche plus à la souris.
            if (_still > RecenterDelay && Mathf.Abs(Ride.Speed) > 1.5f)
            {
                float back = 1f - Mathf.Exp(-2.4f * Time.deltaTime);
                _turn = Mathf.Lerp(_turn, Ride.CameraTurn, back);
                _tilt = Mathf.Lerp(_tilt, Ride.CameraTilt, back);
            }
            _yaw = Mathf.LerpAngle(_yaw, vehicle.eulerAngles.y, 1f - Mathf.Exp(-6f * Time.deltaTime));
            Quaternion rotation = Quaternion.Euler(_tilt, _yaw + _turn, 0f);
            Vector3 pivot = vehicle.position + Vector3.up * (Ride.Box.center.y + Ride.Box.size.y * 0.32f);
            float wanted = Ride.CameraDistance * (1f + Mathf.Clamp01(Mathf.Abs(Ride.Speed) / 26f) * 0.16f);
            if (Physics.SphereCast(pivot, 0.22f, rotation * Vector3.back, out RaycastHit hit, wanted, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider != Ride.Box)
            {
                wanted = Mathf.Max(1.2f, hit.distance);
                _distance = Mathf.Min(_distance, wanted); // tout de suite devant le mur, sinon on verrait à travers
            }
            _distance = Mathf.Lerp(_distance, wanted, 1f - Mathf.Exp(-4f * Time.deltaTime));
            head.SetPositionAndRotation(pivot + rotation * new Vector3(0f, 0.25f, -_distance), rotation);
        }

        private void OnBumped(float strength) => _sounds.PlayAt(SoundId.Choc, Ride.transform.position, Mathf.Clamp01(strength / 12f));
    }
}
