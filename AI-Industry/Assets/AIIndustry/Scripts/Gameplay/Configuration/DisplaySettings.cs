using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AIIndustry.Gameplay
{
    /// <summary>Applique la qualité d'image, la cadence, la définition et le mode d'affichage.</summary>
    public static class DisplaySettings
    {
        private readonly struct Level
        {
            public Level(float scale, float shadows, float detail)
            {
                Scale = scale;
                Shadows = shadows;
                Detail = detail;
            }

            /// <summary>Part de la définition de l'écran réellement calculée.</summary>
            public float Scale { get; }

            /// <summary>Distance des ombres, par rapport à celle prévue.</summary>
            public float Shadows { get; }
            public float Detail { get; }
        }

        private static readonly Level[] Levels = { new Level(0.7f, 0.55f, 0.7f), new Level(0.85f, 0.8f, 1f), new Level(1f, 1f, 1.5f), new Level(1f, 1.7f, 2.2f) };
        private static float _shadows;

        public static void Apply(LocalPreferences preferences)
        {
            QualitySettings.vSyncCount = preferences.HasVerticalSync ? 1 : 0;
            Application.targetFrameRate = preferences.HasVerticalSync || preferences.FrameLimit == 0 ? -1 : preferences.FrameLimit;
            Level level = Levels[(int)preferences.Quality];
            QualitySettings.lodBias = level.Detail;
            // Dans l'éditeur, ces valeurs s'écriraient dans le projet.
            if (Application.isEditor || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)) return;
            if (_shadows <= 0f) _shadows = pipeline.shadowDistance;
            pipeline.renderScale = level.Scale;
            pipeline.shadowDistance = _shadows * level.Shadows;
        }

        /// <summary>Définitions que l'écran accepte, de la plus petite à la plus grande, sans doublon.</summary>
        public static IReadOnlyList<Vector2Int> Sizes()
        {
            var sizes = new List<Vector2Int>();
            foreach (Resolution item in Screen.resolutions)
            {
                var size = new Vector2Int(item.width, item.height);
                if (size.x >= 1024 && !sizes.Contains(size)) sizes.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!sizes.Contains(current)) sizes.Add(current);
            sizes.Sort((a, b) => a.x != b.x ? a.x - b.x : a.y - b.y);
            return sizes;
        }

        public static bool IsFullScreen
        {
            get => Screen.fullScreen;
            set => Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        public static void Resize(Vector2Int size) => Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
    }
}
