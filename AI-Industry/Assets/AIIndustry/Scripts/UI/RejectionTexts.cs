using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Traduit une raison de refus en phrase utile au joueur.</summary>
    internal static class RejectionTexts
    {
        public static string For(RejectionReason reason)
        {
            switch (reason)
            {
                case RejectionReason.NoPower: return "Pas de courant. Allumez d'abord la multiprise.";
                case RejectionReason.NotEnoughMoney: return "Vous n'avez pas assez d'argent.";
                case RejectionReason.NotAllowed: return "Vous n'avez pas le droit de faire ça ici.";
                default: return "Action impossible.";
            }
        }
    }
}
