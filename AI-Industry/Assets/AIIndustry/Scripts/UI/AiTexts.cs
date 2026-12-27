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

        /// <summary>Ce qu'on demande à l'IA pendant son test.</summary>
        public static string[] Questions(AiKind kind)
        {
            switch (kind)
            {
                case AiKind.Text: return new[] { "Résumer un article de journal", "Écrire un mail de réclamation poli", "Expliquer la photosynthèse à un enfant", "Corriger une dictée", "Trouver l'erreur dans un raisonnement", "Raconter une histoire en cent mots" };
                case AiKind.Image: return new[] { "Dessiner un chat sur un skateboard", "Compter les doigts d'une main", "Écrire un mot lisible sur une pancarte", "Peindre un coucher de soleil", "Garder le même visage sur deux images", "Imaginer une affiche de concert" };
                case AiKind.Code: return new[] { "Trier une liste de prénoms", "Réparer un programme qui plante", "Écrire une page web simple", "Expliquer un code de cent lignes", "Accélérer un calcul trop lent", "Traduire un programme dans un autre langage" };
                default: return new[] { "Lire un texte sans hésiter", "Comprendre un accent du Sud", "Reconnaître une voix au téléphone", "Transcrire une réunion bruyante", "Chanter juste", "Répondre du tac au tac" };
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
