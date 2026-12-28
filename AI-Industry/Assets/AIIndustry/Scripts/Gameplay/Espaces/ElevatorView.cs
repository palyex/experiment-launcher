using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Ascenseur : une cabine, une porte à chaque étage, un bouton d'appel par palier et un par étage dans la cabine.
    /// Il ne change rien à la partie : il ne fait que transporter le joueur. Repère : la porte regarde -Z.
    /// </summary>
    [DefaultExecutionOrder(-20)] // avant le joueur, pour qu'il suive le plancher dans la même image
    public sealed class ElevatorView : MonoBehaviour
    {
        private const float DoorSeconds = 0.7f, Pause = 0.25f, MeanSpeed = 1.15f;

        [Tooltip("Hauteur de chaque palier.")]
        [SerializeField] private float[] floors = Array.Empty<float>();
        [SerializeField] private Transform cabin;
        [Tooltip("Battants de la cabine : gauche, droite.")]
        [SerializeField] private Transform[] cabinDoors = Array.Empty<Transform>();
        [Tooltip("Battants des paliers : gauche et droite du premier, puis du suivant...")]
        [SerializeField] private Transform[] landingDoors = Array.Empty<Transform>();
        [Tooltip("Voyants d'étage : ceux du premier palier, du suivant..., puis ceux de la cabine. Un par étage à chaque fois.")]
        [SerializeField] private Renderer[] lamps = Array.Empty<Renderer>();
        [SerializeField] private Material lampOn;
        [SerializeField] private Material lampOff;
        [Tooltip("Chemin d'un battant pour s'ouvrir.")]
        [SerializeField] private float slide = 0.42f;
        [Tooltip("Intérieur de la cabine.")]
        [SerializeField] private Vector3 room = new Vector3(1.4f, 2.3f, 1.4f);
        [SerializeField] private LoopFader motor;
        [Tooltip("Emprise au sol, porte comprise : rien ne s'y pose.")]
        [SerializeField] private Vector3 footprint = new Vector3(1.7f, 0f, 2.3f);
        [SerializeField] private Vector3 footprintCenter = new Vector3(0f, 0f, -0.35f);

        private Vector3[] _shut;
        private PlayerMotor _rider;
        private float _open = 1f, _travel = 1f, _pause, _from;
        private int _shown = -1;

        /// <summary>Palier où se trouve la cabine, ou qu'elle vient de quitter.</summary>
        public int Floor { get; private set; }
        public int Target { get; private set; }
        public int FloorCount => floors.Length;
        public bool IsMoving => _travel < 1f;
        public bool IsOpen => _open >= 1f;

        /// <summary>Hauteur de la cabine, dans le repère de l'ascenseur.</summary>
        public float Height => cabin.localPosition.y;

        /// <summary>Portes qui bougent ou arrivée à l'étage, pour les bruits.</summary>
        public event Action<SoundId, Vector3> SoundEmitted;

        public float HeightOf(int floor) => floors[floor];

        public LiftShaft CreateDefinition(Transform space)
        {
            Vector3 center = space.InverseTransformPoint(transform.TransformPoint(footprintCenter)), size = space.InverseTransformVector(transform.TransformVector(footprint));
            return new LiftShaft(center.x, center.z, Mathf.Abs(size.x) / 2f, Mathf.Abs(size.z) / 2f);
        }

        /// <summary>Appelle la cabine, ou l'envoie à un étage. Sans effet pendant un trajet.</summary>
        public void Go(int floor)
        {
            if (IsMoving || floor < 0 || floor >= floors.Length) return;
            Target = floor;
        }

        /// <summary>Vrai si ce point est dans la cabine.</summary>
        public bool Holds(Vector3 point)
        {
            Vector3 local = cabin.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < room.x / 2f && Mathf.Abs(local.z) < room.z / 2f && local.y > -0.4f && local.y < room.y;
        }

        private void Awake()
        {
            _shut = new Vector3[landingDoors.Length + cabinDoors.Length];
            for (int i = 0; i < _shut.Length; i++) _shut[i] = Leaf(i).localPosition;
            Place();
        }

        private Transform Leaf(int i) => i < landingDoors.Length ? landingDoors[i] : cabinDoors[i - landingDoors.Length];

        private void Update()
        {
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            if (_rider == null) _rider = FindFirstObjectByType<PlayerMotor>();
            if (IsMoving) Travel(seconds);
            else if (Target != Floor) Close(seconds);
            else if (_open < 1f)
            {
                if (_open <= 0f) SoundEmitted?.Invoke(SoundId.PorteOuvre, cabin.position + Vector3.up);
                _open = Mathf.Min(1f, _open + seconds / DoorSeconds);
                Place();
            }
            Light();
        }

        private void Close(float seconds)
        {
            // Quelqu'un dans l'embrasure : les portes se rouvrent et attendent.
            if (_open > 0f && IsBlocked())
            {
                _open = Mathf.Min(1f, _open + 2f * seconds / DoorSeconds);
                _pause = Pause;
                Place();
                return;
            }
            if (_open >= 1f) SoundEmitted?.Invoke(SoundId.PorteFerme, cabin.position + Vector3.up);
            _open = Mathf.Max(0f, _open - seconds / DoorSeconds);
            Place();
            if (_open > 0f) return;
            _pause -= seconds;
            if (_pause > 0f) return;
            _pause = Pause;
            _from = cabin.localPosition.y;
            _travel = 0f;
            motor.SetActive(true);
        }

        private bool IsBlocked()
        {
            if (_rider == null) return false;
            Vector3 local = cabin.InverseTransformPoint(_rider.transform.position);
            return Mathf.Abs(local.x) < slide + 0.3f && Mathf.Abs(local.z + room.z / 2f) < 0.42f && local.y > -0.5f && local.y < room.y;
        }

        private void Travel(float seconds)
        {
            float to = floors[Target], duration = Mathf.Abs(to - _from) / MeanSpeed + 0.4f;
            bool isRiding = _rider != null && Holds(_rider.transform.position);
            _travel = Mathf.Min(1f, _travel + seconds / duration);
            Vector3 place = cabin.localPosition;
            float rise = Mathf.Lerp(_from, to, Mathf.SmoothStep(0f, 1f, _travel)) - place.y;
            if (isRiding && rise > 0f) _rider.Lift(rise);
            place.y += rise;
            cabin.localPosition = place;
            Physics.SyncTransforms();
            if (isRiding && rise < 0f) _rider.Lift(rise);
            if (_travel < 1f) return;
            Floor = Target;
            motor.SetActive(false);
        }

        private void Place()
        {
            for (int i = 0; i < _shut.Length; i++)
            {
                bool isCabin = i >= landingDoors.Length;
                float open = isCabin || i / 2 == Floor ? Mathf.SmoothStep(0f, 1f, _open) : 0f;
                Leaf(i).localPosition = _shut[i] + Vector3.right * (i % 2 == 0 ? -slide : slide) * open;
            }
        }

        private void Light()
        {
            int nearest = 0;
            for (int i = 1; i < floors.Length; i++) if (Mathf.Abs(floors[i] - Height) < Mathf.Abs(floors[nearest] - Height)) nearest = i;
            if (nearest == _shown) return;
            _shown = nearest;
            for (int i = 0; i < lamps.Length; i++) lamps[i].sharedMaterial = i % floors.Length == nearest ? lampOn : lampOff;
        }
    }
}
