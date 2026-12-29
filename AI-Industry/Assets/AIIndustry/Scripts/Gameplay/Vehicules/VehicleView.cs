using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Un véhicule dans la rue. Le sien se conduit avec VehicleDriver ; celui d'un autre joueur suit la position reçue.
    /// L'avant est vers +Z, l'origine au sol, entre les roues.
    /// </summary>
    public sealed partial class VehicleView : DrivableView
    {
        private const float Smoothing = 12f, TeleportDistance = 9f, MaxStep = 0.18f, MaxSteering = 42f, MostWheelTurn = 95f, Gravity = 9.81f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Metallic = Shader.PropertyToID("_Metallic"), Smoothness = Shader.PropertyToID("_Smoothness"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private string vehicleId = "";
        [Tooltip("Carrosserie : elle penche dans les virages et suit les bosses.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.31f;
        [Tooltip("Chenilles. Un véhicule à chenilles ne braque pas ses roues.")]
        [SerializeField] private TrackView[] tracks = Array.Empty<TrackView>();
        [SerializeField] private VehicleTrunk trunk;
        [Tooltip("Tôles qui s'enfoncent dans un choc.")]
        [SerializeField] private DentedBody sheets;
        [Header("Passagers")]
        [Tooltip("Sièges des passagers, à partir du siège 1.")]
        [SerializeField] private Transform[] passengerSeats = Array.Empty<Transform>();
        [SerializeField] private Transform[] passengerEyes = Array.Empty<Transform>();
        [Header("Poste de conduite")]
        [SerializeField] private Transform eye;
        [Tooltip("Volant ou guidon. Il tourne autour de son axe avant.")]
        [SerializeField] private Transform steeringWheel;
        [Tooltip("Tours de volant pour un degré de roue.")]
        [SerializeField] private float steeringRatio = 5f;
        [SerializeField] private Transform[] grips = Array.Empty<Transform>();
        [SerializeField] private Dashboard dashboard;
        [Tooltip("Vitres vues de dehors, puis de l'intérieur.")]
        [SerializeField] private Material glassOutside;
        [SerializeField] private Material glassInside;
        [Header("Châssis")]
        [Tooltip("Nombre de rapports. 1 : pas de boîte de vitesses.")]
        [SerializeField, Range(1, 6)] private int gears = 5;
        [Tooltip("Inclinaison dans les virages, en degrés par mètre par seconde carrée.")]
        [SerializeField] private float softness = 0.45f;
        [SerializeField] private Light beam;
        [SerializeField] private Light underGlow;
        [SerializeField] private AudioSource engine;
        [SerializeField, Range(0.4f, 2f)] private float enginePitch = 1f;
        [SerializeField] private Material paint;
        [SerializeField] private Material rims;
        [SerializeField] private Material glow;

        private readonly List<Material> _copies = new List<Material>();
        private Material _paint, _rims, _glow;
        private IGameGateway _gateway;
        private IReadOnlyPlayerHardware _hardware;
        private Func<bool> _isNight;
        private float _spin, _steering, _speed, _pitch, _roll, _lean, _dive, _lastSpeed, _engineLevel, _slip, _turnRate, _heave, _heaveSpeed, _shift;
        private int _gear = 1;
        private float _targetYaw, _targetSteering;
        private Vector3 _target, _lastPosition;
        private bool _hasPose, _isOnSnow;
        private Func<Vector3, float> _snowDepth;
        private Func<float> _temperature;
        private Renderer[] _outside;
        private Quaternion _wheelRest;
        private float _loadShare, _kick, _struck;
        private Vector3 _shove;

        public string VehicleId => vehicleId;
        public override float Speed => _speed;
        public float Steering => _steering;
        public VehicleTrunk Trunk => trunk;
        public DentedBody Sheets => sheets;
        public override Transform Eye => eye;
        public override Transform[] Grips => grips;

        /// <summary>Glissade de côté, en mètres par seconde.</summary>
        public float Slip => _slip;
        public bool IsSliding => Mathf.Abs(_slip) > 1.4f;
        public bool IsBraked { get; private set; }

        /// <summary>Régime du moteur, de 0 à 1.</summary>
        public float Rpm { get; private set; }

        /// <summary>« 1 » à « 6 », « R » en marche arrière, « P » à l'arrêt.</summary>
        public string GearName => _speed < -0.3f ? "R" : Mathf.Abs(_speed) < 0.3f ? "P" : gears == 1 ? "D" : _gear.ToString();
        public bool AreLightsOn => beam != null && beam.enabled;
        public bool IsOnSnow => _isOnSnow;

        /// <summary>Neige sous les roues, de 0 à 1.</summary>
        public float SnowUnder { get; private set; }
        public float OutsideTemperature => _temperature != null ? _temperature() : 0f;
        public bool IsDriven { get; private set; }

        /// <summary>Joueur à qui il est.</summary>
        public PlayerId Owner { get; private set; }

        /// <summary>Vrai pour le véhicule du joueur de cet ordinateur.</summary>
        public bool IsMine { get; private set; }

        /// <summary>Vrai si c'est cet ordinateur qui le fait bouger.</summary>
        private bool IsHere => !_hasPose;

        /// <summary>Plus grande vitesse des derniers instants : au moment du choc, elle est déjà retombée.</summary>
        public float RecentSpeed { get; private set; }

        public Transform SeatAt(int index) => index <= 0 || index > passengerSeats.Length ? Seat : passengerSeats[index - 1];
        public Transform EyeAt(int index) => index <= 0 || index > passengerEyes.Length ? eye : passengerEyes[index - 1];

        private bool CanDrive => _gateway != null && _gateway.Rides.At(Owner, 0) == null && IsAllowed(AccessRight.Drive);
        private bool CanRide => _gateway != null && _gateway.Rides.FreeSeat(Owner) != null && IsAllowed(AccessRight.Ride);
        private bool IsEmpty => _gateway == null || _gateway.Rides.At(Owner, 0) == null && _gateway.Rides.At(Owner, 1) == null;
        private bool IsAllowed(AccessRight right) => IsMine || _gateway.TryGetProfile(Owner, out IReadOnlyPlayerProfile host) && host.Access.Allows(_gateway.LocalPlayer, right);
        private bool IsAboard => _gateway != null && _gateway.Rides.SeatOf(_gateway.LocalPlayer) != null;

        /// <summary>Vrai si le joueur porte quelque chose qui se met dans un coffre.</summary>
        private bool IsLoading => _hardware != null && trunk.IsUsable && (_hardware.Hands == HandsContent.Computer || _hardware.Hands == HandsContent.Part || _hardware.Hands == HandsContent.Parcels);

        public override string ActionText => CanDrive ? floats ? "Prendre la barre" : "Conduire" : "Monter";
        public override string SecondaryText => IsLoading || IsAboard ? null : IsMine ? IsEmpty ? floats ? "Rentrer au port" : "Rentrer au garage" : null : CanDrive && CanRide ? "Monter à côté" : null;
        public override bool IsAvailable => !IsLoading && !IsAboard && (CanDrive || CanRide);
        public override void Interact(IGameGateway gateway) => gateway.Send(new BoardVehicleCommand(Owner, CanDrive ? 0 : gateway.Rides.FreeSeat(Owner) ?? 1));

        public override void InteractSecondary(IGameGateway gateway)
        {
            if (IsMine) gateway.Send(new StoreVehicleCommand());
            else gateway.Send(new BoardVehicleCommand(Owner, gateway.Rides.FreeSeat(Owner) ?? 1));
        }

        /// <summary>Derrière, on vise le coffre ou ce qu'il contient ; ailleurs, le véhicule.</summary>
        public override Interactable Resolve(Ray ray, Vector3 hit)
        {
            if (!trunk.IsUsable || IsDriven) return this;
            Interactable aimed = trunk.Aim(ray, hit);
            if (aimed is LoadedView load) load.RefreshHighlight();
            return aimed != null ? aimed : this;
        }

        /// <param name="isOnSnow">Vrai si les routes de cette région sont enneigées.</param>
        /// <param name="snowDepth">Neige tombée à cet endroit, de 0 (dégagé) à 1.</param>
        /// <param name="temperature">Température dehors, pour le tableau de bord.</param>
        /// <param name="sounds">Bruits du coffre, ou null.</param>
        public void Initialize(Func<bool> isNight, bool isOnSnow, Func<Vector3, float> snowDepth, Func<float> temperature, SoundPlayer sounds)
        {
            _temperature = temperature;
            _outside = GetComponentsInChildren<Renderer>(true);
            SetHighlightRenderers(_outside.Where(item => item != null && item.GetComponentInParent<Dashboard>() == null).ToArray()); // sans le chargement, qui va et vient
            trunk.Moved += open => sounds.PlayAt(open ? SoundId.PorteOuvre : SoundId.PorteFerme, trunk.transform.TransformPoint(0f, 1f, -Box.size.z / 2f), 1f, open ? 1.12f : 0.82f);
            trunk.Landed += (weight, place) =>
            {
                sounds.PlayAt(SoundId.Ranger, place, Mathf.Lerp(0.5f, 1f, weight / 14f), Mathf.Lerp(1.25f, 0.8f, weight / 14f));
                _heaveSpeed -= weight * 0.016f; // la caisse s'enfonce sous le poids
            };
            _isNight = isNight;
            _isOnSnow = isOnSnow;
            _snowDepth = snowDepth;
        }

        /// <param name="owner">À qui est ce véhicule.</param>
        /// <param name="gateway">Passerelle du joueur de cet ordinateur, qui peut y monter s'il y est autorisé.</param>
        /// <param name="profile">Son propriétaire. Un ami autorisé se sert aussi du coffre.</param>
        public void Belong(PlayerId owner, IGameGateway gateway, IReadOnlyPlayerProfile profile)
        {
            (Owner, _gateway) = (owner, gateway);
            IsMine = owner == gateway.LocalPlayer;
            _hardware = IsMine ? profile.Hardware : profile.Hardware.HandsOf(gateway.LocalPlayer);
            trunk.Give(_hardware, IsMine ? gateway : new HelperGateway(gateway, owner), () => IsMine || profile.Access.AllowsHelp(gateway.LocalPlayer));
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

        /// <summary>Montre ce qui est chargé.</summary>
        /// <param name="hands">Mains qui viennent de le poser, ou null.</param>
        public void ShowCargo(IReadOnlyPlayerHardware hardware, int space, Transform hands)
        {
            _loadShare = space > 0 ? Mathf.Clamp01(hardware.LoadedSpace / (float)space) : 0f;
            trunk.Show(hardware, hands);
        }

        // ---------- Au volant ----------

        /// <summary>Allume les compteurs pour le conducteur de cet ordinateur.</summary>
        public void LightDashboard(IReadOnlyPlayerProfile profile, IReadOnlyWorld world) => dashboard.Light(this, profile, world, profile.Garage.Out?.TopSpeed ?? 80f);

        public override void SetInside(bool inside)
        {
            // Une vitre teintée est belle de dehors ; de l'intérieur, il faut voir la route.
            foreach (Renderer item in _outside)
            {
                if (item == null) continue;
                Material[] materials = item.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != (inside ? glassOutside : glassInside)) continue;
                    materials[i] = inside ? glassInside : glassOutside;
                    changed = true;
                }
                if (changed) item.sharedMaterials = materials;
            }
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

        /// <summary>Le volant tourne de moins en moins vite : les mains ne le lâchent pas, les bras ne doivent donc jamais se croiser.</summary>
        private float WheelTurn(float angle) => steeringRatio < 2f ? angle : Mathf.Sign(angle) * MostWheelTurn * (1f - Mathf.Exp(-Mathf.Abs(angle) / MostWheelTurn));

        private void Awake() => _wheelRest = steeringWheel != null ? steeringWheel.localRotation : Quaternion.identity;

        private void OnDestroy()
        {
            foreach (Material copy in _copies) Destroy(copy);
        }

        // ---------- Place et mouvement ----------

        public override void SetDriven(bool driven)
        {
            if (IsDriven == driven) return;
            IsDriven = driven;
            if (driven) trunk.SetOpen(false);
            else
            {
                _speed = _slip = _turnRate = 0f;
                dashboard.Darken();
                IsBraked = false;
            }
        }

        public void PlaceAt(Vector3 position, float yaw)
        {
            StopTumbling();
            WipeMarks();
            _slip = _turnRate = _heave = _heaveSpeed = 0f;
            _speed = _lastSpeed = _pitch = _roll = _lean = _dive = 0f;
            _kick = 0f;
            _shove = Vector3.zero;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _lastPosition = position;
            Settle(1f);
        }

        /// <summary>Plus personne d'autre ne le conduit : c'est de nouveau cet ordinateur qui décide où il est.</summary>
        public void Release()
        {
            if (!_hasPose) return;
            _hasPose = false;
            transform.SetPositionAndRotation(new Vector3(_target.x, transform.position.y, _target.z), Quaternion.Euler(0f, _targetYaw, 0f));
            _lastPosition = transform.position;
            _speed = _slip = _turnRate = _kick = 0f;
        }

        /// <summary>Garé, il est poussé par un autre véhicule.</summary>
        public void Shove(Vector3 velocity, Vector3 point)
        {
            if (IsDriven || IsTumbling || velocity.sqrMagnitude < _shove.sqrMagnitude) return;
            _shove = Vector3.ClampMagnitude(velocity, 9f);
            _shove.y = 0f;
            Vector3 arm = point - transform.position;
            _kick = Mathf.Clamp(Vector3.Cross(arm, _shove).y * 0.14f, -1.4f, 1.4f);
            if (sheets != null) sheets.Dent(point, velocity, velocity.magnitude);
            ReportCrash(point, -velocity.normalized, velocity.magnitude, transform);
            _heaveSpeed -= 0.3f;
        }

        /// <summary>Glisse après avoir été poussé, jusqu'à ce que ses pneus l'arrêtent.</summary>
        private void Slide(float seconds)
        {
            if (_shove.sqrMagnitude < 0.01f || IsDriven) return;
            Quaternion rotation = transform.rotation * Quaternion.Euler(0f, _kick * Mathf.Rad2Deg * seconds, 0f);
            transform.SetPositionAndRotation(PushOut(transform.position + _shove * seconds, rotation), rotation);
            _shove = Vector3.MoveTowards(_shove, Vector3.zero, 6.5f * seconds);
            _kick = Mathf.MoveTowards(_kick, 0f, 1.6f * seconds);
        }

        /// <summary>Position reçue d'un autre joueur.</summary>
        public void Follow(VehiclePose pose)
        {
            _target = new Vector3(pose.X, pose.Y, pose.Z);
            _targetYaw = pose.Yaw;
            _targetSteering = Mathf.Clamp(pose.Steering, -MaxSteering, MaxSteering);
            StopTumbling();
            SetDriven(pose.IsDriven);
            trunk.SetOpen(pose.IsTrunkOpen);
            if (_hasPose && (transform.position - _target).sqrMagnitude < TeleportDistance * TeleportDistance) return;
            _hasPose = true;
            PlaceAt(_target, _targetYaw);
        }

        public override void Drive(IReadOnlyPlayerProfile profile, Vector2 move, bool handbrake, float seconds)
        {
            IReadOnlyVehicle data = profile.Garage.Out;
            if (data == null || IsTumbling) return;
            if (floats)
            {
                DriveBoat(data, move, handbrake, seconds);
                return;
            }
            float throttle = move.y, turn = move.x;
            float top = data.TopSpeed / 3.6f, reverse = Mathf.Min(6f, top * 0.4f), snowGrip = data.Definition.SnowGrip;
            SnowUnder = _isOnSnow ? _snowDepth(transform.position) : 0f;
            IsBraked = handbrake;
            // La neige fraîche freine et fait glisser, moins avec de bons pneus. Derrière la déneigeuse, tout redevient normal.
            top *= Mathf.Lerp(1f, 0.45f + 0.35f * snowGrip, SnowUnder);
            float grip = data.Grip * (_isOnSnow ? snowGrip * Mathf.Lerp(1f, 0.55f + 0.3f * snowGrip, SnowUnder) : 1f);
            float hold = Gravity * grip; // ce que les pneus tiennent, en mètres par seconde carrée
            float weight = 1f + 0.3f * _loadShare;

            // Moteur, boîte, freins, air et pente.
            float before = _speed;
            _shift = Mathf.Max(0f, _shift - seconds);
            if (handbrake) _speed = Mathf.MoveTowards(_speed, 0f, 0.72f * hold * seconds);
            else if (throttle * _speed < -0.05f) _speed = Mathf.MoveTowards(_speed, 0f, 1.02f * hold / Mathf.Sqrt(weight) * seconds);
            else if (Mathf.Abs(throttle) > 0.01f)
            {
                float limit = throttle > 0f ? top : reverse, room = 1f - Mathf.Clamp01(Mathf.Abs(_speed) / limit);
                float pull = data.Acceleration / weight * (0.12f + 1.15f * Mathf.Sqrt(room)) * (_shift > 0f ? 0.25f : 1f);
                _speed = Mathf.Clamp(_speed + throttle * Mathf.Min(pull, hold) * seconds, -reverse, Mathf.Max(top, _speed - 2f * seconds));
            }
            else _speed = Mathf.MoveTowards(_speed, 0f, (0.7f + 0.045f * Mathf.Abs(_speed) + 0.0016f * _speed * _speed) * seconds); // roue libre et frein moteur
            float slope = Mathf.Sin(_pitch * Mathf.Deg2Rad) * Gravity * 0.55f;
            if (!handbrake && Mathf.Abs(slope) > 0.35f && (Mathf.Abs(throttle) > 0.01f || Mathf.Abs(_speed) > 0.4f)) _speed = Mathf.Clamp(_speed + slope * seconds, -reverse * 1.2f, top * 1.12f);
            Shift(top);

            // Plus on va vite, moins les roues tournent ; assez pour prendre un carrefour sans ralentir jusqu'à l'arrêt. Relâchées ou inversées, elles reviennent plus vite : on se redresse sans effort.
            float pace = Mathf.Abs(_speed), swift = Mathf.Clamp01(pace / 30f), angle = Mathf.Lerp(MaxSteering, 13f, Mathf.Pow(swift, 0.85f));
            bool isReturning = turn * _steering <= 0f && Mathf.Abs(_steering) > 0.1f;
            _steering = Mathf.MoveTowards(_steering, turn * angle, Mathf.Lerp(300f, 150f, swift) * (isReturning ? 1.8f : 1f) * seconds);
            float wheelBase = Mathf.Abs(wheels[0].localPosition.z - wheels[wheels.Length - 1].localPosition.z);

            // Le lacet suit les roues avant avec l'inertie de la caisse, jusqu'à la limite des pneus. Frein à main serré, l'arrière décroche.
            // Les virages pardonnent : les pneus tiennent mieux que dans la réalité, et la voiture lève le pied toute seule si l'on arrive trop vite.
            // Lever le pied ou freiner charge l'avant : la voiture plonge vers la corde. Accélérer à fond l'élargit un peu.
            float bite = throttle * _speed < -0.05f ? 1.14f : throttle < 0.1f ? 1.08f : 1f;
            float assist = handbrake ? 1.9f : Mathf.Lerp(2.35f, 1.45f, SnowUnder) * bite, most = assist * hold / Mathf.Max(1f, pace);
            float asked = _speed * Mathf.Tan(_steering * Mathf.Deg2Rad) / wheelBase * (handbrake ? 1.6f : 1f), wantedTurn = Mathf.Clamp(asked, -most, most);
            float excess = Mathf.Clamp01(Mathf.Abs(asked) / Mathf.Max(0.01f, most) - 1f);
            _strain = excess;
            if (!handbrake && pace > 6f) _speed = Mathf.MoveTowards(_speed, 0f, excess * 4f * Mathf.Min(1f, grip) * seconds);
            _turnRate = Mathf.Lerp(_turnRate, wantedTurn, 1f - Mathf.Exp(-(18f / weight) * seconds));
            _kick = Mathf.MoveTowards(_kick, 0f, (1.5f + Mathf.Abs(_kick) * 3f) * seconds); // la caisse pivote après un choc
            float turned = (_turnRate + _kick) * Mathf.Rad2Deg * seconds;

            // L'élan garde son cap : ce que les pneus ne reprennent pas devient une glissade.
            float yaw = _turnRate * seconds, ahead = _speed * Mathf.Cos(yaw) - _slip * Mathf.Sin(yaw);
            _slip = _speed * -Mathf.Sin(yaw) + _slip * Mathf.Cos(yaw);
            _slip = Mathf.MoveTowards(_slip, 0f, hold * (handbrake ? 0.42f : assist) * seconds);
            if (Mathf.Abs(_slip) > 0.6f) _speed = ahead - Mathf.Sign(ahead) * Mathf.Min(Mathf.Abs(ahead), Mathf.Abs(_slip) * 0.35f * seconds);
            Pull = new Vector2(_speed * _turnRate, (_speed - before) / Mathf.Max(0.001f, seconds));

            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(_speed) * seconds / MaxStep));
            float wanted = _speed * seconds / steps, aside = _slip * seconds / steps, lost = 0f;
            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            _struck = 0f;
            for (int i = 0; i < steps; i++)
            {
                rotation *= Quaternion.Euler(0f, turned / steps, 0f);
                Vector3 forward = rotation * Vector3.forward, start = position;
                position = PushOut(position + forward * wanted + rotation * Vector3.right * aside, rotation);
                lost += Mathf.Abs(wanted) - Mathf.Abs(Vector3.Dot(position - start, forward));
            }
            transform.SetPositionAndRotation(position, rotation);
            if (_struck > 0f)
            {
                if (_wildHit is (Vector3 flight, Vector3 push, Vector3 at))
                {
                    _wildHit = null;
                    Tumble(flight, push, at);
                    Bump(push.magnitude);
                    return;
                }
                _speed *= 1f - _struck; // ce qui a cédé a pris une part de l'élan
                Bump(Mathf.Max(3f, pace * (0.35f + _struck)));
            }
            if (lost <= 0.002f) return;
            float fast = Mathf.Abs(_speed), after = Mathf.Max(0f, fast - lost / seconds), strength = fast - after;
            float way = Mathf.Sign(_speed);
            _speed = way * after;
            _slip *= 0.5f;
            if (strength <= 2.5f) return;
            Crash(strength, way);
        }

        /// <summary>Choc contre ce qui ne cède pas : la tôle s'enfonce, la voiture rebondit et pivote du côté touché.</summary>
        private void Crash(float strength, float way)
        {
            float side = transform.InverseTransformPoint(HitPoint).x / (Box.size.x / 2f), facing = Mathf.Abs(Vector3.Dot(HitNormal, transform.forward));
            ReportCrash(HitPoint, HitNormal, strength, transform);
            if (IsWild(strength * facing))
            {
                if (sheets != null) sheets.Dent(HitPoint, HitNormal, strength * 1.3f);
                Vector3 along = Vector3.ProjectOnPlane(transform.forward * (way * strength), HitNormal) + transform.forward * _speed;
                Tumble(along * 0.7f + HitNormal * (strength * 0.24f), HitNormal * strength, HitPoint);
                Bump(strength);
                return;
            }
            if (Mathf.Abs(_speed) < 1.5f) _speed = -way * Mathf.Min(1.8f, strength * 0.15f * facing);
            _kick += Mathf.Clamp(side * way * strength * 0.07f, -1.3f, 1.3f);
            _heaveSpeed -= Mathf.Min(0.6f, strength * 0.035f);
            if (sheets != null && strength > 4f) sheets.Dent(HitPoint, HitNormal, strength);
            Bump(strength);
        }

        private (Vector3 Velocity, Vector3 Push, Vector3 Point)? _wildHit;

        /// <summary>Clôtures, barrières et lampadaires cèdent ; les voitures des habitants sont projetées.</summary>
        protected override bool Strikes(Collider other, Vector3 point)
        {
            Vector3 velocity = transform.forward * _speed + transform.right * _slip;
            float speed = velocity.magnitude;
            Breakable decor = other.GetComponentInParent<Breakable>();
            if (decor != null)
            {
                if (decor.IsBroken) return true;
                if (decor.Resists(speed)) return false;
                decor.Break(velocity, point);
                _struck = Mathf.Max(_struck, decor.Cost);
                if (sheets != null && decor.Cost > 0.2f && speed > 5f) sheets.Dent(point, -velocity, speed * 0.6f);
                return true;
            }
            TrafficCar car = other.GetComponentInParent<TrafficCar>();
            if (car == null) return false;
            if (car.IsFlying) return true;
            Vector3 closing = velocity - car.transform.forward * car.Speed;
            float strength = closing.magnitude;
            if (strength < 3f || Vector3.Dot(closing, other.bounds.center - transform.position) <= 0f) return false;
            float weight = Mathf.Clamp(Box.size.x * Box.size.y * Box.size.z / 8.4f, 0.3f, 1.9f); // un camion pousse plus qu'un quad
            car.Knock(car.transform.forward * car.Speed * 0.5f + closing * (0.62f * Mathf.Sqrt(weight)), point, strength);
            _struck = Mathf.Max(_struck, Mathf.Clamp(0.55f / weight, 0.25f, 0.85f));
            _kick += Mathf.Clamp(transform.InverseTransformPoint(point).x / (Box.size.x / 2f) * strength * 0.05f, -1f, 1f);
            if (sheets != null) sheets.Dent(point, -closing, strength * 0.8f);
            ReportCrash(point, -closing.normalized, strength, transform);
            if (IsWild(strength * 0.6f / weight)) _wildHit = (velocity * 0.45f - closing * 0.12f, -closing * (0.55f / weight), point);
            return true;
        }

        /// <summary>Poussée ressentie, en mètres par seconde carrée : de côté, puis vers l'avant.</summary>
        public Vector2 Pull { get; private set; }

        /// <summary>Boîte automatique : le régime monte dans chaque rapport, retombe au suivant, et la poussée s'interrompt un instant.</summary>
        private void Shift(float top)
        {
            float share = Mathf.Clamp01(Mathf.Abs(_speed) / Mathf.Max(1f, top));
            if (gears == 1 || _speed < 0f)
            {
                Rpm = Mathf.Lerp(0.13f, 0.88f, _speed < 0f ? Mathf.Abs(_speed) / 6f : share);
                _gear = 1;
                return;
            }
            float Limit(int gear) => gear <= 0 ? 0f : Mathf.Pow(gear / (float)gears, 1.25f);
            int wanted = _gear;
            while (wanted < gears && share > Limit(wanted) * 0.97f) wanted++;
            while (wanted > 1 && share < Limit(wanted - 1) * 0.8f) wanted--;
            if (wanted != _gear)
            {
                if (wanted > _gear) _shift = 0.2f;
                _gear = wanted;
            }
            Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(0.13f, 0.86f, share / Limit(_gear)), 0.3f);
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
            bool isWild = IsHere && TumbleOn(Mathf.Min(Time.deltaTime, 0.05f));
            if (IsHere && !isWild) Slide(Mathf.Min(Time.deltaTime, 0.05f));
            RecentSpeed = Mathf.Max(Mathf.Abs(_speed), Mathf.MoveTowards(RecentSpeed, 0f, 25f * Time.deltaTime));
            _lastPosition = transform.position;
            if (!isWild) Settle(blend);

            _spin = Mathf.Repeat(_spin + _speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg, 360f);
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(0f, wheel.localPosition.z > 0f && tracks.Length == 0 ? _steering : 0f, 0f) * Quaternion.Euler(_spin, 0f, 0f);
            foreach (TrackView track in tracks) track.Turn(_speed * Time.deltaTime);
            if (steeringWheel != null) steeringWheel.localRotation = _wheelRest * Quaternion.AngleAxis(-WheelTurn(_steering * steeringRatio), Vector3.forward);
            Sound();
            if (beam != null) beam.enabled = IsDriven && _isNight != null && _isNight();
        }

        /// <summary>Pose les quatre roues sur le sol et incline la carrosserie.</summary>
        private void Settle(float blend)
        {
            if (floats)
            {
                Float(blend);
                return;
            }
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
            float seconds = Mathf.Min(Time.deltaTime, 0.05f), pull = Time.deltaTime > 0f ? Mathf.Clamp((_speed - _lastSpeed) / Time.deltaTime, -10f, 10f) : 0f;
            _lastSpeed = _speed;
            _dive = Mathf.Lerp(_dive, -pull * 0.25f - _loadShare * 0.7f, blend * 0.5f);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp((IsHere ? Pull.x : _speed * _steering * 0.045f) * softness, -5.5f, 5.5f), blend * 0.6f);
            body.parent.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
            body.localRotation = Quaternion.Euler(_dive, 0f, _lean);
            // Ressorts et amortisseurs : la caisse s'enfonce, remonte, et se pose un peu plus bas quand elle est chargée.
            _heaveSpeed += ((-0.022f * _loadShare - _heave) * 120f - _heaveSpeed * 9f) * seconds;
            _heave = Mathf.Clamp(_heave + _heaveSpeed * seconds, -0.07f, 0.05f);
            body.localPosition = Vector3.up * _heave;
        }

        /// <summary>Hauteur du sol sous une roue. Le rayon part de l'intérieur du véhicule : il ne se touche pas lui-même.</summary>
        private static float GroundAt(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 0.55f, Vector3.down, out RaycastHit hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : point.y;

        private void Sound()
        {
            Screech(Time.deltaTime);
            _engineLevel = Mathf.MoveTowards(_engineLevel, IsDriven ? 1f : 0f, Time.deltaTime * 2.2f);
            float effort = IsHere ? Rpm : Mathf.Clamp01(Mathf.Abs(_speed) / 20f);
            engine.volume = _engineLevel * Mathf.Lerp(0.22f, 0.5f, effort) * LocalPreferences.MachinesLevel;
            engine.pitch = enginePitch * Mathf.Lerp(0.6f, 0.75f + effort * 0.95f, _engineLevel);
            if (_engineLevel > 0f && !engine.isPlaying) engine.Play();
            else if (_engineLevel <= 0f && engine.isPlaying) engine.Stop();
        }
    }
}
