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

                case RejectionReason.TooManyParcels: return "Il n'y a plus de place sur le parking. Déballez d'abord un colis.";
                case RejectionReason.HandsFull: return "Vous avez déjà un objet en main. Rangez-le dans l'armoire ou montez-le sur l'établi.";
                case RejectionReason.HandsEmpty: return "Vous n'avez rien en main.";
                case RejectionReason.StorageFull: return "L'armoire est pleine.";

                case RejectionReason.ComputerRunning: return "Arrêtez la machine avant d'y toucher.";
                case RejectionReason.SlotTaken: return "Une pièce occupe déjà cette place. Retirez-la d'abord.";
                case RejectionReason.BlockedByAnotherPart: return "Retirez d'abord ce qui est monté dessus.";
                case RejectionReason.NothingToConnect: return "Il n'y a aucun câble à brancher.";
                case RejectionReason.MotherboardTooLarge:
                case RejectionReason.WrongSocket:
                case RejectionReason.WrongMemory:
                case RejectionReason.CardTooLong: return "Montage impossible : " + Conflict(reason);

                case RejectionReason.MissingCase: return "Il faut d'abord un boîtier.";
                case RejectionReason.MissingMotherboard: return "Il manque la carte mère.";
                case RejectionReason.MissingProcessor: return "Il manque le processeur.";
                case RejectionReason.MissingCooler: return "Il manque le refroidisseur du processeur.";
                case RejectionReason.MissingMemory: return "Il manque la mémoire.";
                case RejectionReason.MissingStorage: return "Il manque le stockage.";
                case RejectionReason.MissingPowerSupply: return "Il manque l'alimentation.";

                case RejectionReason.NoDisplay: return "Ce processeur n'affiche rien seul. Ajoutez une carte graphique.";
                case RejectionReason.CoolerTooWeak: return "Le refroidisseur est trop faible pour ce processeur.";
                case RejectionReason.PowerSupplyTooWeak: return "L'alimentation ne fournit pas assez de watts.";
                case RejectionReason.CableMissing: return "Il reste un câble à brancher, à côté de l'alimentation.";
                default: return "Action impossible.";
            }
        }

        /// <summary>Incompatibilité entre deux pièces, à placer en fin de phrase.</summary>
        public static string Conflict(RejectionReason reason)
        {
            switch (reason)
            {
                case RejectionReason.MotherboardTooLarge: return "la carte mère est trop grande pour le boîtier.";
                case RejectionReason.WrongSocket: return "le processeur et la carte mère n'ont pas le même support.";
                case RejectionReason.WrongMemory: return "la mémoire et la carte mère ne sont pas de la même génération.";
                case RejectionReason.CardTooLong: return "la carte graphique est trop longue pour le boîtier.";
                default: return "les pièces sont incompatibles.";
            }
        }

        public static bool IsMissingPart(RejectionReason reason) =>
            reason >= RejectionReason.MissingCase && reason <= RejectionReason.MissingPowerSupply;
    }
}
