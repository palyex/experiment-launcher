using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Cherche l'objet visé au centre de l'écran et déclenche l'interaction.</summary>
    [RequireComponent(typeof(InteractionHighlighter))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform viewPoint;
        [SerializeField] private LayerMask interactionMask = ~(1 << 2);

        private InteractionHighlighter _highlighter;
        private PlayerInputReader _input;
        private IGameGateway _gateway;

        /// <summary>Déclenché quand l'objet visé change. Null = plus rien à portée.</summary>
        public event Action<Interactable> TargetChanged;

        public Interactable Target { get; private set; }

        public void Initialize(PlayerInputReader input, IGameGateway gateway)
        {
            _input = input;
            _gateway = gateway;
        }

        private void Awake() => _highlighter = GetComponent<InteractionHighlighter>();

        private void OnDisable() => SetTarget(null);

        private void Update()
        {
            if (_gateway == null) return;

            // Curseur libre = un menu est ouvert : on ne vise plus rien.
            SetTarget(_input.GameplayEnabled ? FindTarget() : null);
            if (Target != null && _input.InteractPressed) Target.Interact(_gateway);
        }

        private Interactable FindTarget()
        {
            // Le premier obstacle arrête le rayon : on n'interagit pas à travers un mur ou un meuble.
            return Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit,
                config.InteractionDistance, interactionMask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<Interactable>()
                : null;
        }

        private void SetTarget(Interactable target)
        {
            if (Target == target) return;
            Target = target;
            _highlighter.Show(target);
            TargetChanged?.Invoke(target);
        }
    }
}
