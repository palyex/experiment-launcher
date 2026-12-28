using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Déneigeuse : une voiture du village qui dégage sa voie. Elle attend dans le tunnel et ne sort que si la route est enneigée.</summary>
    [RequireComponent(typeof(TrafficCar))]
    public sealed class SnowPlough : MonoBehaviour
    {
        private const float BladeAhead = 3.15f, HalfBlade = 1.95f, Turn = 420f;

        [Tooltip("Neige projetée par la lame, sur le côté.")]
        [SerializeField] private ParticleSystem spray;
        [SerializeField] private Light[] beacons = Array.Empty<Light>();
        [Tooltip("Trajets de TrafficPlan que cette déneigeuse fait l'un après l'autre.")]
        [SerializeField] private int[] rounds = Array.Empty<int>();

        private SnowyRoads _roads;
        private int _round;
        private float _angle;

        public TrafficCar Car { get; private set; }

        internal void Initialize(TownLife town, SnowyRoads roads)
        {
            _roads = roads;
            Car = GetComponent<TrafficCar>();
            Car.Initialize(town);
            Car.Begin(town.Plan.Routes[rounds[0]], 0f);
            Car.GoAway();
            Shine(false);
        }

        /// <summary>Prochain trajet à dégager.</summary>
        internal TrafficRoute NextRoute(TrafficPlan plan) => plan.Routes[rounds[_round % rounds.Length]];

        internal void Leave(TrafficPlan plan)
        {
            Car.Begin(NextRoute(plan), 0f);
            _round++;
            Shine(true);
        }

        internal void Rest()
        {
            Car.GoAway();
            Shine(false);
        }

        private void Shine(bool isOut)
        {
            foreach (Light beacon in beacons) beacon.enabled = isOut;
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.enabled = false;
        }

        internal void Work(float seconds)
        {
            if (Car.IsAway) return;
            Vector3 blade = transform.position + transform.forward * BladeAhead;
            float depth = _roads.DepthAt(blade + transform.forward * 0.7f);
            // La lame dépasse un peu vers le milieu : deux passages se recouvrent.
            _roads.Clear(blade - transform.right * 0.1f, transform.forward, HalfBlade, 0.45f, 0f);
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.enabled = depth > 0.08f && Car.Speed > 1f;
            emission.rateOverTime = 260f * depth * Mathf.Clamp01(Car.Speed / 6f);
            _angle = Mathf.Repeat(_angle + Turn * seconds, 360f);
            for (int i = 0; i < beacons.Length; i++) beacons[i].transform.localRotation = Quaternion.Euler(8f, _angle + i * 180f, 0f);
        }
    }
}
