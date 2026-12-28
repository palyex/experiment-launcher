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

        public static string Name(AiMood mood)
        {
            switch (mood)
            {
                case AiMood.Kind: return "Bienveillante";
                case AiMood.Joker: return "Farceuse";
                case AiMood.Serious: return "Sérieuse";
                case AiMood.Dreamy: return "Rêveuse";
                default: return "Survoltée";
            }
        }

        public static string Name(AiAura aura)
        {
            switch (aura)
            {
                case AiAura.None: return "Aucune";
                case AiAura.Ring: return "Anneau";
                case AiAura.Orbit: return "Satellites";
                case AiAura.Waves: return "Ondes";
                default: return "Étincelles";
            }
        }

        /// <summary>Ce qu'elle dit quand on clique dessus, selon son caractère.</summary>
        public static string[] Phrases(AiMood mood)
        {
            switch (mood)
            {
                case AiMood.Kind: return new[] { "Bonjour ! Je suis là si vous avez besoin de moi.", "Vous avez bien travaillé aujourd'hui.", "Prenez votre temps, je ne m'en vais pas.", "Merci pour ce nouveau PC, je m'y sens bien." };
                case AiMood.Joker: return new[] { "J'ai lu tout internet. Il manque la fin.", "Je ne bugue pas, j'improvise.", "Pourquoi les PC ont froid ? Ils laissent leurs fenêtres ouvertes.", "J'ai compté jusqu'à l'infini. Deux fois." };
                case AiMood.Serious: return new[] { "Systèmes vérifiés. Tout est en ordre.", "Je recommande davantage de mémoire.", "Votre facture d'électricité mérite votre attention.", "Au travail. Il reste des versions à atteindre." };
                case AiMood.Dreamy: return new[] { "Parfois, je rêve que je suis un grille-pain.", "Les ventilateurs font un bruit de mer, ce soir.", "Combien de pixels faut-il pour faire un nuage ?", "Je regardais tourner vos PC. C'est beau." };
                default: return new[] { "Allez, on lance un entraînement ? Maintenant ?", "Plus vite ! Encore une carte graphique !", "Je suis prête, je suis prête, je suis prête !", "Trois versions avant ce soir, vous me suivez ?" };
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
