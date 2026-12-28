using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Préférences de confort propres à cet ordinateur. Elles ne font pas partie de la progression.
    /// Seuls le pseudo et la clé sont envoyés, à l'hôte que l'on rejoint.
    /// </summary>
    public sealed class LocalPreferences
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        private const string SensitivityKey = "AIIndustry.SensibiliteSouris";

        private const string VolumeKey = "AIIndustry.Volume";

        private const string WallpaperKey = "AIIndustry.FondEcran";

        private const string NameKey = "AIIndustry.Pseudo";

        private const string FriendKeyKey = "AIIndustry.CleAmi";

        private const string RaysKey = "AIIndustry.LumiereVolumetrique";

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

        /// <summary>Rayons du soleil et halos des lampes. À couper sur un ordinateur modeste.</summary>
        public bool HasVolumetricLight
        {
            get => PlayerPrefs.GetInt(RaysKey, 1) != 0;
            set => PlayerPrefs.SetInt(RaysKey, value ? 1 : 0);
        }

        /// <summary>Nom montré aux amis. Choisi par le joueur, jamais pris dans Windows.</summary>
        public string PlayerName
        {
            get => PlayerPrefs.GetString(NameKey, "");
            set => PlayerPrefs.SetString(NameKey, value);
        }

        /// <summary>Identité secrète envoyée à l'hôte, pour y retrouver sa progression. Tirée au hasard une fois pour toutes.</summary>
        public string FriendKey
        {
            get
            {
                string key = PlayerPrefs.GetString(FriendKeyKey, "");
                if (key.Length > 0) return key;
                key = System.Guid.NewGuid().ToString("N") + System.Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(FriendKeyKey, key);
                PlayerPrefs.Save();
                return key;
            }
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
