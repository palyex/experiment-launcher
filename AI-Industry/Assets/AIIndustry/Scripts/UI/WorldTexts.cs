using System;
using AIIndustry.Core;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Met en mots et en icônes l'heure et la météo.</summary>
    internal static class WorldTexts
    {
        public static string Hour(IReadOnlyWorld world)
        {
            var minutes = (int)Math.Floor(world.Hour * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        public static string Name(Weather weather)
        {
            switch (weather)
            {
                case Weather.Cloudy: return "Nuageux";
                case Weather.Overcast: return "Couvert";
                case Weather.Rain: return "Pluie";
                case Weather.Storm: return "Orage";
                case Weather.Fog: return "Brouillard";
                default: return "Dégagé";
            }
        }

        /// <summary>Remplace l'icône d'un élément par celle du temps qu'il fait.</summary>
        public static void ShowIcon(VisualElement element, IReadOnlyWorld world)
        {
            string icon = "ico--" + Icon(world);
            if (element.userData is string shown)
            {
                if (shown == icon) return;
                element.RemoveFromClassList(shown);
            }
            element.AddToClassList(icon);
            element.userData = icon;
        }

        private static string Icon(IReadOnlyWorld world)
        {
            switch (world.Weather)
            {
                case Weather.Cloudy: return world.IsNight ? "cloud-moon" : "cloud-sun";
                case Weather.Overcast: return "cloud";
                case Weather.Rain: return "cloud-rain";
                case Weather.Storm: return "cloud-lightning";
                case Weather.Fog: return "cloud-fog";
                default: return world.IsNight ? "moon" : "sun";
            }
        }
    }
}
