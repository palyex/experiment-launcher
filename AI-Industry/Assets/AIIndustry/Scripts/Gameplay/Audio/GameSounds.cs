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
            game.Gateway.LabChanged += OnLabChanged;
            game.Gateway.ProgressChanged += OnProgressChanged;
            game.Gateway.CommandRejected += OnRejected;
            if (game.Space.Workbench != null) game.Space.Workbench.SoundEmitted += OnWorkbenchSound;
            game.Screens.Requested += OnScreenRequested;
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.LabChanged -= OnLabChanged;
            _game.Gateway.ProgressChanged -= OnProgressChanged;
            _game.Gateway.CommandRejected -= OnRejected;
            if (_game.Space.Workbench != null) _game.Space.Workbench.SoundEmitted -= OnWorkbenchSound;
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
                case HardwareChange.PickedUp: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Removed: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Started: _player.Play(SoundId.Demarrage); break;
                case HardwareChange.Stopped: _player.Play(SoundId.Interrupteur); break;
            }
        }

        // Pièces, vis et câbles s'entendent au moment du contact, pas au moment du clic.
        private void OnWorkbenchSound(SoundId sound, Vector3 position) => _player.PlayAt(sound, position);

        private void OnLabChanged(LabChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer && change.Change == LabChange.Completed) _player.Play(SoundId.Reussite);
        }

        private void OnProgressChanged(ProgressChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer && change.LevelUp) _player.Play(SoundId.Niveau);
        }

        private void OnRejected(RejectionReason reason) => _player.Play(SoundId.Refus);

        private void OnScreenRequested(GameScreen screen) => _player.Play(screen == GameScreen.Storage ? SoundId.Armoire : SoundId.Bouton);
    }
}
