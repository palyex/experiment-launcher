using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Point d'entrée du personnage. Seul le personnage local reçoit commandes et caméra ;
    /// ceux des amis sont des FriendView.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private HeldItemView heldItem;
        [SerializeField] private PlacementController placement;
        [SerializeField] private FocusZoom zoom;
        [SerializeField] private Footsteps footsteps;
        [SerializeField] private VehicleDriver driver;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private AudioListener audioListener;

        public PlayerInputReader Input => input;
        public PlayerInteractor Interactor => interactor;
        public PlacementController Placement => placement;
        public HeldItemView HeldItem => heldItem;
        public VehicleDriver Driver => driver;
        public Camera ViewCamera => viewCamera;

        public void InitializeLocal(IGameGateway gateway, LocalPreferences preferences, PlayerSpaceView space, SoundPlayer sounds, NotificationChannel notifications, Func<PlayerId, PlayerSpaceView> spaceOf)
        {
            motor.Initialize(input);
            look.Initialize(input, preferences);
            zoom.Initialize(preferences);
            interactor.Initialize(input, gateway, space);
            heldItem.Initialize(gateway.LocalPlayer, gateway);
            placement.Initialize(input, gateway, space, interactor, spaceOf);
            motor.Teleport(space.SpawnPoint.position, space.SpawnPoint.eulerAngles.y);
            footsteps.Initialize(sounds);
            if (gateway.TryGetProfile(gateway.LocalPlayer, out IReadOnlyPlayerProfile profile)) driver.Initialize(input, preferences, notifications, sounds, profile, gateway.World);
            SetLocalComponents(true);
            input.SetGameplayEnabled(true);
        }

        /// <summary>Ce qui le porte s'est déplacé : un bateau, avec le véhicule où il est assis.</summary>
        internal void Carry(Vector3 moved)
        {
            if (driver.IsDriving) driver.Ride.transform.position += moved;
            motor.Carry(moved);
        }

        private void Awake() => SetLocalComponents(false);

        private void SetLocalComponents(bool active)
        {
            input.enabled = active;
            motor.enabled = active;
            look.enabled = active;
            interactor.enabled = active;
            placement.enabled = active;
            zoom.enabled = active;
            driver.enabled = active;
            viewCamera.enabled = active;
            audioListener.enabled = active;
        }
    }
}
