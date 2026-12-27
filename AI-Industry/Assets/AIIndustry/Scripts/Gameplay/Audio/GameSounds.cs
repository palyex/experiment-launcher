using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Fait entendre ce qui arrive dans la partie. Il écoute les événements : aucun autre système n'a à connaître les sons.</summary>
    [RequireComponent(typeof(SoundPlayer))]
    public sealed class GameSounds : MonoBehaviour
    {
        private SoundPlayer _player;
        private LocalGame _game;

        public void Initialize(LocalGame game)
        {
            _player = GetComponent<SoundPlayer>();
            _game = game;
            game.Gateway.DeviceChanged += OnDeviceChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Gateway.CommandRejected += OnRejected;
            game.Screens.Requested += OnScreenRequested;
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.CommandRejected -= OnRejected;
            _game.Screens.Requested -= OnScreenRequested;
        }

        private void OnDeviceChanged(DeviceChanged change)
        {
            // Une lampe privée de courant s'éteint sans qu'on touche à son interrupteur : pas de clic.
            if (_game.Space.TryGetDevice(change.DeviceId, out DeviceView device) && device.WasSwitched)
                _player.PlayAt(change.State.IsOn ? device.OnSound : device.OffSound, device.transform.position);
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            switch (change.Change)
            {
                case HardwareChange.Ordered: _player.Play(SoundId.Achat); break;
                case HardwareChange.Returned: _player.Play(SoundId.Achat); break;
                case HardwareChange.Delivered: _player.Play(SoundId.Livraison); break;
                case HardwareChange.Unpacked: _player.Play(SoundId.Deballer); break;
                case HardwareChange.Stored: _player.Play(SoundId.Ranger); break;
                case HardwareChange.Taken: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Installed: _player.Play(SoundId.Monter); break;
                case HardwareChange.Removed: _player.Play(SoundId.Prendre); break;
                case HardwareChange.CableConnected: _player.Play(SoundId.Brancher); break;
                case HardwareChange.Started:
                case HardwareChange.Stopped: _player.Play(SoundId.Interrupteur); break;
            }
        }

        private void OnRejected(RejectionReason reason) => _player.Play(SoundId.Refus);

        private void OnScreenRequested(GameScreen screen) => _player.Play(screen == GameScreen.Storage ? SoundId.Armoire : SoundId.Bouton);
    }
}
