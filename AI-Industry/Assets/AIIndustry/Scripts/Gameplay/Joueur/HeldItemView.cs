using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Montre les cartons que le personnage porte dans ses bras.</summary>
    public sealed class HeldItemView : MonoBehaviour
    {
        [Tooltip("Cartons empilés, du premier au dernier : on en montre autant qu'on en porte.")]
        [SerializeField] private GameObject[] boxes = System.Array.Empty<GameObject>();

        private IGameGateway _gateway;
        private PlayerId _player;

        public void Initialize(PlayerId player, IGameGateway gateway)
        {
            _player = player;
            _gateway = gateway;
            _gateway.HardwareChanged += OnHardwareChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner == _player) Refresh();
        }

        private void Refresh()
        {
            int count = _gateway.TryGetProfile(_player, out IReadOnlyPlayerProfile profile) ? profile.Hardware.CarriedCount : 0;
            for (int i = 0; i < boxes.Length; i++) boxes[i].SetActive(i < count);
        }
    }
}
