using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Point d'entrée du personnage. Seul le personnage local reçoit commandes et caméra ;
    /// en Phase 6, ceux des amis utiliseront le même prefab sans appeler InitializeLocal.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private HeldItemView heldItem;
        [SerializeField] private Footsteps footsteps;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private AudioListener audioListener;

        public PlayerInputReader Input => input;
        public PlayerInteractor Interactor => interactor;
        public Camera ViewCamera => viewCamera;

        public void InitializeLocal(IGameGateway gateway, LocalPreferences preferences, Transform spawnPoint, SoundPlayer sounds)
        {
            motor.Initialize(input);
            look.Initialize(input, preferences);
            interactor.Initialize(input, gateway);
            heldItem.Initialize(gateway.LocalPlayer, gateway);
            motor.Teleport(spawnPoint.position, spawnPoint.eulerAngles.y);
            footsteps.Initialize(sounds);
            SetLocalComponents(true);
            input.SetGameplayEnabled(true);
        }

        private void Awake() => SetLocalComponents(false);

        private void SetLocalComponents(bool active)
        {
            input.enabled = active;
            motor.enabled = active;
            look.enabled = active;
            interactor.enabled = active;
            viewCamera.enabled = active;
            audioListener.enabled = active;
        }
    }
}
