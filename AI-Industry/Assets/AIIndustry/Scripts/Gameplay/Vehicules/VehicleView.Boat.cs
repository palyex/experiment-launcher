using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce qui change quand le véhicule est un bateau : il suit les vagues, glisse dans ses virages et s'échoue sur les plages.</summary>
    public sealed partial class VehicleView
    {
        private const float KeelGrip = 0.9f, LandingReach = 3.4f, Aground = 0.45f;

        [Header("Bateau")]
        [SerializeField] private bool floats;
        [Tooltip("Écume derrière le bateau.")]
        [SerializeField] private ParticleSystem wake;
        [Tooltip("Embruns de chaque côté de l'étrave.")]
        [SerializeField] private ParticleSystem spray;
        [Tooltip("Degrés dont l'avant se lève à pleine vitesse.")]
        [SerializeField, Range(0f, 9f)] private float planing = 3f;

        private float _planed, _depth = 5f, _depthCheck;

        public bool IsBoat => floats;

        private void DriveBoat(IReadOnlyVehicle data, Vector2 move, bool isStopping, float seconds)
        {
            float top = data.TopSpeed / 3.6f, reverse = Mathf.Min(3f, top * 0.3f), weight = 1f + 0.35f * _loadShare, before = _speed;
            IsBraked = isStopping;
            float throttle = isStopping ? 0f : move.y, share = Mathf.Clamp01(Mathf.Abs(_speed) / top);
            if (Mathf.Abs(throttle) > 0.01f)
            {
                float room = 1f - Mathf.Clamp01(Mathf.Abs(_speed) / (throttle > 0f ? top : reverse));
                float pull = data.Acceleration / weight * (0.2f + Mathf.Sqrt(room)) * (throttle * _speed < 0f ? 1.6f : 1f);
                _speed = Mathf.Clamp(_speed + throttle * pull * seconds, -reverse, Mathf.Max(top, _speed - 2f * seconds));
            }
            // Pas de freins sur l'eau : elle ralentit seule, plus vite quand on inverse les gaz.
            else _speed = Mathf.MoveTowards(_speed, 0f, (0.35f + (isStopping ? 2.6f : 0.55f) * share * 3f) * seconds);
            Rpm = Mathf.Lerp(Rpm, Mathf.Clamp01(0.12f + Mathf.Abs(throttle) * 0.45f + share * 0.36f), 1f - Mathf.Exp(-4f * seconds));

            // Le gouvernail ne mord qu'avec de l'eau qui passe : l'hélice en envoie même à l'arrêt.
            _steering = Mathf.MoveTowards(_steering, move.x * MaxSteering, 85f * seconds);
            float bite = Mathf.Clamp01(Mathf.Abs(_speed) / 5f + Mathf.Abs(throttle) * 0.4f), agile = Mathf.Lerp(0.95f, 0.5f, share) * data.Grip / Mathf.Sqrt(weight);
            float wanted = _steering / MaxSteering * bite * agile * (_speed < -0.2f ? -1f : 1f);
            _turnRate = Mathf.Lerp(_turnRate, wanted, 1f - Mathf.Exp(-2.6f * seconds));
            _kick = Mathf.MoveTowards(_kick, 0f, (0.8f + Mathf.Abs(_kick) * 2f) * seconds);
            float turned = _turnRate + _kick, yaw = _turnRate * seconds;
            float ahead = _speed * Mathf.Cos(yaw) - _slip * Mathf.Sin(yaw);
            _slip = _speed * -Mathf.Sin(yaw) + _slip * Mathf.Cos(yaw);
            _slip = Mathf.MoveTowards(_slip * Mathf.Exp(-KeelGrip * data.Grip * seconds), 0f, 0.6f * seconds);
            _speed = ahead * Mathf.Exp(-0.12f * Mathf.Abs(_slip) / Mathf.Max(1f, top) * seconds);
            Pull = new Vector2(_speed * _turnRate, (_speed - before) / Mathf.Max(0.001f, seconds));

            RunAground(seconds);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(_speed) * seconds / MaxStep));
            float lost = 0f;
            Vector3 position = transform.position;
            Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _struck = 0f;
            for (int i = 0; i < steps; i++)
            {
                rotation *= Quaternion.Euler(0f, turned * Mathf.Rad2Deg * seconds / steps, 0f);
                Vector3 forward = rotation * Vector3.forward, start = position;
                position = PushOut(position + (forward * _speed + rotation * Vector3.right * _slip) * (seconds / steps), rotation);
                lost += Mathf.Abs(_speed) * seconds / steps - Mathf.Abs(Vector3.Dot(position - start, forward));
            }
            if (SeaStorm.TryPull(position, out Vector3 current)) position = PushOut(position + current * (seconds / weight), rotation);
            // Au large, le courant ramène vers les îles.
            Vector2 away = new Vector2(position.x, position.z) - SeaView.Middle;
            if (away.magnitude > SeaView.Limit)
            {
                away = away.normalized * SeaView.Limit + SeaView.Middle;
                position = new Vector3(away.x, position.y, away.y);
                _speed = Mathf.MoveTowards(_speed, 0f, 12f * seconds);
            }
            transform.SetPositionAndRotation(position, rotation);
            if (lost <= 0.002f) return;
            float fast = Mathf.Abs(_speed), after = Mathf.Max(0f, fast - lost / seconds), strength = fast - after, way = Mathf.Sign(_speed);
            _speed = way * after;
            _slip *= 0.5f;
            if (strength > 2.5f) Crash(strength, way);
        }

        /// <summary>Sur un haut-fond, la coque touche le sable : le bateau s'arrête, mais il peut toujours repartir dans l'autre sens.</summary>
        private void RunAground(float seconds)
        {
            if ((_depthCheck -= seconds) <= 0f)
            {
                _depthCheck = 0.08f;
                _depth = SeaView.DepthAt(transform.TransformPoint(0f, 0f, Mathf.Sign(_speed) * Box.size.z * 0.42f));
            }
            if (_depth > Aground) return;
            float fast = Mathf.Abs(_speed);
            if (fast > 7f) Bump(fast * 0.5f);
            _speed = Mathf.MoveTowards(_speed, 0f, (6f + fast * 9f) * seconds);
            if (_depth < Aground - 0.2f && fast < 1.2f) transform.position -= transform.forward * (Mathf.Sign(_speed) * 0.7f * seconds);
        }

        /// <summary>Pose la coque sur les vagues et la penche dans les virages.</summary>
        private void Float(float blend)
        {
            float half = Box.size.z * 0.36f, side = Box.size.x * 0.42f, seconds = Mathf.Min(Time.deltaTime, 0.05f), fast = Mathf.Abs(_speed);
            float front = SeaView.HeightAt(transform.TransformPoint(0f, 0f, half)), back = SeaView.HeightAt(transform.TransformPoint(0f, 0f, -half));
            float left = SeaView.HeightAt(transform.TransformPoint(-side, 0f, 0f)), right = SeaView.HeightAt(transform.TransformPoint(side, 0f, 0f));
            Vector3 position = transform.position;
            position.y = (front + back + left + right) / 4f;
            transform.position = position;
            // Une grosse coque ne suit pas chaque vague.
            float calm = Mathf.Clamp(5f / Box.size.z, 0.35f, 1f);
            _pitch = Mathf.Lerp(_pitch, Mathf.Atan2(back - front, half * 2f) * Mathf.Rad2Deg * calm, blend * 0.5f);
            _roll = Mathf.Lerp(_roll, Mathf.Atan2(right - left, side * 2f) * Mathf.Rad2Deg * calm, blend * 0.35f);
            _planed = Mathf.Lerp(_planed, Mathf.Clamp01(fast / 9f) * planing + Mathf.Clamp(Pull.y, -3f, 5f) * 0.4f, 1f - Mathf.Exp(-1.8f * seconds));
            _lean = Mathf.Lerp(_lean, -Mathf.Clamp((IsHere ? Pull.x : _speed * _steering * 0.02f) * softness * 3f, -13f, 13f), 1f - Mathf.Exp(-3f * seconds));
            body.parent.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
            body.localRotation = Quaternion.Euler(-_planed, 0f, _lean);
            _heaveSpeed += ((-0.05f * _loadShare - _heave) * 26f - _heaveSpeed * 4f) * seconds;
            _heave = Mathf.Clamp(_heave + _heaveSpeed * seconds, -0.16f, 0.1f);
            body.localPosition = Vector3.up * _heave;
            Foam(wake, fast * 7f, fast > 1.2f);
            Foam(spray, (fast - 5f) * 9f, fast > 5f);
        }

        private static void Foam(ParticleSystem foam, float rate, bool isOn)
        {
            if (foam == null) return;
            ParticleSystem.EmissionModule emission = foam.emission;
            emission.rateOverTime = isOn ? Mathf.Clamp(rate, 0f, 160f) : 0f;
        }

        /// <summary>Endroit sec où descendre, sur un ponton ou une plage. Faux en pleine mer.</summary>
        public bool TryLand(out Vector3 place)
        {
            Vector3 half = Box.size / 2f;
            for (float reach = 0.6f; reach <= LandingReach; reach += 0.7f)
                for (int turn = 0; turn < 12; turn++)
                {
                    float angle = turn * Mathf.PI / 6f;
                    Vector3 at = transform.TransformPoint(Mathf.Sin(angle) * (half.x + reach), 0f, Mathf.Cos(angle) * (half.z + reach));
                    if (!Physics.Raycast(new Vector3(at.x, SeaView.Level + 3.2f, at.z), Vector3.down, out RaycastHit hit, 4.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.7f || hit.point.y < SeaView.Level - 0.35f || hit.collider.GetComponentInParent<DrivableView>() != null) continue;
                    place = hit.point + Vector3.up * 0.12f;
                    if (!Physics.CheckCapsule(place + Vector3.up * 0.35f, place + Vector3.up * 1.5f, 0.26f, Physics.DefaultRaycastLayers | Physics.IgnoreRaycastLayer, QueryTriggerInteraction.Ignore)) return true;
                }
            place = transform.position + Vector3.up * (Box.center.y + half.y);
            return false;
        }
    }
}
