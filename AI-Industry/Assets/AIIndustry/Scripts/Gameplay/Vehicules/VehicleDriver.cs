using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Met le joueur au volant : il ne marche plus, il conduit, et la caméra passe derrière le véhicule.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class VehicleDriver : MonoBehaviour
    {
        private const float InsideTilt = 11f; // on voit la route et les compteurs
        private const float RecenterDelay = 1.3f, InsideTurn = 128f;
        private static readonly int CabinPlace = Shader.PropertyToID("_PluieCabine"), CabinSize = Shader.PropertyToID("_PluieCabineTaille");

        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform head;
        [Tooltip("Ce qui s'arrête pendant que l'on conduit : marche, regard, interactions, bruits de pas.")]
        [SerializeField] private Behaviour[] onFoot = Array.Empty<Behaviour>();
        [SerializeField] private AvatarView avatarPrefab;

        private PlayerInputReader _input;
        private LocalPreferences _preferences;
        private NotificationChannel _notifications;
        private SoundPlayer _sounds;
        private IReadOnlyPlayerProfile _profile, _owner;
        private IReadOnlyWorld _world;
        private Vector3 _sway;
        private bool _wasInside;
        private PlayerMotor _motor;
        private AvatarView _avatar;
        private Vector3 _headPlace;
        private float _yaw, _turn, _tilt = 12f, _still, _distance, _shake;
        private int _enteredFrame;

        /// <summary>Ce que l'on conduit, ou null à pied.</summary>
        public DrivableView Ride { get; private set; }

        /// <summary>Véhicule de la rue que l'on conduit, ou null.</summary>
        public VehicleView Vehicle => Ride as VehicleView;
        public bool IsDriving => Ride != null;

        /// <summary>Siège occupé : 0 pour le conducteur.</summary>
        public int Seat { get; private set; }

        /// <summary>Vrai si l'on se laisse conduire par un autre joueur.</summary>
        public bool IsPassenger => IsDriving && Seat > 0;

        /// <summary>Vrai si l'on conduit avec la vue du conducteur.</summary>
        public bool IsInside => IsDriving && Eye != null && _preferences.DrivesInside;

        /// <summary>Vrai si cet engin a une vue intérieure.</summary>
        public bool CanLookInside => IsDriving && Eye != null;

        private Transform Eye => Ride is VehicleView car ? car.EyeAt(Seat) : Ride.Eye;
        private Transform SeatPlace => Ride is VehicleView car ? car.SeatAt(Seat) : Ride.Seat;

        /// <summary>Le joueur monte ou descend.</summary>
        public event Action Changed;

        /// <summary>Le joueur veut descendre d'un véhicule de la rue. La partie décide, puis il descend.</summary>
        public event Action LeaveAsked;

        /// <summary>Le joueur klaxonne.</summary>
        public event Action Honked;

        public void Initialize(PlayerInputReader input, LocalPreferences preferences, NotificationChannel notifications, SoundPlayer sounds, IReadOnlyPlayerProfile profile, IReadOnlyWorld world)
        {
            _world = world;
            _input = input;
            _preferences = preferences;
            _notifications = notifications;
            _sounds = sounds;
            _profile = profile;
            _motor = GetComponent<PlayerMotor>();
            _headPlace = head.localPosition;
        }

        /// <summary>S'installe dans un engin à lui.</summary>
        public void Enter(DrivableView vehicle) => Enter(vehicle, 0, _profile);

        /// <param name="seat">0 pour le conducteur, à partir de 1 pour un passager.</param>
        /// <param name="owner">À qui est le véhicule : son moteur et ses pneus comptent, pas les nôtres.</param>
        public void Enter(DrivableView vehicle, int seat, IReadOnlyPlayerProfile owner)
        {
            if (IsDriving) return;
            if (_profile.Hardware.Hands != HandsContent.Empty)
            {
                _notifications.Post("Posez d'abord ce que vous tenez.");
                return;
            }
            Ride = vehicle;
            Seat = seat;
            _owner = owner;
            _shake = 0f;
            _enteredFrame = Time.frameCount;
            foreach (Behaviour item in onFoot) item.enabled = false;
            GetComponent<CharacterController>().enabled = false;
            if (seat == 0) vehicle.SetDriven(true);
            vehicle.Bumped += OnBumped;
            _yaw = vehicle.transform.eulerAngles.y;
            _turn = vehicle.CameraTurn;
            _tilt = vehicle.CameraTilt;
            _still = RecenterDelay;
            _distance = vehicle.CameraDistance;
            if (vehicle.IsOpen || vehicle.Eye != null)
            {
                _avatar = Instantiate(avatarPrefab, SeatPlace);
                _avatar.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _avatar.Dress(_profile.Avatar);
                if (!vehicle.IsStanding) _avatar.Sit();
            }
            if (vehicle is VehicleView car) car.LightDashboard(owner, _world);
            _wasInside = false;
            ShowInside();
            _sounds.Play(vehicle.IsStanding ? SoundId.Interrupteur : SoundId.PorteFerme);
            Changed?.Invoke();
        }

        /// <summary>Descend du côté où il y a la place.</summary>
        public void Exit()
        {
            if (!IsDriving) return;
            DrivableView vehicle = Ride;
            if (_wasInside) vehicle.SetInside(false);
            _wasInside = false;
            Shader.SetGlobalVector(CabinSize, Vector4.zero);
            Ride = null;
            vehicle.Bumped -= OnBumped;
            if (Seat == 0) vehicle.SetDriven(false);
            Seat = 0;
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
            if (vehicle is VehicleView boat && boat.IsBoat)
            {
                boat.TryLand(out Vector3 shore);
                return shore;
            }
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
            if (controlled && _input.InteractPressed && Time.frameCount > _enteredFrame && Vehicle != null && Vehicle.IsTumbling) return;
            if (controlled && _input.InteractPressed && Time.frameCount > _enteredFrame)
            {
                if (Vehicle != null && Vehicle.IsBoat && !Vehicle.TryLand(out _)) _notifications.Post("Approchez-vous d'un ponton ou d'une plage pour descendre.");
                else if (Vehicle != null) LeaveAsked?.Invoke();
                else if (!Ride.Act()) Exit();
                return;
            }
            if (controlled && _input.SecondaryPressed && Time.frameCount > _enteredFrame && !IsPassenger && !Ride.ActSecondary()) Honked?.Invoke();
            if (controlled && Ride != null && _input.ViewPressed && CanLookInside)
            {
                _preferences.DrivesInside = !_preferences.DrivesInside;
                ShowInside();
                Changed?.Invoke();
            }
            if (Ride == null || IsPassenger || Time.deltaTime <= 0f) return;
            Vector2 move = controlled ? _input.Move : Vector2.zero;
            // Menu ouvert : le véhicule s'arrête tout seul.
            Ride.Drive(_owner, move, !controlled || _input.JumpHeld, Time.deltaTime);
        }

        /// <summary>Passe au poste de conduite, ou derrière le véhicule.</summary>
        private void ShowInside()
        {
            if (IsInside == _wasInside) return;
            _wasInside = IsInside;
            Ride.SetInside(_wasInside);
            if (_avatar != null) _avatar.SetHeadVisible(!_wasInside);
            _turn = _wasInside ? 0f : Ride.CameraTurn;
            _tilt = _wasInside ? InsideTilt : Ride.CameraTilt;
            _yaw = Ride.transform.eulerAngles.y;
            _sway = Vector3.zero;
            if (!_wasInside) Shader.SetGlobalVector(CabinSize, Vector4.zero);
        }

        /// <summary>Tête du conducteur : attachée à la carrosserie, un peu bousculée par la route.</summary>
        private void LookFromInside()
        {
            Transform eye = Eye;
            Vector2 pull = Vehicle != null ? Vehicle.Pull : Vector2.zero;
            var lean = new Vector3(-Mathf.Clamp(pull.x, -9f, 9f) * 0.0045f, 0f, -Mathf.Clamp(pull.y, -11f, 11f) * 0.006f);
            _sway = Vector3.Lerp(_sway, lean, 1f - Mathf.Exp(-5f * Time.deltaTime));
            // Pour regarder derrière soi, on se penche vers la vitre.
            float back = Mathf.InverseLerp(70f, InsideTurn, Mathf.Abs(_turn)) * Mathf.Sign(_turn);
            if (!Ride.IsOpen)
            {
                // Il ne pleut ni ne neige dans la cabine.
                Shader.SetGlobalMatrix(CabinPlace, Matrix4x4.Translate(-Ride.Box.center) * Ride.transform.worldToLocalMatrix);
                Shader.SetGlobalVector(CabinSize, Ride.Box.size / 2f + Vector3.one * 0.05f);
            }
            head.SetPositionAndRotation(eye.TransformPoint(_sway + new Vector3(back * 0.12f, 0f, 0f)), eye.rotation * Quaternion.Euler(_tilt, _turn, 0f) * Shake());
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
                _turn = IsInside ? Mathf.Clamp(_turn + delta.x, -InsideTurn, InsideTurn) : Mathf.DeltaAngle(0f, _turn + delta.x);
                _tilt = Mathf.Clamp(_tilt - delta.y, IsInside ? -50f : -4f, 60f);
            }
            // La vue revient derrière le véhicule quand on ne touche plus à la souris.
            if (_still > RecenterDelay && Mathf.Abs(Ride.Speed) > 1.5f)
            {
                float back = 1f - Mathf.Exp(-2.4f * Time.deltaTime);
                _turn = Mathf.Lerp(_turn, IsInside ? 0f : Ride.CameraTurn, back);
                _tilt = Mathf.Lerp(_tilt, IsInside ? InsideTilt : Ride.CameraTilt, back);
            }
            if (_avatar != null && !IsPassenger && Ride.Grips is Transform[] grips && grips.Length == 2) _avatar.Reach(grips[0], grips[1]);
            if (IsInside)
            {
                LookFromInside();
                return;
            }
            // En plein tonneau, la vue ne tourne pas avec la voiture : on la regarde rouler.
            if (Vehicle == null || !Vehicle.IsTumbling) _yaw = Mathf.LerpAngle(_yaw, vehicle.eulerAngles.y, 1f - Mathf.Exp(-6f * Time.deltaTime));
            Quaternion rotation = Quaternion.Euler(_tilt, _yaw + _turn, 0f);
            Vector3 pivot = vehicle.position + Vector3.up * (Ride.Box.center.y + Ride.Box.size.y * 0.32f);
            float wanted = Ride.CameraDistance * (1f + Mathf.Clamp01(Mathf.Abs(Ride.Speed) / 26f) * 0.16f);
            if (Physics.SphereCast(pivot, 0.22f, rotation * Vector3.back, out RaycastHit hit, wanted, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider != Ride.Box)
            {
                wanted = Mathf.Max(1.2f, hit.distance);
                _distance = Mathf.Min(_distance, wanted); // tout de suite devant le mur, sinon on verrait à travers
            }
            _distance = Mathf.Lerp(_distance, wanted, 1f - Mathf.Exp(-4f * Time.deltaTime));
            head.SetPositionAndRotation(pivot + rotation * new Vector3(0f, 0.25f, -_distance), rotation * Shake());
        }

        /// <summary>Le véhicule que l'on conduit vient de prendre un choc, avec sa force.</summary>
        public event Action<float> Bumped;

        private void OnBumped(float strength)
        {
            Bumped?.Invoke(strength);
            _shake = Mathf.Max(_shake, Mathf.Clamp01(strength / 16f));
            _sounds.PlayAt(SoundId.Choc, Ride.transform.position, Mathf.Clamp(strength / 12f, 0.15f, 1f));
        }

        /// <summary>Secousse de la vue après un choc.</summary>
        private Quaternion Shake()
        {
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.2f);
            float force = _shake * _shake * 3.5f, time = Time.time * 27f;
            return Quaternion.Euler((Mathf.PerlinNoise(time, 0.3f) - 0.5f) * force, (Mathf.PerlinNoise(0.7f, time) - 0.5f) * force, (Mathf.PerlinNoise(time, time) - 0.5f) * force);
        }
    }
}
