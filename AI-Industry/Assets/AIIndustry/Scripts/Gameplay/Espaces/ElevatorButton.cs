using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Bouton d'ascenseur : il appelle la cabine à son palier, ou l'envoie à un étage.</summary>
    public sealed class ElevatorButton : Interactable
    {
        [SerializeField] private ElevatorView elevator;
        [SerializeField] private int floor;
        [Tooltip("Vrai sur un palier, faux dans la cabine.")]
        [SerializeField] private bool isCall;
        [Tooltip("Bouton enfoncé un instant quand on appuie.")]
        [SerializeField] private Transform cap;

        private float _press;

        public int Floor => floor;
        public bool IsCall => isCall;
        public override string ActionText => isCall ? "Appeler" : "Y aller";
        public override bool IsAvailable => !elevator.IsMoving && elevator.Target == elevator.Floor && elevator.Floor != floor;

        public override void Interact(IGameGateway gateway)
        {
            _press = 1f;
            elevator.Go(floor);
        }

        private void Update()
        {
            if (_press <= 0f) return;
            _press = Mathf.Max(0f, _press - Time.deltaTime * 4f);
            cap.localPosition = Vector3.forward * (0.006f * Mathf.Sin(_press * Mathf.PI));
        }
    }
}
