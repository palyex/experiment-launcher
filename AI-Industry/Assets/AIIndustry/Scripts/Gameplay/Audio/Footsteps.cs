using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Un bruit de pas à chaque foulée, selon le sol.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Footsteps : MonoBehaviour
    {
        [Tooltip("Distance entre deux pas, en mètres.")]
        [SerializeField, Min(0.1f)] private float stride = 1.05f;

        private CharacterController _controller;
        private SoundPlayer _sounds;
        private Vector3 _lastPosition;
        private float _distance;
        private bool _wasGrounded = true;

        public void Initialize(SoundPlayer sounds)
        {
            _controller = GetComponent<CharacterController>();
            _sounds = sounds;
            _lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (_sounds == null) return;
            Vector3 move = transform.position - _lastPosition;
            _lastPosition = transform.position;
            move.y = 0f;

            bool grounded = _controller.isGrounded;
            bool landed = grounded && !_wasGrounded;
            _wasGrounded = grounded;
            if (!grounded || move.magnitude > 1f) return; // en l'air, ou déplacé d'un coup

            _distance += move.magnitude;
            if (_distance < stride && !landed) return;
            _distance = 0f;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 0.8f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out GroundSurface ground))
                _sounds.PlayAt(ground.Footstep, transform.position, landed ? 1f : 0.7f);
        }
    }
}
