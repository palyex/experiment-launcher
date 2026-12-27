using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Noms français de l'atelier d'IA.</summary>
    internal static class AiTexts
    {
        public static string Name(AiKind kind)
        {
            switch (kind)
            {
                case AiKind.Text: return "Texte";
                case AiKind.Image: return "Image";
                case AiKind.Code: return "Code";
                default: return "Voix";
            }
        }

        public static string Icon(AiKind kind)
        {
            switch (kind)
            {
                case AiKind.Text: return "message-square-text";
                case AiKind.Image: return "image";
                case AiKind.Code: return "code";
                default: return "mic";
            }
        }

        public static string Pitch(AiKind kind)
        {
            switch (kind)
            {
                case AiKind.Text: return "Répond, résume, rédige";
                case AiKind.Image: return "Dessine à la demande";
                case AiKind.Code: return "Aide à programmer";
                default: return "Parle et écoute";
            }
        }

        public static string Name(AiSize size)
        {
            switch (size)
            {
                case AiSize.Small: return "Petite";
                case AiSize.Medium: return "Moyenne";
                case AiSize.Large: return "Grande";
                default: return "Géante";
            }
        }

        public static string Name(AiData data)
        {
            switch (data)
            {
                case AiData.Public: return "Publiques";
                case AiData.Selected: return "Triées";
                default: return "Expertes";
            }
        }

        public static string Pitch(AiData data)
        {
            switch (data)
            {
                case AiData.Public: return "Gratuites, pleines d'erreurs";
                case AiData.Selected: return "Nettoyées à la main";
                default: return "Vérifiées par des spécialistes";
            }
        }
    }
}
