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

        private const string VolumeKey = "AIIndustry.Volume";

        private const string WallpaperKey = "AIIndustry.FondEcran";

        private float _mouseSensitivity;
        private float _volume;

        public LocalPreferences()
        {
            _mouseSensitivity = Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f));
            AudioListener.volume = _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
        }

        /// <summary>Volume général, de 0 à 1.</summary>
        public float Volume
        {
            get => _volume;
            set
            {
                AudioListener.volume = _volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, _volume);
            }
        }

        /// <summary>Numéro du fond d'écran de l'ordinateur du jeu.</summary>
        public int Wallpaper
        {
            get => PlayerPrefs.GetInt(WallpaperKey, 0);
            set => PlayerPrefs.SetInt(WallpaperKey, value);
        }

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
