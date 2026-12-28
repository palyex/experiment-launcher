using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Porte vitrée d'une vitrine. Avec un PC dans les bras, elle s'ouvre et le PC prend sa place.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ShowcaseDoor : HardwareInteractable
    {
        private const float Seconds = 0.65f;

        [SerializeField] private ShowcaseView showcase;
        [SerializeField] private int slot;
        [Tooltip("Ouverture en degrés ; le signe dépend du côté des gonds.")]
        [SerializeField] private float angle = 105f;

        private float _turn;

        public bool IsOpen { get; private set; }

        private bool HoldsComputer => Hardware != null && Hardware.Hands == HandsContent.Computer;
        public override string DisplayName => HoldsComputer ? "le PC dans la vitrine" : "la vitrine";
        public override string ActionText => HoldsComputer ? "Exposer" : IsOpen ? "Fermer" : "Ouvrir";
        public override string SecondaryText => HoldsComputer || Context.IsGuest ? null : "Changer la lumière";
        public override bool IsAvailable => Hardware != null && (HoldsComputer ? showcase.ComputerIn(slot) == null : Hardware.Hands == HandsContent.Empty);

        public override void Interact(IGameGateway gateway)
        {
            if (HoldsComputer) showcase.Places[slot].Fill(gateway);
            else SetOpen(!IsOpen);
        }

        public override void InteractSecondary(IGameGateway gateway) => showcase.NextLight(gateway);

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            Context.Space.EmitSound(open ? SoundId.Armoire : SoundId.PorteFerme, transform.position);
        }

        private void Update()
        {
            float goal = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_turn, goal)) return;
            _turn = Mathf.MoveTowards(_turn, goal, Time.deltaTime / Seconds);
            transform.localRotation = Quaternion.Euler(0f, angle * Mathf.SmoothStep(0f, 1f, _turn), 0f);
        }
    }
}
