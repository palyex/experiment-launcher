using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Réglages : les mêmes que dans le menu Échap, et le fond d'écran.</summary>
    internal sealed class SettingsApp : DesktopApp
    {
        public override string Id => "reglages";
        public override string Title => "Réglages";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(1000f, 720f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("reglages");
            _ = new SettingsView(body, Context.Game.Preferences, "reglages-");
            body.IconButton("image", "Changer le fond d'écran", "bouton bouton--discret reglages__fond", () => Context.OpenApp("style")).Named("reglages-fond");
        }
    }
}
