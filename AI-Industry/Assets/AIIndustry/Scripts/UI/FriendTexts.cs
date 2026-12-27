using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Phrases du jeu à plusieurs.</summary>
    internal static class FriendTexts
    {
        public static string For(FarewellReason reason)
        {
            switch (reason)
            {
                case FarewellReason.OtherVersion: return "Vous n'avez pas la même version du jeu. Mettez-la à jour tous les deux dans VYRA.";
                case FarewellReason.WrongCode: return "Ce code n'est pas le bon. Demandez-le à votre ami.";
                case FarewellReason.Full: return $"Cette partie est complète. Elle accueille {SharedGame.MaxPlayers} joueurs.";
                case FarewellReason.Kicked: return "Votre ami vous a retiré de sa partie.";
                case FarewellReason.Unreachable: return "Personne ne répond à cette adresse. Vérifiez-la, et que la partie de votre ami est bien ouverte.";
                case FarewellReason.OutOfStep: return "Votre partie s'est décalée de celle de votre ami. Rejoignez-le à nouveau.";
                default: return "Votre ami a fermé sa partie. Vous gardez tout ce que vous avez gagné.";
            }
        }

        /// <summary>« 1 joueur », « 3 joueurs ».</summary>
        public static string Players(int count) => count > 1 ? $"{count} joueurs" : "1 joueur";
    }
}
