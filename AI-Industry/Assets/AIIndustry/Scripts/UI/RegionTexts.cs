using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Noms des régions, et ce que l'on dit d'elles.</summary>
    internal static class RegionTexts
    {
        public static string Name(Region region) => region == Region.Mountain ? "La montagne" : region == Region.Islands ? "Les îles" : region == Region.Japan ? "Le Japon" : "La ville";

        /// <summary>« à la montagne », pour dire où l'on va ou ce qui se vend là-bas.</summary>
        public static string To(Region region) => region == Region.Mountain ? "à la montagne" : region == Region.Islands ? "aux îles" : region == Region.Japan ? "au Japon" : "en ville";
        public static string Icon(Region region) => region == Region.Mountain ? "mountain-snow" : region == Region.Islands ? "tree-palm" : region == Region.Japan ? "torii" : "house";

        public static string Pitch(Region region) => region == Region.Japan
            ? "Des bâtiments immenses, une ville de lanternes et de cerisiers, et une vraie entreprise à diriger."
            : region == Region.Islands
            ? "Une villa au bord du lagon, votre ponton privé et des clients sur chaque île. Ici, on livre en bateau."
            : "Un chalet sur les hauteurs, une route en colimaçon et le village de Valcime tout en bas, sous la neige.";

        /// <summary>Étiquette courte de ce qui ne se vend pas encore, par exemple « Aux îles ».</summary>
        public static string Lock(Region region) => region == Region.Islands ? "Aux îles" : region == Region.Japan ? "Au Japon" : "À la montagne";
    }
}
