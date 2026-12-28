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
            game.Gateway.EnergyChanged += OnEnergyChanged;
            game.Gateway.PremisesChanged += OnPremisesChanged;
            game.Gateway.ClientsChanged += OnClientsChanged;
            game.Gateway.MarketChanged += OnMarketChanged;
            game.Gateway.StyleChanged += OnStyleChanged;
            game.Gateway.BonusReceived += OnBonusReceived;
            game.Gateway.StaffChanged += OnStaffChanged;
            game.Gateway.ShowcaseChanged += OnShowcaseChanged;
            game.Space.Machines.SoundEmitted += OnMachineSound;
            game.Space.SoundEmitted += OnSpaceSound;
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
            _game.Gateway.EnergyChanged -= OnEnergyChanged;
            _game.Gateway.PremisesChanged -= OnPremisesChanged;
            _game.Gateway.ClientsChanged -= OnClientsChanged;
            _game.Gateway.MarketChanged -= OnMarketChanged;
            _game.Gateway.StyleChanged -= OnStyleChanged;
            _game.Gateway.BonusReceived -= OnBonusReceived;
            _game.Gateway.StaffChanged -= OnStaffChanged;
            _game.Gateway.ShowcaseChanged -= OnShowcaseChanged;
            _game.Space.SoundEmitted -= OnSpaceSound;
            if (_game.Space.Machines != null) _game.Space.Machines.SoundEmitted -= OnMachineSound;
            _game.Screens.Requested -= OnScreenRequested;
        }

        private void OnDeviceChanged(DeviceChanged change)
        {
            // Une lampe privée de courant s'éteint sans qu'on touche à son interrupteur : pas de clic.
            if (change.Owner == _game.Gateway.LocalPlayer && _game.Space.TryGetDevice(change.DeviceId, out DeviceView device) && device.WasSwitched)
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
                case HardwareChange.ServerDelivered: _player.Play(SoundId.Livraison); break;
                case HardwareChange.Unpacked: _player.Play(SoundId.Deballer); break;
                case HardwareChange.PickedUp: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Removed: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Taken: _player.Play(SoundId.Prendre); break;
                case HardwareChange.EmptyBoxTaken: _player.Play(SoundId.Plier); break;
                case HardwareChange.BoxesThrown: _player.Play(SoundId.Jeter); break;
                case HardwareChange.ComputerLifted: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Placed: _player.Play(SoundId.Ranger); break;
                case HardwareChange.StripPlugged: _player.Play(SoundId.Fiche); break;
                case HardwareChange.StripUnplugged: _player.Play(SoundId.Ranger); break;
                case HardwareChange.ComputerPlaced: _player.Play(SoundId.Boitier); break;
                case HardwareChange.CableTaken: _player.Play(SoundId.Prendre); break;
                case HardwareChange.CableDropped: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Unplugged: _player.Play(SoundId.Fiche); break;
                case HardwareChange.DeviceLifted: _player.Play(SoundId.Prendre); break;
                case HardwareChange.DevicePlaced: _player.Play(SoundId.Ranger); break;
                case HardwareChange.Stored: _player.Play(SoundId.Armoire); break;
                case HardwareChange.Started: _player.Play(SoundId.Demarrage); break;
                case HardwareChange.Loaded: _player.Play(SoundId.Ranger); break;
                case HardwareChange.Unloaded: _player.Play(SoundId.Prendre); break;
                case HardwareChange.Stopped: _player.Play(SoundId.Interrupteur); break;
            }
        }

        // Pièces, vis et câbles s'entendent au moment du contact, pas au moment du clic.
        private void OnMachineSound(SoundId sound, Vector3 position, float pitch) => _player.PlayAt(sound, position, 1f, pitch);

        private void OnLabChanged(LabChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == LabChange.Trained) _player.Play(SoundId.Livraison);
            else if (change.Change == LabChange.Validated) _player.Play(SoundId.Reussite);
        }

        private void OnProgressChanged(ProgressChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer && change.LevelUp) _player.Play(SoundId.Niveau);
        }

        private void OnEnergyChanged(EnergyChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == EnergyChange.ElectricianCalled || change.Change == EnergyChange.Installed) _player.Play(SoundId.Achat);
            else if (change.Change == EnergyChange.Upgraded || change.Change == EnergyChange.SocketAdded) _player.Play(SoundId.Livraison);
        }

        private void OnClientsChanged(ClientsChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == ClientChange.Delivered || change.Change == ClientChange.OrderDelivered) _player.Play(SoundId.Reussite);
            else if (change.Change == ClientChange.Accepted || change.Change == ClientChange.OrderAccepted) _player.Play(SoundId.Achat);
            else if (change.Change == ClientChange.Late || change.Change == ClientChange.OrderLate) _player.Play(SoundId.Refus);
        }

        private void OnMarketChanged(MarketChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == MarketChange.Sold) _player.Play(SoundId.Reussite);
            else if (change.Change == MarketChange.OfferReceived || change.Change == MarketChange.OfferRaised) _player.Play(SoundId.Livraison);
            else if (change.Change == MarketChange.Listed) _player.Play(SoundId.Achat);
            else if (change.Change == MarketChange.BuyerLeft || change.Change == MarketChange.ListingLost) _player.Play(SoundId.Refus);
        }

        private void OnSpaceSound(SoundId sound, Vector3 position) => _player.PlayAt(sound, position);

        private void OnStaffChanged(StaffChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == StaffChange.Hired) _player.Play(SoundId.Achat);
            else if (change.Change == StaffChange.Sold) _player.Play(SoundId.Reussite);
        }

        private void OnShowcaseChanged(ShowcaseChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            _player.Play(change.Change == ShowcaseChange.CarpenterCalled ? SoundId.Achat : change.Change == ShowcaseChange.Installed ? SoundId.Reussite : SoundId.Interrupteur);
        }

        private void OnStyleChanged(StyleChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer) _player.Play(SoundId.Ranger);
        }

        private void OnBonusReceived(BonusReceived received)
        {
            if (received.Owner == _game.Gateway.LocalPlayer) _player.Play(SoundId.Reussite);
        }

        private void OnPremisesChanged(PremisesChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer) _player.Play(SoundId.Reussite);
        }

        private void OnRejected(RejectionReason reason) => _player.Play(SoundId.Refus);

        private void OnScreenRequested(GameScreen screen) => _player.Play(screen == GameScreen.Storage ? SoundId.Armoire : SoundId.Bouton);
    }
}
