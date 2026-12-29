using System;
using AIIndustry.Core;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Met en mots et en icônes l'heure et la météo.</summary>
    internal static class WorldTexts
    {
        public static bool IsCold(IReadOnlyPlayerProfile profile) => RegionCatalog.Of(profile.Progress.Premises).IsCold;
        public static bool HasSea(IReadOnlyPlayerProfile profile) => RegionCatalog.Of(profile.Progress.Premises).HasSea;
        public static double Temperature(IReadOnlyWorld world, Region region) => world.Temperature + (RegionCatalog.Get(region).IsCold ? -23 : RegionCatalog.Get(region).Temperature - EnergyCatalog.OutsideTemperature);

        public static string Hour(IReadOnlyWorld world)
        {
            var minutes = (int)Math.Floor(world.Hour * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        public static string Name(Weather weather, bool isCold, bool hasSea = false)
        {
            switch (weather)
            {
                case Weather.Cloudy: return "Nuageux";
                case Weather.Overcast: return "Couvert";
                case Weather.Rain: return isCold ? "Neige" : "Pluie";
                case Weather.Storm: return isCold ? "Tempête de neige" : hasSea ? "Trombe d'eau" : "Orage";
                case Weather.Fog: return "Brouillard";
                default: return "Dégagé";
            }
        }

        /// <summary>Remplace l'icône d'un élément par celle du temps qu'il fait.</summary>
        public static void ShowIcon(VisualElement element, IReadOnlyWorld world, bool isCold)
        {
            string icon = "ico--" + Icon(world, isCold);
            if (element.userData is string shown)
            {
                if (shown == icon) return;
                element.RemoveFromClassList(shown);
            }
            element.AddToClassList(icon);
            element.userData = icon;
        }

        private static string Icon(IReadOnlyWorld world, bool isCold) => Icon(world.Weather, world.IsNight, isCold);

        public static string Icon(Weather weather, bool isNight, bool isCold)
        {
            switch (weather)
            {
                case Weather.Cloudy: return isNight ? "cloud-moon" : "cloud-sun";
                case Weather.Overcast: return "cloud";
                case Weather.Rain: return isCold ? "cloud-snow" : "cloud-rain";
                case Weather.Storm: return isCold ? "cloud-snow" : "cloud-lightning";
                case Weather.Fog: return "cloud-fog";
                default: return isNight ? "moon" : "sun";
            }
        }
    }
}
