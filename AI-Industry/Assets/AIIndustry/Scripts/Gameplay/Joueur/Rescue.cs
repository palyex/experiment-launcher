using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Personne ne reste coincé : le joueur tombé à l'eau revient sur la dernière route où il était, avec ce qu'il conduit,
    /// et il peut demander à tout moment à revenir devant chez lui.
    /// </summary>
    public sealed class Rescue : MonoBehaviour
    {
        private const float LookSeconds = 0.5f, KeepSeconds = 2f;

        private LocalGame _game;
        private float _look, _kept;
        private (Vector3 Place, float Yaw) _safe, _next;

        internal void Initialize(LocalGame game)
        {
            _game = game;
            _safe = _next = Home(false);
        }

        /// <summary>Revient devant chez soi. En visite dans l'autre région : à la sortie du tunnel.</summary>
        public void GoHome()
        {
            VehicleDriver driver = _game.Player.Driver;
            bool drives = driver.Vehicle != null;
            if (driver.IsDriving && !drives) driver.Exit(); // le chariot élévateur reste chez soi
            (Vector3 place, float yaw) = Home(drives);
            _safe = _next = (place, yaw);
            Move(place, yaw);
            _game.Notifications.Post(IsAway ? "Vous voilà à la sortie du tunnel." : "Vous voilà devant chez vous.");
        }

        private bool IsAway => _game.Gateway.TryGetProfile(_game.Gateway.LocalPlayer, out IReadOnlyPlayerProfile profile) && RegionCatalog.Of(profile.Progress.Premises).Region != _game.Region.Region;

        private (Vector3, float) Home(bool drives)
        {
            if (IsAway) return (_game.Region.Tunnels[0].Exit(drives), _game.Region.Tunnels[0].ExitYaw);
            Transform spot = drives ? _game.Space.ParkingSpot : _game.Space.SpawnPoint;
            return (spot.position, spot.eulerAngles.y);
        }

        private void Move(Vector3 place, float yaw)
        {
            VehicleView vehicle = _game.Player.Driver.Vehicle;
            if (vehicle != null) vehicle.PlaceAt(place, yaw);
            else _game.Player.GetComponent<PlayerMotor>().Teleport(place + Vector3.up * 0.1f, yaw);
        }

        private void Update()
        {
            if (_game == null || _game.IsAtTitle || (_look -= Time.deltaTime) > 0f) return;
            _look = LookSeconds;
            Transform player = _game.Player.transform;
            VehicleView mine = _game.Vehicles.Mine;
            float lowest = _game.Region.Lowest;
            if (player.position.y < lowest)
            {
                Move(_safe.Place, _safe.Yaw);
                _next = _safe;
                _game.Notifications.Post("Vous étiez tombé à l'eau : vous voilà de retour sur la route.");
                return;
            }
            // Un véhicule abandonné dans l'eau revient sur son parking.
            if (mine != null && !mine.IsDriven && mine.transform.position.y < lowest)
            {
                (Vector3 place, float yaw) = Home(true);
                mine.PlaceAt(place, yaw);
            }
            _kept += LookSeconds;
            if (_kept < KeepSeconds || !IsOnHardGround(player.position)) return;
            // On retient l'endroit d'il y a quelques secondes, pas le bord d'où l'on tombe.
            _kept = 0f;
            _safe = _next;
            _next = (player.position, player.eulerAngles.y);
        }

        private static bool IsOnHardGround(Vector3 place) =>
            Physics.Raycast(place + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.TryGetComponent(out GroundSurface ground) && ground.Footstep == SoundId.PasDur;
    }
}
