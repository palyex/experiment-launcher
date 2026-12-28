using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Réglages : volume, sensibilité de la souris et lumière volumétrique.</summary>
    internal sealed class SettingsApp : DesktopApp
    {
        public override string Id => "reglages";
        public override string Title => "Réglages";
        public override Vector2 Size => new Vector2(760f, 500f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("reglages");
            LocalPreferences preferences = Context.Game.Preferences;
            body.Text("Son et souris", "titre-app");
            body.Text("Volume", "etiquette");
            Slide(body, "reglages-volume", 0f, 1f, preferences.Volume, value => preferences.Volume = value);
            body.Text("Sensibilité de la souris", "etiquette");
            Slide(body, "reglages-sensibilite", LocalPreferences.MinSensitivity, LocalPreferences.MaxSensitivity, preferences.MouseSensitivity, value => preferences.MouseSensitivity = value);
            VisualElement line = body.Box("reglages__ligne");
            VisualElement words = line.Box("reglages__mots");
            words.Text("Lumière volumétrique", "etiquette");
            words.Text("Rayons du soleil et halos des lampes. Coupez-la si le jeu manque de fluidité.", "reglages__aide");
            Button rays = null;
            void ShowRays() => rays.EnableInClassList("bascule--allumee", preferences.HasVolumetricLight);
            rays = line.Button("", "bascule", () =>
            {
                preferences.HasVolumetricLight = !preferences.HasVolumetricLight;
                ShowRays();
            }).Named("reglages-lumiere");
            rays.Box("bascule__bouton").pickingMode = PickingMode.Ignore;
            ShowRays();
            body.IconButton("image", "Changer le fond d'écran", "bouton bouton--discret reglages__fond", () => Context.OpenApp("style")).Named("reglages-fond");
        }

        private static void Slide(VisualElement parent, string name, float low, float high, float value, System.Action<float> apply)
        {
            var slider = new Slider(low, high) { name = name, value = value };
            slider.AddToClassList("glissiere");
            slider.RegisterValueChangedCallback(change => apply(change.newValue));
            parent.Add(slider);
        }
    }
}
