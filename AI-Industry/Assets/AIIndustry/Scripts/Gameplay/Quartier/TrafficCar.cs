using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Voiture d'un habitant. Elle suit son trajet, ralentit dans les virages, laisse passer les piétons, attend son tour au
    /// carrefour et s'arrête derrière ce qui la gêne. L'avant est vers +Z, l'origine au sol, entre les roues.
    /// </summary>
    public sealed class TrafficCar : MonoBehaviour
    {
        private const float Gap = 1.4f, Speeding = 2.2f, Braking = 3.2f, HardBraking = 9f, HonkSeconds = 3.5f, LookSeconds = 0.1f;

        [SerializeField, Min(1f)] private float halfLength = 2.05f;
        [SerializeField] private Transform body;
        [SerializeField] private Transform[] wheels = System.Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.325f;
        [SerializeField] private Light beam;
        [SerializeField] private AudioSource engine;
        [Tooltip("Tôles qui s'enfoncent quand on lui rentre dedans.")]
        [SerializeField] private DentedBody sheets;

        [Tooltip("Faux si quelqu'un est assis dehors, sur un quad : il ne prend jamais feu.")]
        [SerializeField] private bool canBurn = true;

        private const float KnockedSeconds = 3f, LongestKnock = 9f, ReturnSeconds = 2f;

        private Rigidbody _solid;
        private Vector3 _knockedPlace;
        private Quaternion _knockedTurn;
        private float _knocked = -1f, _return = -1f;
        private TownLife _town;
        private RoutePoint[] _junctions, _crossings;
        private float _tilt;
        private float _spin, _clear, _look, _blocked, _dive, _lean;

        public float HalfLength => halfLength;
        public bool CanBurn => canBurn;

        /// <summary>Le moteur, là où les flammes sortent, dans son repère.</summary>
        public Vector3 Bonnet => new Vector3(0f, 0.92f, halfLength - 0.7f);
        public TrafficRoute Route { get; private set; }
        public float Distance { get; private set; }
        public float Speed { get; private set; }

        /// <summary>Ce qui la retient depuis un moment est un joueur.</summary>
        public bool IsAnnoyed => _blocked > HonkSeconds;

        /// <summary>Percutée, elle glisse ou roule sur elle-même ; ensuite son conducteur la remet sur la route.</summary>
        public bool IsKnocked => _knocked >= 0f;

        /// <summary>Elle vient d'être percutée : le véhicule qui l'a touchée ne bute plus dessus.</summary>
        public bool IsFlying => _knocked >= 0f && _knocked < 0.45f;
        public DentedBody Sheets => sheets;

        /// <summary>Accidentée : elle reste sur place jusqu'à la fin de l'intervention des pompiers.</summary>
        public bool IsWrecked { get; private set; }

        /// <summary>Accidentée, elle a touché quelque chose.</summary>
        public bool HasHit { get; private set; }

        public void Initialize(TownLife town)
        {
            _town = town;
            _solid = GetComponent<Rigidbody>();
            // Percutée, elle repose sur cette boîte : si celle-ci s'arrêtait au bas de caisse, les roues entreraient dans la route.
            foreach (BoxCollider box in GetComponents<BoxCollider>())
            {
                float top = box.center.y + box.size.y / 2f;
                (box.center, box.size) = (new Vector3(box.center.x, top / 2f, box.center.z), new Vector3(box.size.x, top, box.size.z));
            }
        }

        /// <param name="velocity">Vitesse que lui donne le choc.</param>
        /// <param name="point">Point du choc.</param>
        public void Knock(Vector3 velocity, Vector3 point, float strength)
        {
            if (IsAway || _solid == null) return;
            if (sheets != null) sheets.Dent(point, velocity, strength);
            Loosen();
            _solid.linearVelocity = velocity + Vector3.up * Mathf.Min(2.4f, strength * 0.12f);
            Vector3 arm = point - transform.TransformPoint(_solid.centerOfMass);
            _solid.angularVelocity = Vector3.ClampMagnitude(new Vector3(0f, Vector3.Cross(arm, velocity).y * 0.36f, 0f) + Vector3.Cross(Vector3.up, velocity) * Mathf.Lerp(0.05f, 0.16f, Mathf.InverseLerp(9f, 22f, strength)), 6f);
            _solid.angularDamping = Mathf.Lerp(1.4f, 0.5f, Mathf.InverseLerp(9f, 22f, strength)); // un gros choc la fait partir en tonneau
        }

        /// <summary>Le moteur physique prend la voiture en main.</summary>
        private void Loosen()
        {
            _knocked = 0f;
            _return = -1f;
            Speed = 0f;
            _solid.isKinematic = false;
            _solid.useGravity = true;
            _solid.mass = 1200f;
            _solid.linearDamping = 0.5f;
            _solid.angularDamping = 1.4f;
            _solid.centerOfMass = new Vector3(0f, 0.42f, 0f);
        }

        /// <summary>Son conducteur perd le contrôle : elle quitte son trajet et glisse. Elle ne repart qu'après <see cref="Release"/>.</summary>
        /// <param name="turn">Vitesse à laquelle elle pivote, en radians par seconde.</param>
        internal void LoseControl(Vector3 velocity, float turn)
        {
            if (IsAway || _solid == null) return;
            Loosen();
            _solid.linearDamping = 0.1f;
            _solid.linearVelocity = velocity;
            _solid.angularVelocity = new Vector3(0f, turn, 0f);
            body.localRotation = Quaternion.identity;
            (IsWrecked, HasHit) = (true, false);
        }

        /// <summary>Elle glisse à cette vitesse, sans que ses pneus la retiennent.</summary>
        internal void Slide(Vector3 velocity) => _solid.linearVelocity = new Vector3(velocity.x, _solid.linearVelocity.y, velocity.z);

        /// <summary>La route est dégagée : elle reprend son trajet.</summary>
        internal void Release() => IsWrecked = false;

        /// <summary>Elle quitte la rue sans qu'on la voie et repartira de l'entrée, réparée.</summary>
        internal void Retire()
        {
            IsWrecked = false;
            _knocked = _return = -1f;
            _solid.isKinematic = true;
            _solid.useGravity = false;
            Distance = Route.Length;
            GoAway();
        }

        /// <summary>Elle retombe ou finit dans un mur : la tôle s'enfonce encore.</summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (_knocked < 0.05f || _return >= 0f || collision.contactCount == 0) return;
            ContactPoint contact = collision.GetContact(0);
            float strength = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
            if (IsWrecked && !HasHit && contact.normal.y < 0.5f)
            {
                HasHit = true;
                strength = Mathf.Max(strength, 13.5f); // le premier choc d'un accident se voit et s'entend toujours
            }
            if (strength < 4f) return;
            if (sheets != null) sheets.Dent(contact.point, contact.normal, strength);
            VehicleView.ReportCrash(contact.point, contact.normal, strength * 0.7f, transform);
        }

        /// <summary>Le choc, puis le retour en douceur sur la route.</summary>
        private void Recover(float seconds)
        {
            if (_return < 0f)
            {
                _knocked += seconds;
                foreach (Transform wheel in wheels) wheel.localRotation *= Quaternion.Euler(Vector3.Dot(_solid.linearVelocity, transform.forward) * seconds / wheelRadius * Mathf.Rad2Deg, 0f, 0f);
                if (IsWrecked)
                {
                    beam.enabled = _town.IsNight && !HasHit;
                    engine.mute = HasHit;
                    return;
                }
                bool isLost = transform.position.y < Route.Height(Distance) - 4f;
                if (!isLost && (_knocked < KnockedSeconds || _knocked < LongestKnock && _solid.linearVelocity.sqrMagnitude > 0.05f)) return;
                if (!_town.IsClear(Route.At(Distance), HalfLength + 1.4f, this)) return; // quelqu'un est à sa place : elle attend
                _solid.isKinematic = true;
                _solid.useGravity = false;
                _return = 0f;
                (_knockedPlace, _knockedTurn) = (transform.position, transform.rotation);
            }
            _return += seconds / ReturnSeconds;
            Place();
            if (_return >= 1f)
            {
                _knocked = _return = -1f;
                _look = 0f;
                engine.mute = false;
                return;
            }
            float share = Mathf.SmoothStep(0f, 1f, _return);
            transform.SetPositionAndRotation(Vector3.Lerp(_knockedPlace, transform.position, share), Quaternion.Slerp(_knockedTurn, transform.rotation, share));
        }

        public void Begin(TrafficRoute route, float distance)
        {
            Route = route;
            _junctions = _town.Plan.Junctions.SelectMany((zone, i) => route.Through(i, zone)).ToArray();
            _crossings = _town.Plan.Crossings.SelectMany((zone, i) => route.Through(i, zone)).ToArray();
            Distance = distance;
            Speed = route.Limit(distance);
            IsAway = false;
            _knocked = _return = -1f;
            IsWrecked = false;
            if (sheets != null) sheets.Repair(); // au fond du tunnel, c'est une autre voiture qui repart
            engine.mute = false;
            _clear = float.MaxValue;
            _look = _blocked = _dive = _lean = 0f;
            Place();
        }

        /// <summary>Vrai si on peut traverser devant elle : elle est loin, déjà passée ou arrêtée avant le passage.</summary>
        public bool LetsCross(int crossing)
        {
            foreach (RoutePoint point in _crossings)
            {
                if (point.Id != crossing || Distance - HalfLength > point.To + 0.4f) continue;
                float left = point.From - Distance - HalfLength;
                if (left > Speed * Speed / (2f * Braking) + 5f || left > 0.2f && Speed < 0.25f) continue;
                return false;
            }
            return true;
        }

        /// <summary>Attend dans le tunnel que la route rouvre : on ne la voit ni ne l'entend.</summary>
        public bool IsAway { get; private set; }

        public void GoAway()
        {
            IsAway = true;
            Speed = 0f;
            foreach (RoutePoint point in _junctions) _town.Leave(point.Id, this);
            transform.position += Vector3.down * 40f;
            engine.mute = true;
        }

        public void Drive(float seconds)
        {
            if (IsAway) return;
            if (IsKnocked)
            {
                Recover(seconds);
                return;
            }
            _look -= seconds;
            if (_look <= 0f)
            {
                _look = LookSeconds;
                _clear = _town.ClearAhead(this, 4f + Speed * Speed / (2f * Braking) + 8f, out bool isPlayer);
                _blocked = isPlayer && Speed < 0.3f && _clear < Gap + 1.5f ? _blocked + LookSeconds : 0f;
            }
            float stop = _clear - Gap;
            foreach (RoutePoint point in _junctions)
            {
                float left = point.From - Distance - HalfLength;
                if (Distance - HalfLength > point.To) _town.Leave(point.Id, this);
                else if (left < Speed * Speed / (2f * Braking) + 3f && !_town.TryEnter(point.Id, this) && left > -0.5f) stop = Mathf.Min(stop, left);
            }
            foreach (RoutePoint point in _crossings)
            {
                float left = point.From - Distance - HalfLength - 0.7f;
                if (left > -0.6f && left >= Speed * Speed / (2f * HardBraking * 0.7f) - 0.6f && _town.IsWanted(point.Id)) stop = Mathf.Min(stop, left);
            }

            float wanted = Mathf.Min(Route.Limit(Distance) * _town.Pace, Mathf.Sqrt(2f * Braking * Mathf.Max(0f, stop - 0.05f))), before = Speed;
            Speed = wanted > Speed ? Mathf.Min(wanted, Speed + Speeding * seconds) : Mathf.Max(wanted, Speed - HardBraking * seconds);
            float moved = Mathf.Min(Speed * seconds, Mathf.Max(0f, stop + Gap * 0.6f));
            Distance += moved;
            _clear -= moved;
            Place();

            float blend = 1f - Mathf.Exp(-6f * seconds), curve = Route.Curvature(Distance);
            if (seconds > 0f) _dive = Mathf.Lerp(_dive, Mathf.Clamp((before - Speed) / seconds, -5f, 7f) * 0.3f, blend);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(Speed * Speed * curve * 0.9f, -3f, 3f), blend);
            body.localRotation = Quaternion.Euler(_dive, 0f, _lean);
            _spin = Mathf.Repeat(_spin + moved / wheelRadius * Mathf.Rad2Deg, 360f);
            float steering = Mathf.Atan(2.5f * curve) * Mathf.Rad2Deg;
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(0f, wheel.localPosition.z > 0f ? steering : 0f, 0f) * Quaternion.Euler(_spin, 0f, 0f);
            engine.pitch = 0.62f + Speed * 0.045f;
            beam.enabled = _town.IsNight;
        }

        private void Place()
        {
            const float axle = 1.3f;
            Vector2 at = Route.At(Distance), forward = Route.Direction(Distance);
            // Dans la pente de la montagne, elle se penche avec la route.
            _tilt = (Route.Height(Mathf.Min(Route.Length, Distance + axle)) - Route.Height(Mathf.Max(0f, Distance - axle))) / (2f * axle);
            transform.SetPositionAndRotation(new Vector3(at.x, Route.Height(Distance), at.y), Quaternion.LookRotation(new Vector3(forward.x, _tilt, forward.y)));
        }
    }
}
