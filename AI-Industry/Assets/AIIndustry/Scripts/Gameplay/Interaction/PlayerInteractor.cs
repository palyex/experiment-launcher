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
        private PlayerSpaceView _home;

        /// <summary>Déclenché quand l'objet visé change. Null = plus rien à portée.</summary>
        public event Action<Interactable> TargetChanged;

        public Interactable Target { get; private set; }

        /// <param name="home">Local du joueur. Chez les autres, on regarde et on ouvre les portes : on ne touche à rien.</param>
        public void Initialize(PlayerInputReader input, IGameGateway gateway, PlayerSpaceView home)
        {
            _home = home;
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
            if (Target == null) return;
            if (_input.InteractPressed && Target.IsAvailable) Target.Interact(_gateway);
            else if (_input.SecondaryPressed && Target.SecondaryText != null) Target.InteractSecondary(_gateway);
            else if (_input.TurnPressed && Target.TertiaryText != null) Target.InteractTertiary(_gateway);
        }

        private Interactable FindTarget()
        {
            // Le premier obstacle arrête le rayon : on n'interagit pas à travers un mur ou un meuble.
            if (!Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, config.InteractionDistance, interactionMask, QueryTriggerInteraction.Ignore)) return null;
            Interactable found = hit.collider.GetComponentInParent<Interactable>();
            if (found == null || !IsAllowed(found)) return null;
            found = found.Resolve(new Ray(viewPoint.position, viewPoint.forward), hit.point);
            if (found == null) return null;
            return (found.IsAvailable || found.SecondaryText != null || found.TertiaryText != null) ? found : null;
        }

        private bool IsAllowed(Interactable found)
        {
            var place = found.GetComponentInParent<PlayerSpaceView>();
            return place == null || place == _home || found is InfoInteractable || found is DeviceView device && EnergyCatalog.IsDoor(device.DeviceId);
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
