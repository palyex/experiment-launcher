using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Caméra à la première personne : le corps tourne à gauche et à droite, la tête de haut en bas.</summary>
    public sealed class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform head;

        private PlayerInputReader _input;
        private LocalPreferences _preferences;
        private float _pitch;

        public void Initialize(PlayerInputReader input, LocalPreferences preferences)
        {
            _input = input;
            _preferences = preferences;
        }

        private void Update()
        {
            if (_input == null || !_input.GameplayEnabled) return;

            // Le déplacement de la souris est déjà une distance : surtout pas de Time.deltaTime ici.
            Vector2 delta = _input.LookDelta * (config.DegreesPerPixel * _preferences.MouseSensitivity);
            transform.Rotate(0f, delta.x, 0f);
            _pitch = Mathf.Clamp(_pitch - (_preferences.IsMouseInverted ? -delta.y : delta.y), -config.MaxPitch, config.MaxPitch);
            head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
