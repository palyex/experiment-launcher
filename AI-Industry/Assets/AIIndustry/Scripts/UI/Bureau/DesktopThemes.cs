using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Thèmes du PC du jeu. Les couleurs sont dans Themes.uss : ici, on ne fait que poser les bonnes classes.</summary>
    internal static class DesktopThemes
    {
        private static readonly (string Name, string Class)[] Themes = { ("Nuit", "nuit"), ("Graphite", "graphite"), ("Rubis", "rubis"), ("Clair", "clair") };

        public static int Count => Themes.Length;
        public static string Name(DesktopTheme theme) => Themes[(int)theme].Name;

        /// <summary>Habille un élément et tout ce qu'il contient.</summary>
        public static void Dress(VisualElement element, DesktopTheme theme)
        {
            for (int i = 0; i < Themes.Length; i++) element.EnableInClassList("theme--" + Themes[i].Class, i == (int)theme);
            element.EnableInClassList("theme--sombre", theme != DesktopTheme.Light);
        }
    }
}
