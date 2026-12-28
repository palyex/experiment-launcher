using AIIndustry.Core;
using AIIndustry.Gameplay;

namespace AIIndustry.UI
{
    /// <summary>Phrases du jeu à plusieurs.</summary>
    internal static class FriendTexts
    {
        public static string For(FarewellReason reason)
        {
            switch (reason)
            {
                case FarewellReason.OtherVersion: return "Vous n'avez pas la même version du jeu. Mettez-la à jour dans VYRA.";
                case FarewellReason.WrongCode: return "Ce code n'est pas le bon. Demandez-le à votre ami.";
                case FarewellReason.Full: return $"Cette partie est complète. Elle accueille {SharedGame.MaxPlayers} joueurs.";
                case FarewellReason.Kicked: return "Vous avez été exclu de cette partie. Vous gardez tout ce que vous avez gagné.";
                case FarewellReason.Unreachable: return "Personne ne répond à cette adresse. Vérifiez-la, et que la partie de votre ami est bien ouverte.";
                case FarewellReason.OutOfStep: return "Votre partie s'est décalée de celle des autres. Rejoignez-les à nouveau.";
                default: return "La partie s'est arrêtée. Vous gardez tout ce que vous avez gagné.";
            }
        }

        public static string For(OnlineProblem problem)
        {
            switch (problem)
            {
                case OnlineProblem.NotInThisVersion: return "Cette version du jeu ne contient pas le jeu en ligne. Installez-la depuis VYRA.";
                case OnlineProblem.NoService: return "Le service en ligne ne répond pas. Vérifiez votre connexion internet, puis réessayez.";
                case OnlineProblem.UnknownCode: return "Aucune partie ne porte ce code. Vérifiez-le avec votre ami.";
                case OnlineProblem.OtherVersion: return For(FarewellReason.OtherVersion);
                case OnlineProblem.Full: return For(FarewellReason.Full);
                case OnlineProblem.Kicked: return "Vous avez été exclu de cette partie.";
                case OnlineProblem.CannotOpen: return "Votre partie n'a pas pu s'ouvrir. Réessayez dans un instant.";
                case OnlineProblem.BadSave: return "Votre sauvegarde n'a pas pu être envoyée.";
                default: return "Impossible d'entrer dans cette partie. Essayez-en une autre.";
            }
        }

        /// <summary>« EPIC-AB3CD9 » en ligne, cinq lettres sur le réseau de la maison.</summary>
        public static string Code(Multiplayer shared) => shared.Room != null ? "EPIC-" + shared.Code : shared.Code;

        /// <summary>Nom de ce joueur dans la partie.</summary>
        public static string NameOf(PlayerId id) => Multiplayer.Current != null && Multiplayer.Current.Game.NameOf(id) is string name && name.Length > 0 ? name : "Un ami";

        /// <summary>« 1 joueur », « 3 joueurs ».</summary>
        public static string Players(int count) => count > 1 ? $"{count} joueurs" : "1 joueur";
    }
}
