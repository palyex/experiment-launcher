using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Déplace le personnage : marche, course, saut et gravité.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private const float GroundStickSpeed = -2f;

        [SerializeField] private PlayerConfig config;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private Vector3 _horizontalVelocity;
        private float _verticalSpeed, _floorSpeed;

        public void Initialize(PlayerInputReader input) => _input = input;

        /// <summary>Place le personnage ; un CharacterController actif annulerait un simple changement de position.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = 0f;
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

            Vector2 move = controlled ? _input.Move : Vector2.zero;
            float speed = controlled && _input.SprintHeld && move.y > 0f ? config.SprintSpeed : config.WalkSpeed;
            Vector3 wanted = (transform.right * move.x + transform.forward * move.y) * speed;
            float acceleration = grounded ? config.GroundAcceleration : config.AirAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, wanted, acceleration * Time.deltaTime);

            if (grounded && _verticalSpeed < 0f) _verticalSpeed = Mathf.Min(GroundStickSpeed, _floorSpeed);
            _floorSpeed = 0f;
            if (grounded && controlled && _input.JumpPressed)
                _verticalSpeed = Mathf.Sqrt(2f * config.Gravity * config.JumpHeight);
            _verticalSpeed -= config.Gravity * Time.deltaTime;

            CollisionFlags hits = _controller.Move((_horizontalVelocity + Vector3.up * _verticalSpeed) * Time.deltaTime);
            if ((hits & CollisionFlags.Above) != 0 && _verticalSpeed > 0f) _verticalSpeed = 0f;
        }
    }
}
