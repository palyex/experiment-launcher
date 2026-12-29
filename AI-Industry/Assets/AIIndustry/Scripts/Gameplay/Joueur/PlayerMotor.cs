using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Déplace le personnage : marche, course, saut, gravité, et nage aux îles.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private const float GroundStickSpeed = -2f;

        /// <summary>Profondeur des pieds quand il nage, vitesse par rapport à la marche, et hauteur du bord où il se hisse.</summary>
        private const float SwimDepth = 1.3f, SwimPace = 0.75f, Ledge = 1.15f, ClimbSeconds = 0.45f;

        [SerializeField] private PlayerConfig config;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private Vector3 _horizontalVelocity;
        private float _verticalSpeed, _floorSpeed, _climb;
        private Vector3 _climbFrom, _climbTo;

        /// <summary>Vrai si l'eau le porte.</summary>
        public bool IsSwimming { get; private set; }

        public void Initialize(PlayerInputReader input) => _input = input;

        /// <summary>Place le personnage ; un CharacterController actif annulerait un simple changement de position.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = _climb = 0f;
        }

        /// <summary>Le sol sous ses pieds avance, et lui avec.</summary>
        internal void Carry(Vector3 moved)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.position += moved;
            _controller.enabled = wasEnabled;
        }

        /// <summary>Le plancher d'un ascenseur monte ou descend sous ses pieds.</summary>
        public void Lift(float rise)
        {
            if (rise > 0f) _controller.Move(Vector3.up * rise);
            else _floorSpeed = rise / Mathf.Max(0.001f, Time.deltaTime) - 1f; // collé au plancher qui descend, sans sautiller
        }

        private void Awake() => _controller = GetComponent<CharacterController>();

        private void Update()
        {
            if (_input == null) return;

            // Menu ouvert : plus aucune commande, mais la gravité continue (la partie ne s'arrête pas en ligne).
            bool controlled = _input.GameplayEnabled;
            bool grounded = _controller.isGrounded;
            if (_climb > 0f)
            {
                Climb();
                return;
            }
            float sunk = SeaView.IsHere ? SeaView.HeightAt(transform.position) - transform.position.y : 0f;
            IsSwimming = sunk > SwimDepth - 0.12f;
            if (IsSwimming && controlled && _input.JumpHeld && TryClimb()) return;

            Vector2 move = controlled ? _input.Move : Vector2.zero;
            float speed = controlled && _input.SprintHeld && move.y > 0f ? config.SprintSpeed : config.WalkSpeed;
            if (sunk > 0.5f) speed *= Mathf.Lerp(1f, SwimPace, (sunk - 0.5f) / (SwimDepth - 0.5f)); // l'eau freine
            Vector3 wanted = (transform.right * move.x + transform.forward * move.y) * speed;
            float acceleration = grounded ? config.GroundAcceleration : config.AirAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, wanted, acceleration * Time.deltaTime);

            if (grounded && _verticalSpeed < 0f) _verticalSpeed = Mathf.Min(GroundStickSpeed, _floorSpeed);
            _floorSpeed = 0f;
            if (grounded && controlled && _input.JumpPressed)
                _verticalSpeed = Mathf.Sqrt(2f * config.Gravity * config.JumpHeight);
            if (IsSwimming) _verticalSpeed = Mathf.Lerp(_verticalSpeed, (sunk - SwimDepth) * 5f, 1f - Mathf.Exp(-7f * Time.deltaTime));
            else _verticalSpeed -= config.Gravity * Time.deltaTime;

            Vector3 drift = IsSwimming && SeaStorm.TryPull(transform.position, out Vector3 pull) ? pull * 0.6f : Vector3.zero;
            CollisionFlags hits = _controller.Move((_horizontalVelocity + drift + Vector3.up * _verticalSpeed) * Time.deltaTime);
            if ((hits & CollisionFlags.Above) != 0 && _verticalSpeed > 0f) _verticalSpeed = 0f;
        }

        /// <summary>Cherche un ponton ou un pont de bateau devant soi, assez bas pour s'y hisser.</summary>
        private bool TryClimb()
        {
            float water = SeaView.HeightAt(transform.position);
            for (float ahead = 0.6f; ahead < 1.3f; ahead += 0.3f)
            {
                Vector3 above = transform.position + transform.forward * ahead;
                above.y = water + Ledge + 0.1f;
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, Ledge + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) continue;
                Vector3 place = hit.point + transform.forward * 0.2f + Vector3.up * 0.06f;
                if (Physics.CheckCapsule(place + Vector3.up * 0.3f, place + Vector3.up * 1.5f, 0.22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                (_climbFrom, _climbTo, _climb) = (transform.position, place, ClimbSeconds);
                return true;
            }
            return false;
        }

        /// <summary>D'abord les bras, puis on avance.</summary>
        private void Climb()
        {
            _climb -= Time.deltaTime;
            float t = Mathf.Clamp01(1f - _climb / ClimbSeconds), up = Mathf.SmoothStep(0f, 1f, t * 1.4f), on = Mathf.SmoothStep(0f, 1f, t * 1.6f - 0.6f);
            Vector3 place = Vector3.Lerp(_climbFrom, _climbTo, on);
            place.y = Mathf.Lerp(_climbFrom.y, _climbTo.y, up);
            _controller.enabled = false;
            transform.position = place;
            _controller.enabled = true;
            IsSwimming = false;
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = 0f;
        }
    }
}
