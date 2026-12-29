using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Câble qui attend sur le bureau du client. Un appui, et sa fiche entre dans la bonne prise du PC.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class InstallCable : Interactable
    {
        private const float Pulse = 3.2f;

        [SerializeField] private CustomerCable cable = CustomerCable.Power;
        [SerializeField] private CordView cord;
        [SerializeField] private Material sleeve;
        [Tooltip("D'où part le câble : prise du mur, box, écran. L'avant va vers la pièce.")]
        [SerializeField] private Transform source;
        [Tooltip("Où repose la fiche. L'avant va de la fiche vers le câble.")]
        [SerializeField] private Transform rest;
        [Tooltip("Anneau lumineux sous la fiche, tant qu'elle attend.")]
        [SerializeField] private Transform ring;
        [SerializeField, Min(0.1f)] private float length = 2f;

        private CustomerRoom _room;
        private BoxCollider _shape;
        private Pose _port;
        private bool _isReady, _hasPort, _isSent;

        public CustomerCable Cable => cable;
        public CordView Cord => cord;
        internal bool IsNear { private get; set; }

        /// <summary>Vrai dès que l'on a appuyé, sans attendre la réponse de la partie.</summary>
        public bool IsPlugged => _isSent || _room != null && (_room.Step == InstallStep.Done || _room.Order?.Installed != null && (_room.Order.Cables & cable) != 0);
        public override string ActionText => "Brancher";
        public override bool IsAvailable => _room != null && _room.CanAct && _room.Step == InstallStep.Connect && !IsPlugged;

        internal void Initialize(CustomerRoom room)
        {
            _room = room;
            _shape = GetComponent<BoxCollider>();
            _shape.enabled = false;
            ring.gameObject.SetActive(false);
            cord.Body = room.Desk.Shape;
            cord.Plugged += position =>
            {
                if (IsPlugged) room.Play(SoundId.Fiche, position);
            };
        }

        public override void Interact(IGameGateway gateway)
        {
            _isSent = true;
            _room.Send(new ConnectOrderCommand(_room.CustomerId, cable));
        }

        private void LateUpdate()
        {
            if (_room == null || !IsNear && _isReady) return;
            if (_isSent && (_room.Step != InstallStep.Connect || (_room.Order.Cables & cable) != 0)) _isSent = false;
            bool isWaiting = IsAvailable;
            if (_shape.enabled != isWaiting) _shape.enabled = isWaiting;
            if (ring.gameObject.activeSelf != isWaiting) ring.gameObject.SetActive(isWaiting);
            if (isWaiting) ring.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * Pulse));
            if (!IsNear) return;

            if (IsPlugged && _room.TryPort(cable, out Pose port)) (_port, _hasPort) = (port, true);
            else if (!IsPlugged) _hasPort = false;
            var from = new Pose(source.position, source.rotation);
            Pose end = IsPlugged && _hasPort ? _port : new Pose(rest.position, rest.rotation);
            cord.Follow(from, end, IsPlugged && _hasPort ? (object)_room : rest, length, rest.position.y - 0.012f, sleeve, !_isReady);
            _isReady = true;
        }
    }
}
