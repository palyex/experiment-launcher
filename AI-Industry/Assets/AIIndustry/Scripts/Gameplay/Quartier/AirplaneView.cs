using System;
using System.Collections;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Avion des lignes régulières, garé en bout de piste. On embarque à pied, on choisit sa destination, et il décolle, vu du bord de la piste.
    /// L'avant est vers +Z.
    /// </summary>
    [DefaultExecutionOrder(500)] // après la caméra du joueur
    public sealed class AirplaneView : Interactable
    {
        private const float WarmSeconds = 2.2f, Thrust = 9f, TakeOff = 31f, FlySeconds = 8.5f, Climb = 3.4f, MostClimb = 11f, FastTurn = 1500f;

        [Tooltip("Destinations, dans l'ordre des touches.")]
        [SerializeField] private Region[] flights = Array.Empty<Region>();
        [SerializeField] private Transform[] propellers = Array.Empty<Transform>();
        [SerializeField] private Transform[] wheels = Array.Empty<Transform>();
        [SerializeField, Min(0.01f)] private float wheelRadius = 0.42f;
        [Tooltip("D'où l'on regarde le décollage, dans le repère de l'avion garé.")]
        [SerializeField] private Vector3 lookout = new Vector3(-11f, 2.6f, 24f);
        [SerializeField] private LoopFader engine;
        [Tooltip("Où l'on descend en arrivant.")]
        [SerializeField] private Transform exit;

        private Vector3 _eye;
        private Camera _view;
        private float _spin;

        /// <summary>Le joueur a choisi son vol.</summary>
        internal event Action<Region> Boarded;

        public Region[] Flights => flights;
        public Transform Exit => exit;
        public bool IsFlying { get; private set; }

        public override string ActionText => "S'envoler vers";
        public override string DisplayName => Name(flights[0]);
        public override string SecondaryText => flights.Length > 1 ? "S'envoler vers " + Name(flights[1]) : null;
        public override bool IsAvailable => !IsFlying;

        public override void Interact(IGameGateway gateway) => Boarded?.Invoke(flights[0]);

        public override void InteractSecondary(IGameGateway gateway)
        {
            if (flights.Length > 1) Boarded?.Invoke(flights[1]);
        }

        private static string Name(Region region) => region == Region.Mountain ? "la montagne" : region == Region.Islands ? "les îles" : region == Region.Japan ? "le Japon" : "la ville";

        internal IEnumerator Fly(LocalGame game, Region region)
        {
            IsFlying = true;
            Transform plane = transform;
            _eye = plane.TransformPoint(lookout);
            _view = game.Player.ViewCamera;
            game.Player.Input.SetGameplayEnabled(false);
            game.Player.HeldItem.CarryPoint.gameObject.SetActive(false);
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            game.Notifications.Post($"Bienvenue à bord ! Destination : {Name(region)}.");
            game.Sounds.PlayAt(SoundId.PorteFerme, plane.position);
            engine.SetActive(true);
            for (float time = 0f; time < WarmSeconds; time += Time.deltaTime)
            {
                Turn(time / WarmSeconds, 0f);
                yield return null;
            }

            float speed = 0f, rise = 0f;
            for (float time = 0f; time < FlySeconds; time += Time.deltaTime)
            {
                float seconds = Time.deltaTime;
                speed += Thrust * seconds * (speed > TakeOff ? 0.4f : 1f);
                if (speed > TakeOff) rise = Mathf.MoveTowards(rise, MostClimb, Climb * seconds);
                float pitch = Mathf.Atan2(rise, Mathf.Max(1f, speed)) * Mathf.Rad2Deg * 1.15f;
                Vector3 flat = Vector3.ProjectOnPlane(plane.forward, Vector3.up).normalized, moved = (flat * speed + Vector3.up * rise) * seconds;
                plane.SetPositionAndRotation(plane.position + moved, Quaternion.LookRotation(flat) * Quaternion.Euler(-pitch, 0f, rise * 0.25f * Mathf.Sin(time * 1.3f)));
                Turn(1f, rise > 0.5f ? 0f : speed * seconds);
                yield return null;
            }
        }

        private void Turn(float share, float moved)
        {
            _spin = FastTurn * share;
            foreach (Transform propeller in propellers) propeller.Rotate(0f, 0f, _spin * Time.deltaTime, Space.Self);
            foreach (Transform wheel in wheels) wheel.Rotate(moved / wheelRadius * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }

        private void LateUpdate()
        {
            if (IsFlying) _view.transform.SetPositionAndRotation(_eye, Quaternion.LookRotation(transform.TransformPoint(0f, 2.4f, 1f) - _eye));
        }
    }
}
