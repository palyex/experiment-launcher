using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Noms des régions.</summary>
    internal static class RegionTexts
    {
        public static string Name(Region region) => region == Region.Mountain ? "La montagne" : "La ville";
    }
}
