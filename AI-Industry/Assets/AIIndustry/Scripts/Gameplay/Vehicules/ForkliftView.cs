using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Chariot élévateur du local : on le conduit debout, il glisse ses fourches sous un serveur, le lève et le repose ailleurs.
    /// La partie sait qui est dessus et ce qu'il porte ; l'endroit exact où il roule n'est que visuel, comme pour les véhicules.
    /// </summary>
    public sealed class ForkliftView : DrivableView
    {
        private const float TopSpeed = 2.7f, LoadedSpeed = 1.8f, Acceleration = 3.2f, Braking = 6.5f, TurnSpeed = 88f, TurnAcceleration = 300f, MaxStep = 0.12f;
        private const float RestHeight = 0f, LiftHeight = 0.2f, LiftSpeed = 0.34f, Reach = 0.62f, KeepOut = 0.012f, PlaceTurn = 15f;

        /// <summary>Hauteur de la plateforme du conducteur.</summary>
        public const float PlatformHeight = 0.11f;

        private const float ForkLength = 1.04f, ForkHeight = 0.2f;

        [SerializeField] private Transform[] wheels = System.Array.Empty<Transform>();
        [Tooltip("Tablier et fourches : il monte et descend le long du mât.")]
        [SerializeField] private Transform carriage;
        [Tooltip("Là où s'accroche le serveur porté : milieu du dessous de l'armoire.")]
        [SerializeField] private Transform load;
        [SerializeField] private AudioSource engine;
        [Tooltip("Montre où le serveur sera reposé.")]
        [SerializeField] private Renderer marker;
        [SerializeField] private Material free;
        [SerializeField] private Material blocked;

        private readonly RaycastHit[] _rays = new RaycastHit[8];
        private readonly Collider[] _hits = new Collider[8];
        private SpaceContext _context;
        private VehicleDriver _driver;
        private Vector3 _emptySize, _emptyCenter;
        private float _speed, _turn, _spin, _engineLevel, _height;
        private bool _isDriven, _wasLoaded;

        public override float Speed => _speed;
        public override bool IsStanding => true;
        public override float CameraTilt => 24f;
        public override float CameraTurn => 32f; // de côté, sinon le mât cache les fourches
        public override string ActionText => "Conduire";
        public override bool IsAvailable => _driver != null && !_isDriven;

        /// <summary>Où s'accroche un serveur soulevé.</summary>
        public Transform Load => load;

        private IReadOnlyPlayerHardware Hardware => _context.Profile.Hardware;
        private bool IsLoaded => _isDriven && Hardware.Hands == HandsContent.Computer;

        /// <summary>Serveur que les fourches peuvent soulever d'ici, ou null.</summary>
        public MachineView Target { get; private set; }

        /// <summary>Vrai si le serveur porté tient à l'endroit où il est.</summary>
        public bool CanPutDown { get; private set; }

        /// <summary>Ce que fera la touche principale, ou null.</summary>
        public string ActText => IsLoaded ? CanPutDown ? "poser" : null : Target != null ? "soulever" : null;

        public void Bind(SpaceContext context)
        {
            _context = context;
            _emptySize = Box.size;
            _emptyCenter = Box.center;
            Refresh();
        }

        /// <summary>Remet le chariot au joueur de cet ordinateur.</summary>
        public void Give(VehicleDriver driver) => _driver = driver;

        public override void Interact(IGameGateway gateway) => gateway.Send(new RideForkliftCommand(true));

        public override bool Act()
        {
            if (IsLoaded)
            {
                if (CanPutDown) _context.Gateway.Send(new PlaceHeldCommand(Destination()));
                else _context.Notifications.Post("Pas la place ici pour le serveur.");
            }
            else if (Target != null) _context.Gateway.Send(new LiftServerCommand(Target.Data.Id));
            else _context.Notifications.Post("Glissez les fourches sous un serveur pour le soulever.");
            return true;
        }

        public override bool ActSecondary()
        {
            _context.Gateway.Send(new RideForkliftCommand(false));
            return true;
        }

        /// <summary>Suit la partie : c'est elle qui accepte que le joueur monte ou descende.</summary>
        public void Refresh()
        {
            bool isDriven = Hardware.IsOnForklift;
            if (isDriven != _isDriven)
            {
                _isDriven = isDriven;
                if (_driver != null && isDriven) _driver.Enter(this);
                else if (_driver != null && _driver.Ride == this) _driver.Exit();
            }
            if (IsLoaded == _wasLoaded) return;
            _wasLoaded = IsLoaded;
            // Chargé, il est plus long : le serveur ne doit pas entrer dans les murs.
            float length = _wasLoaded ? load.localPosition.z + carriage.localPosition.z + CarriedDepth / 2f - (_emptyCenter.z + _emptySize.z / 2f) : 0f;
            Box.size = _emptySize + new Vector3(0f, 0f, length);
            Box.center = _emptyCenter + new Vector3(0f, 0f, length / 2f);
        }

        public override void SetDriven(bool driven)
        {
            if (!driven) _speed = _turn = 0f;
        }

        public override void Drive(IReadOnlyPlayerProfile profile, Vector2 move, bool brake, float seconds)
        {
            float top = IsLoaded ? LoadedSpeed : TopSpeed, wanted = brake ? 0f : move.y * top;
            _speed = Mathf.MoveTowards(_speed, wanted, (Mathf.Abs(wanted) < Mathf.Abs(_speed) || wanted * _speed < 0f ? Braking : Acceleration) * seconds);
            // Ses roues arrière pivotent : il tourne presque sur place. En marche arrière, il part du côté où l'on braque.
            _turn = Mathf.MoveTowards(_turn, brake ? 0f : move.x * TurnSpeed * (_speed < -0.05f ? -1f : 1f), TurnAcceleration * seconds);

            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(_speed) * seconds / MaxStep, Mathf.Abs(_turn) * seconds / 4f)));
            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            float lost = 0f;
            for (int i = 0; i < steps; i++)
            {
                Quaternion turned = rotation * Quaternion.Euler(0f, _turn * seconds / steps, 0f);
                Vector3 forward = turned * Vector3.forward, start = position, next = KeepForksOut(PushOut(position + forward * (_speed * seconds / steps), turned), forward);
                next.y = start.y;
                if (!_context.Space.Contains(next + Vector3.up * 0.5f) || (next - start).sqrMagnitude > 0.09f) // il ne sort pas du local
                {
                    _speed = _turn = 0f;
                    break;
                }
                lost += Mathf.Abs(_speed * seconds / steps) - Mathf.Abs(Vector3.Dot(next - start, forward));
                position = next;
                rotation = turned;
            }
            transform.SetPositionAndRotation(position, rotation);
            if (lost <= 0.002f) return;
            float before = Mathf.Abs(_speed), after = Mathf.Max(0f, before - lost / seconds);
            _speed = Mathf.Sign(_speed) * after;
            if (before - after > 1f) Bump(before - after);
        }

        /// <summary>Les fourches passent sous un serveur, mais pas dans un mur.</summary>
        private Vector3 KeepForksOut(Vector3 position, Vector3 forward)
        {
            if (IsLoaded) return position;
            float mast = Box.center.z + Box.size.z / 2f - 0.1f;
            int count = Physics.RaycastNonAlloc(position + Vector3.up * ForkHeight + forward * mast, forward, _rays, ForkLength + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float room = ForkLength + 0.1f;
            for (int i = 0; i < count; i++)
                if (_rays[i].collider != Box && !(_rays[i].collider.GetComponentInParent<MachineView>() is MachineView machine && machine.Data.Build.IsServer)) room = Mathf.Min(room, _rays[i].distance);
            return position - forward * (ForkLength + 0.1f - room);
        }

        private void Update()
        {
            if (_context == null || Time.deltaTime <= 0f) return;
            if (_isDriven && _driver == null) FollowOwner();
            _height = Mathf.MoveTowards(_height, IsLoaded ? LiftHeight : RestHeight, LiftSpeed * Time.deltaTime);
            carriage.localPosition = new Vector3(carriage.localPosition.x, _height, carriage.localPosition.z);
            _spin = Mathf.Repeat(_spin + _speed * Time.deltaTime / 0.12f * Mathf.Rad2Deg, 360f);
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(_spin, 0f, 0f);
            Target = _isDriven && !IsLoaded && _driver != null ? FindTarget() : null;
            CanPutDown = IsLoaded && _driver != null && IsFree();
            ShowMarker();
            Sound();
        }

        /// <summary>Chez un autre joueur, le chariot suit son conducteur.</summary>
        private void FollowOwner()
        {
            FriendView friend = _context.Space.Hands != null ? _context.Space.Hands.GetComponentInParent<FriendView>() : null;
            if (friend == null) return;
            Transform owner = friend.transform;
            Vector3 before = transform.position, place = owner.position;
            if (!_context.Space.Contains(place + Vector3.up * 0.5f)) return;
            place.y = before.y;
            transform.SetPositionAndRotation(place, Quaternion.Euler(0f, owner.eulerAngles.y, 0f));
            _speed = Vector3.Dot(place - before, transform.forward) / Time.deltaTime;
        }

        private MachineView FindTarget()
        {
            MachineView best = null;
            float nearest = Reach;
            Vector3 forks = LoadPoint;
            foreach (MachineView machine in _context.Space.Machines.All)
            {
                if (!machine.Data.Build.IsServer) continue;
                Vector3 gap = machine.Ground - forks;
                if (Mathf.Abs(gap.y) > 0.5f) continue;
                gap.y = 0f;
                if (gap.magnitude >= nearest) continue;
                nearest = gap.magnitude;
                best = machine;
            }
            return best;
        }

        private Vector3 LoadPoint
        {
            get
            {
                Vector3 point = load.position;
                point.y = transform.position.y;
                return point;
            }
        }

        /// <summary>L'armoire se pose bien droite, à 15 degrés près, comme tout le reste.</summary>
        private Placement Destination()
        {
            float yaw = load.eulerAngles.y - _context.Space.transform.eulerAngles.y;
            return _context.Space.ToPlacement(LoadPoint, Mathf.Round(yaw / PlaceTurn) * PlaceTurn + _context.Space.transform.eulerAngles.y);
        }

        private bool IsFree()
        {
            Placement place = Destination();
            if (!_context.Space.Layout.Contains(place)) return false;
            MachineView carried = _context.Space.Machines.Find(Carried.Id);
            Vector3 size = carried.Size, half = new Vector3(size.x / 2f - KeepOut, size.y / 2f - 0.05f, size.z / 2f - KeepOut);
            var turn = Quaternion.Euler(0f, (float)place.Yaw + _context.Space.transform.eulerAngles.y, 0f);
            int count = Physics.OverlapBoxNonAlloc(LoadPoint + Vector3.up * (half.y + 0.07f), half, _hits, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (_hits[i] != Box) return false;
            return true;
        }

        private float CarriedDepth => _context.Space.Machines.Find(Carried.Id).Size.z;

        private IReadOnlyComputer Carried
        {
            get
            {
                foreach (IReadOnlyComputer computer in Hardware.Computers) if (computer.IsCarried && computer.Build.IsServer) return computer;
                return null;
            }
        }

        /// <summary>Cadre lumineux au sol : sous le serveur visé, ou là où l'on va poser celui que l'on porte.</summary>
        private void ShowMarker()
        {
            MachineView shown = IsLoaded && _driver != null ? _context.Space.Machines.Find(Carried.Id) : Target;
            marker.enabled = shown != null;
            if (shown == null) return;
            marker.sharedMaterial = Target != null || CanPutDown ? free : blocked;
            Vector3 size = shown.Size, place = IsLoaded ? LoadPoint : shown.Ground;
            float yaw = IsLoaded ? (float)Destination().Yaw + _context.Space.transform.eulerAngles.y : shown.transform.eulerAngles.y + (float)shown.Data.Placement.Yaw;
            marker.transform.SetPositionAndRotation(place + Vector3.up * 0.012f, Quaternion.Euler(0f, yaw, 0f));
            marker.transform.localScale = new Vector3(size.x + 0.12f, 1f, size.z + 0.12f);
        }

        private void Sound()
        {
            _engineLevel = Mathf.MoveTowards(_engineLevel, _isDriven ? 1f : 0f, Time.deltaTime * 2.5f);
            float effort = Mathf.Clamp01(Mathf.Abs(_speed) / TopSpeed + (Mathf.Approximately(_height, IsLoaded ? LiftHeight : RestHeight) ? 0f : 0.7f));
            engine.volume = _engineLevel * Mathf.Lerp(0.03f, 0.2f, effort) * LocalPreferences.MachinesLevel;
            engine.pitch = Mathf.Lerp(0.9f, 1.75f, effort);
            if (_engineLevel > 0f && !engine.isPlaying) engine.Play();
            else if (_engineLevel <= 0f && engine.isPlaying) engine.Stop();
        }
    }
}
