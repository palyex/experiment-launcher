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

        private TownLife _town;
        private RoutePoint[] _junctions, _crossings;
        private float _tilt;
        private float _spin, _clear, _look, _blocked, _dive, _lean;

        public float HalfLength => halfLength;
        public TrafficRoute Route { get; private set; }
        public float Distance { get; private set; }
        public float Speed { get; private set; }

        /// <summary>Ce qui la retient depuis un moment est un joueur.</summary>
        public bool IsAnnoyed => _blocked > HonkSeconds;

        public void Initialize(TownLife town) => _town = town;

        public void Begin(TrafficRoute route, float distance)
        {
            Route = route;
            _junctions = _town.Plan.Junctions.SelectMany((zone, i) => route.Through(i, zone)).ToArray();
            _crossings = _town.Plan.Crossings.SelectMany((zone, i) => route.Through(i, zone)).ToArray();
            Distance = distance;
            Speed = route.Limit(distance);
            IsAway = false;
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
