using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    public enum ImageQuality { Low = 0, Medium, High, Ultra }

    /// <summary>Couleurs du PC du jeu et de la tablette.</summary>
    public enum DesktopTheme { Night = 0, Graphite, Ruby, Light }

    /// <summary>
    /// Préférences de confort propres à cet ordinateur. Elles ne font pas partie de la progression.
    /// Seuls le pseudo et la clé sont envoyés, à l'hôte que l'on rejoint.
    /// </summary>
    public sealed class LocalPreferences
    {
        public const float MinSensitivity = 0.2f, MaxSensitivity = 3f;
        public const float MinFieldOfView = 55f, MaxFieldOfView = 95f, DefaultFieldOfView = 68f;

        private const string Prefix = "AIIndustry.";
        private const string SensitivityKey = Prefix + "SensibiliteSouris", VolumeKey = Prefix + "Volume", WallpaperKey = Prefix + "FondEcran", NameKey = Prefix + "Pseudo",
            FriendKeyKey = Prefix + "CleAmi", RaysKey = Prefix + "LumiereVolumetrique", EffectsKey = Prefix + "VolumeEffets", AmbienceKey = Prefix + "VolumeAmbiance",
            MachinesKey = Prefix + "VolumePC", FieldKey = Prefix + "ChampDeVision", InsideKey = Prefix + "VueInterieure", InvertKey = Prefix + "SourisInversee", QualityKey = Prefix + "Qualite",
            SyncKey = Prefix + "SynchroVerticale", FrameKey = Prefix + "LimiteImages", ScaleKey = Prefix + "TailleInterface", GoalKey = Prefix + "ObjectifVisible",
            KeysKey = Prefix + "TouchesVisibles", ThemeKey = Prefix + "ThemePC";

        private float _mouseSensitivity, _volume, _fieldOfView;

        public LocalPreferences()
        {
            _mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            _fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FieldKey, DefaultFieldOfView), MinFieldOfView, MaxFieldOfView);
            AudioListener.volume = _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
            // Lus à chaque son : gardés en mémoire.
            EffectsLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
            AmbienceLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey, 1f));
            MachinesLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MachinesKey, 1f));
            DisplaySettings.Apply(this);
        }

        /// <summary>Une préférence visible à l'écran vient de changer.</summary>
        public event Action Changed;

        /// <summary>Part du volume laissée aux sons courts, à l'ambiance dehors et aux PC. Lue par tous les sons.</summary>
        public static float EffectsLevel { get; private set; } = 1f;
        public static float AmbienceLevel { get; private set; } = 1f;
        public static float MachinesLevel { get; private set; } = 1f;

        /// <summary>Volume général, de 0 à 1.</summary>
        public float Volume
        {
            get => _volume;
            set => Save(VolumeKey, AudioListener.volume = _volume = Mathf.Clamp01(value));
        }

        public float Effects
        {
            get => EffectsLevel;
            set => Save(EffectsKey, EffectsLevel = Mathf.Clamp01(value));
        }

        public float Ambience
        {
            get => AmbienceLevel;
            set => Save(AmbienceKey, AmbienceLevel = Mathf.Clamp01(value));
        }

        public float Machines
        {
            get => MachinesLevel;
            set => Save(MachinesKey, MachinesLevel = Mathf.Clamp01(value));
        }

        public float MouseSensitivity
        {
            get => _mouseSensitivity;
            set => Save(SensitivityKey, _mouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
        }

        /// <summary>Vrai si pousser la souris en avant fait regarder en bas.</summary>
        public bool IsMouseInverted
        {
            get => Read(InvertKey, false);
            set => Save(InvertKey, value);
        }

        /// <summary>Au volant, vrai pour voir par les yeux du conducteur.</summary>
        public bool DrivesInside
        {
            get => Read(InsideKey, false);
            set => Save(InsideKey, value);
        }

        /// <summary>Champ de vision à pied, en degrés de haut en bas.</summary>
        public float FieldOfView
        {
            get => _fieldOfView;
            set => Save(FieldKey, _fieldOfView = Mathf.Clamp(value, MinFieldOfView, MaxFieldOfView));
        }

        public ImageQuality Quality
        {
            get => (ImageQuality)Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, (int)ImageQuality.High), 0, (int)ImageQuality.Ultra);
            set => SaveDisplay(QualityKey, (int)value);
        }

        public bool HasVerticalSync
        {
            get => Read(SyncKey, true);
            set => SaveDisplay(SyncKey, value ? 1 : 0);
        }

        /// <summary>Images par seconde au plus, sans synchronisation verticale. 0 : aucune limite.</summary>
        public int FrameLimit
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(FrameKey, 120));
            set => SaveDisplay(FrameKey, value);
        }

        /// <summary>Rayons du soleil et halos des lampes. À couper sur un ordinateur modeste.</summary>
        public bool HasVolumetricLight
        {
            get => Read(RaysKey, true);
            set => Save(RaysKey, value);
        }

        /// <summary>Taille des menus et des textes, en pour cent.</summary>
        public int InterfaceScale
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ScaleKey, 100), 80, 120);
            set
            {
                PlayerPrefs.SetInt(ScaleKey, value);
                Changed?.Invoke();
            }
        }

        public bool ShowsObjective
        {
            get => Read(GoalKey, true);
            set => Save(GoalKey, value);
        }

        public bool ShowsKeys
        {
            get => Read(KeysKey, true);
            set => Save(KeysKey, value);
        }

        /// <summary>Thème du PC du jeu : sombre au départ.</summary>
        public DesktopTheme Theme
        {
            get => (DesktopTheme)Mathf.Clamp(PlayerPrefs.GetInt(ThemeKey, 0), 0, (int)DesktopTheme.Light);
            set
            {
                PlayerPrefs.SetInt(ThemeKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>Numéro du fond d'écran de l'ordinateur du jeu.</summary>
        public int Wallpaper
        {
            get => PlayerPrefs.GetInt(WallpaperKey, 0);
            set => PlayerPrefs.SetInt(WallpaperKey, value);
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
                key = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(FriendKeyKey, key);
                PlayerPrefs.Save();
                return key;
            }
        }

        private static bool Read(string key, bool normal) => PlayerPrefs.GetInt(key, normal ? 1 : 0) != 0;

        private void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }

        private void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            Changed?.Invoke();
        }

        private void SaveDisplay(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            DisplaySettings.Apply(this);
            Changed?.Invoke();
        }
    }
}
