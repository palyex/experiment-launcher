using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Préférences de confort propres à cet ordinateur. Elles ne font pas partie de la progression
    /// et ne seront jamais envoyées aux autres joueurs.
    /// </summary>
    public sealed class LocalPreferences
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        private const string SensitivityKey = "AIIndustry.SensibiliteSouris";

        private float _mouseSensitivity;

        public LocalPreferences() => _mouseSensitivity = Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f));

        public float MouseSensitivity
        {
            get => _mouseSensitivity;
            set
            {
                _mouseSensitivity = Clamp(value);
                PlayerPrefs.SetFloat(SensitivityKey, _mouseSensitivity);
            }
        }

        private static float Clamp(float value) => Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
    }
}
