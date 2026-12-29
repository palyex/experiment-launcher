using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Présentation des PC de série limitée.</summary>
    internal static class EditionTexts
    {
        /// <summary>Le nom sans « PC » devant, pour les grands titres.</summary>
        public static string Title(EditionDefinition edition) => edition.Name.StartsWith("PC ") ? edition.Name.Substring(3) : edition.Name;

        public static string Pitch(EditionDefinition edition) => edition == EditionCatalog.Palyex
            ? $"Un torii, un soleil rouge et un guerrier masqué qui monte la garde. {edition.Copies} exemplaires numérotés dans le monde. Regardez-le de près : il cache quelques secrets."
            : $"Une tour géante, rouge jusqu'au dernier câble. {edition.Copies} exemplaires numérotés dans le monde, tous joueurs confondus.";

        /// <summary>Une ligne, pour l'affiche de l'accueil.</summary>
        public static string Teaser(EditionDefinition edition) => edition == EditionCatalog.Palyex
            ? $"Le PC de la chaîne, {edition.Copies} exemplaires dans le monde. Les {edition.FreeCopies} premiers sont gratuits."
            : $"Géant, tout rouge, {edition.Copies} exemplaires dans le monde. Les {edition.FreeCopies} premiers sont gratuits.";
    }
}
