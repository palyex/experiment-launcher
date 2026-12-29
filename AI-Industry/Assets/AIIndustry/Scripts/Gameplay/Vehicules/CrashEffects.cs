using System.Collections.Generic;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Ce qui jaillit d'un choc : étincelles, verre, bouts de plastique, poussière, puis un peu de fumée au-dessus de la tôle froissée.
    /// Purement visuel : chaque ordinateur a les siens, et rien ne tombe en panne.
    /// </summary>
    public sealed class CrashEffects : MonoBehaviour
    {
        private const float Weakest = 3f, GlassStrength = 6.5f, HeavyStrength = 9f, SmokeSeconds = 7f, Pause = 0.12f, Farthest = 110f;

        private sealed class Smoking
        {
            public Transform Vehicle;
            public Vector3 Place;
            public float Left, Wait, Thickness;
        }

        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem glass;
        [SerializeField] private ParticleSystem scraps;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private Light flash;

        private readonly List<Smoking> _smoking = new List<Smoking>();
        private SoundPlayer _sounds;
        private float _next;

        /// <summary>Nombre de chocs montrés depuis le début, pour les tests automatiques.</summary>
        public int Count { get; private set; }

        public void Initialize(SoundPlayer sounds) => _sounds = sounds;

        private void OnEnable() => VehicleView.Crashed += OnCrashed;
        private void OnDisable() => VehicleView.Crashed -= OnCrashed;

        private void OnCrashed(Vector3 point, Vector3 away, float strength, Transform vehicle)
        {
            Camera view = Camera.main;
            if (strength < Weakest || Time.time < _next || view != null && (view.transform.position - point).sqrMagnitude > Farthest * Farthest) return;
            _next = Time.time + Pause;
            Count++;
            float force = Mathf.Clamp01(strength / 20f);
            away = (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.up) + Vector3.up * 0.45f;
            Throw(sparks, point, away, Mathf.RoundToInt(10 + 70 * force));
            Throw(dust, point, away, Mathf.RoundToInt(4 + 14 * force));
            Throw(scraps, point, away, Mathf.RoundToInt(2 + 16 * force));
            if (strength > GlassStrength)
            {
                Throw(glass, point + Vector3.up * 0.35f, away, Mathf.RoundToInt(18 + 90 * force));
                if (_sounds != null) _sounds.PlayAt(SoundId.Verre, point, 0.4f + 0.5f * force);
            }
            if (strength > HeavyStrength)
            {
                if (_sounds != null) _sounds.PlayAt(SoundId.Accident, point, Mathf.Clamp(0.5f + force * 0.6f, 0f, 1f));
                Smoke(vehicle, point, force);
            }
            flash.transform.position = point + away * 0.3f;
            flash.intensity = 6f + 26f * force;
            flash.enabled = true;
        }

        /// <summary>Un filet de fumée s'échappe quelques secondes de la tôle froissée.</summary>
        public void Smoke(Transform vehicle, Vector3 point, float thickness)
        {
            if (vehicle == null) return;
            Smoking known = _smoking.Find(item => item.Vehicle == vehicle);
            if (known == null) _smoking.Add(known = new Smoking { Vehicle = vehicle });
            known.Place = vehicle.InverseTransformPoint(point);
            known.Place.y = Mathf.Max(known.Place.y, 0.7f);
            known.Left = SmokeSeconds;
            known.Thickness = Mathf.Max(known.Thickness, thickness);
        }

        private static void Throw(ParticleSystem system, Vector3 point, Vector3 away, int count)
        {
            system.transform.SetPositionAndRotation(point, Quaternion.LookRotation(away));
            system.Emit(count);
        }

        private void Update()
        {
            if (flash.enabled)
            {
                flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, 190f * Time.deltaTime);
                if (flash.intensity <= 0f) flash.enabled = false;
            }
            for (int i = _smoking.Count - 1; i >= 0; i--)
            {
                Smoking item = _smoking[i];
                item.Left -= Time.deltaTime;
                if (item.Left <= 0f || item.Vehicle == null || !item.Vehicle.gameObject.activeInHierarchy)
                {
                    _smoking.RemoveAt(i);
                    continue;
                }
                if ((item.Wait -= Time.deltaTime) > 0f) continue;
                item.Wait = Mathf.Lerp(0.16f, 0.07f, item.Thickness) / Mathf.Clamp(item.Left / SmokeSeconds, 0.25f, 1f);
                Throw(smoke, item.Vehicle.TransformPoint(item.Place), Vector3.up, 1);
            }
        }
    }
}
