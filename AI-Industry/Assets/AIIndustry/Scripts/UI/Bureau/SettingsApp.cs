using System.Collections.Generic;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Réglages : fond d'écran, volume et sensibilité de la souris.</summary>
    internal sealed class SettingsApp : DesktopApp
    {
        private readonly List<Button> _wallpapers = new List<Button>();

        public override string Id => "reglages";
        public override string Title => "Réglages";
        public override Vector2 Size => new Vector2(820f, 600f);

        protected override void Build(VisualElement body)
        {
            _wallpapers.Clear();
            body.AddToClassList("reglages");
            LocalPreferences preferences = Context.Game.Preferences;
            body.Text("Fond d'écran", "titre-app");
            VisualElement row = body.Box("reglages__fonds");
            for (int i = 0; i < Context.Art.WallpaperCount; i++)
            {
                int index = i;
                Button choice = row.Button("", "fond", () =>
                {
                    preferences.Wallpaper = index;
                    Context.ShowWallpaper();
                    Refresh();
                }).Named($"fond-{i}");
                choice.style.backgroundImage = Context.Art.Wallpaper(i);
                _wallpapers.Add(choice);
            }
            body.Text("Volume", "etiquette");
            Slide(body, "reglages-volume", 0f, 1f, preferences.Volume, value => preferences.Volume = value);
            body.Text("Sensibilité de la souris", "etiquette");
            Slide(body, "reglages-sensibilite", LocalPreferences.MinSensitivity, LocalPreferences.MaxSensitivity, preferences.MouseSensitivity, value => preferences.MouseSensitivity = value);
        }

        private static void Slide(VisualElement parent, string name, float low, float high, float value, System.Action<float> apply)
        {
            var slider = new Slider(low, high) { name = name, value = value };
            slider.AddToClassList("glissiere");
            slider.RegisterValueChangedCallback(change => apply(change.newValue));
            parent.Add(slider);
        }

        public override void Refresh()
        {
            for (int i = 0; i < _wallpapers.Count; i++)
                _wallpapers[i].EnableInClassList("fond--choisi", i == Mathf.Clamp(Context.Game.Preferences.Wallpaper, 0, _wallpapers.Count - 1));
        }
    }
}
