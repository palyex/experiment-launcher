using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Camion de pompiers. Il suit un trajet de la rue, sirène en marche, et double par la gauche les voitures arrêtées.
    /// L'avant est vers +Z, l'origine au sol.
    /// </summary>
    public sealed class FireEngine : MonoBehaviour
    {
        public const float HalfLength = 2.9f;
        private const float Hurry = 1.35f, Braking = 3.4f, Pulling = 2.6f, Passing = 3f, StuckSeconds = 10f;

        [SerializeField] private Transform body;
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.38f;
        [Tooltip("Éclats bleus : la moitié clignote pendant que l'autre est éteinte.")]
        [SerializeField] private GameObject[] flashes = Array.Empty<GameObject>();
        [SerializeField] private Light beam;
        [SerializeField] private LoopFader siren;
        [SerializeField] private LoopFader engine;
        [Tooltip("Portes des deux pompiers, puis prise du tuyau.")]
        [SerializeField] private Transform[] doors = Array.Empty<Transform>();
        [SerializeField] private Transform outlet;

        private TownLife _town;
        private float _speed, _side, _spin, _stuck, _dive;
        private bool _isPassing;

        public bool IsOut { get; private set; }
        public bool HasArrived { get; private set; }
        public TrafficRoute Route { get; private set; }
        public float Distance { get; private set; }
        public Transform Outlet => outlet;
        internal Vector3 Door(int index) => doors[index].position;

        internal void Initialize(TownLife town)
        {
            _town = town;
            Hide();
        }

        /// <param name="stop">Là où il s'arrête, en mètres depuis le début du trajet.</param>
        internal void Leave(TrafficRoute route, float from, float stop)
        {
            gameObject.SetActive(true);
            (IsOut, HasArrived, Route, Distance) = (true, false, route, from);
            _stop = stop;
            _speed = route.Limit(from);
            _side = _stuck = _dive = 0f;
            siren.SetActive(true);
            engine.SetActive(true);
            Place(0f);
        }

        /// <summary>Intervention terminée : il repart sans sirène jusqu'au bout du trajet.</summary>
        internal void GoHome()
        {
            _stop = float.MaxValue;
            HasArrived = false;
            engine.SetActive(true);
        }

        internal void Hide()
        {
            IsOut = HasArrived = false;
            siren.SetActive(false);
            engine.SetActive(false);
            gameObject.SetActive(false);
        }

        private float _stop;
        private bool IsHurrying => _stop < float.MaxValue;

        internal void Drive(float seconds)
        {
            if (!IsOut) return;
            Flash();
            beam.enabled = _town.IsNight;
            if (HasArrived) return;
            float nose = Distance + HalfLength, own = _town.ClearBeside(Route, nose, 0f, 1.05f, 30f, this), left = _town.ClearBeside(Route, nose - 1f, -Passing, 1.05f, 34f, this);
            // On double quand la voie est prise et que celle d'en face est libre, puis on se rabat après la dernière voiture.
            if (!_isPassing) _isPassing = IsHurrying && own < 15f && left > own + 7f;
            else if (_town.ClearBeside(Route, Distance - HalfLength - 0.6f, 0f, 1.05f, 22f, this) > 21f || left < 5f && own > left) _isPassing = false;
            float free = _isPassing ? left - 1f : own;
            if (Mathf.Abs(_side) > 0.5f && !_isPassing) free = Mathf.Min(free, Mathf.Max(left, 3f));

            float room = Mathf.Min(free - 1.7f, _stop - Distance);
            float wanted = Mathf.Min(Route.Limit(Distance) * (IsHurrying ? Hurry : 1f) * Mathf.Lerp(_town.Pace, 1f, 0.5f), Mathf.Sqrt(2f * Braking * Mathf.Max(0f, room))), before = _speed;
            if (_isPassing) wanted = Mathf.Min(wanted, 6f);
            // Coincé trop longtemps, il se faufile au pas plutôt que de laisser brûler.
            _stuck = _speed < 0.3f ? _stuck + seconds : Mathf.Max(0f, _stuck - seconds * 0.25f);
            if (_stuck > StuckSeconds) wanted = Mathf.Min(3f, Mathf.Sqrt(2f * Braking * Mathf.Max(0f, _stop - Distance)));
            _speed = wanted > _speed ? Mathf.Min(wanted, _speed + Pulling * seconds) : Mathf.Max(wanted, _speed - 8f * seconds);
            float moved = _speed * seconds;
            Distance += moved;
            _side = Mathf.MoveTowards(_side, _isPassing ? -Passing : 0f, Mathf.Min(2.4f, 0.5f * _speed) * seconds);
            if (seconds > 0f) _dive = Mathf.Lerp(_dive, Mathf.Clamp((before - _speed) / seconds, -4f, 6f) * 0.35f, 1f - Mathf.Exp(-5f * seconds));
            Place(moved);
            engine.Level = Mathf.Lerp(0.55f, 1f, _speed / 9f);

            if (Distance >= Route.Length - 0.6f) Hide();
            else if (IsHurrying && (_stop - Distance < 0.4f || _speed < 0.25f && _stop - Distance < 9f))
            {
                HasArrived = true;
                _speed = 0f;
                body.localRotation = Quaternion.identity;
                siren.SetActive(false);
                engine.Level = 0.45f; // la pompe tourne
            }
        }

        private void Place(float moved)
        {
            const float axle = 1.5f;
            Vector2 at = Route.At(Distance), way = Route.Direction(Distance);
            float tilt = (Route.Height(Mathf.Min(Route.Length, Distance + axle)) - Route.Height(Mathf.Max(0f, Distance - axle))) / (2f * axle);
            Vector3 right = new Vector3(way.y, 0f, -way.x);
            float drift = _isPassing == _side > -Passing + 0.05f && Mathf.Abs(_side) > 0.05f && Mathf.Abs(_side + Passing) > 0.05f ? (_isPassing ? -7f : 7f) : 0f;
            Quaternion facing = Quaternion.LookRotation(new Vector3(way.x, tilt, way.y)) * Quaternion.Euler(0f, drift, 0f);
            transform.SetPositionAndRotation(new Vector3(at.x, Route.Height(Distance), at.y) + right * _side, moved > 0f ? Quaternion.Slerp(transform.rotation, facing, Mathf.Clamp01(moved * 0.9f)) : _speed > 0.1f && Distance < 1f ? facing : transform.rotation);
            body.localRotation = Quaternion.Euler(_dive, 0f, 0f);
            _spin = Mathf.Repeat(_spin + moved / wheelRadius * Mathf.Rad2Deg, 360f);
            float steering = Mathf.Atan(3.1f * Route.Curvature(Distance)) * Mathf.Rad2Deg;
            foreach (Transform wheel in wheels) wheel.localRotation = Quaternion.Euler(0f, wheel.localPosition.z > 0f ? steering : 0f, 0f) * Quaternion.Euler(_spin, 0f, 0f);
        }

        /// <summary>Double éclat d'un côté, puis de l'autre.</summary>
        private void Flash()
        {
            float beat = Time.time * 1.9f % 1f;
            bool isFirst = beat < 0.5f;
            float part = beat * 2f % 1f;
            bool isLit = part < 0.18f || part > 0.32f && part < 0.5f;
            for (int i = 0; i < flashes.Length; i++)
            {
                bool shown = isLit && i % 2 == 0 == isFirst;
                if (flashes[i].activeSelf != shown) flashes[i].SetActive(shown);
            }
        }
    }
}
