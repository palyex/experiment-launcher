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
                case RejectionReason.NoPower: return "Pas de courant. Vérifiez la multiprise et le tableau électrique.";
                case RejectionReason.UnknownItem: return "Il n'y a rien à prendre ici.";
                case RejectionReason.NotEnoughMoney: return "Vous n'avez pas assez d'argent.";
                case RejectionReason.NotAllowed: return "Vous n'avez pas le droit de faire ça ici.";

                case RejectionReason.TooManyParcels: return "Pas assez de place sur le parking. Ramassez d'abord vos colis.";
                case RejectionReason.HandsEmpty: return "Vous n'avez rien dans les mains.";
                case RejectionReason.InOtherHands: return "Quelqu'un d'autre s'en occupe en ce moment.";
                case RejectionReason.NoAccess: return "Ce joueur ne vous y a pas autorisé. Il peut le faire dans son application Accès.";
                case RejectionReason.MiniOnly: return "Ce client n'a la place que pour un mini PC.";
                case RejectionReason.SealedEdition: return "PC de série limitée : il est scellé. Il ne se démonte pas, ne se vend pas et reste chez vous.";
                case RejectionReason.NotAdmin: return "Réservé au panneau admin.";
                case RejectionReason.SeatTaken: return "Cette place est déjà prise.";
                case RejectionReason.HandsFull: return "Vous avez déjà les mains pleines. Posez ce que vous tenez.";
                case RejectionReason.NothingToThrow: return "Vous n'avez aucun carton vide à jeter.";
                case RejectionReason.OutsideSpace: return "Posez vos affaires chez vous, pas ici.";
                case RejectionReason.StorageFull: return "L'armoire est pleine. Renvoyez des pièces pour faire de la place.";

                case RejectionReason.ComputerRunning: return "Arrêtez le PC avant d'y toucher.";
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

                case RejectionReason.MissingPowerCord: return "Il manque le câble d'alimentation. Il s'achète dans la boutique.";
                case RejectionReason.MissingNetworkCable: return "Il manque le câble internet. Il s'achète dans la boutique.";
                case RejectionReason.CordUnplugged: return "Le PC n'est pas branché. Prenez le bout de ses câbles et visez une prise.";
                case RejectionReason.NoSocketInReach: return "Aucune prise à portée de ce câble. Rapprochez le PC ou prenez un câble plus long.";

                case RejectionReason.SocketTaken: return "Cette prise est déjà occupée. L'électricien peut en ajouter une, dans l'application Énergie.";
                case RejectionReason.WrongCable: return "Ce câble n'entre pas ici. L'électricité va au mur, internet à la box.";

                case RejectionReason.NoDisplay: return "Ce processeur n'affiche rien seul. Ajoutez une carte graphique.";
                case RejectionReason.CoolerTooWeak: return "Le refroidisseur est trop faible pour ce processeur.";
                case RejectionReason.PowerSupplyTooWeak: return "L'alimentation ne fournit pas assez de watts.";
                case RejectionReason.CableMissing: return "Il reste un câble à brancher.";

                case RejectionReason.NeedsForklift: return "Bien trop lourd pour vos bras. Prenez le chariot élévateur.";
                case RejectionReason.NoForklift: return "Il n'y a pas de chariot élévateur ici.";
                case RejectionReason.ForkliftLoaded: return "Posez d'abord le serveur.";
                case RejectionReason.WrongMachineKind: return "Montage impossible : " + Conflict(reason);
                case RejectionReason.DockFull: return "Le quai est plein. Déplacez un serveur avec le chariot élévateur.";
                case RejectionReason.GroundFloorOnly: return "Un serveur reste au rez-de-chaussée.";
                case RejectionReason.AiTooSmall: return "Votre IA n'est pas encore assez avancée pour ce local.";

                case RejectionReason.LevelTooLow: return "Votre niveau est trop bas pour ce matériel.";
                case RejectionReason.TooManyComputers: return "Toutes les prises de ce local ont déjà leur PC. Posez une multiprise, ou prenez un local plus grand.";
                case RejectionReason.StripInUse: return "Un PC est encore branché sur cette multiprise. Débranchez-le d'abord.";
                case RejectionReason.StripIsNotAPart: return "Une multiprise se pose par terre, près d'une prise murale.";
                case RejectionReason.LargestPremises: return "Vous avez déjà le plus grand local.";
                case RejectionReason.ElectricianBusy: return "L'électricien termine d'abord ses travaux en cours.";
                case RejectionReason.NoRoomForSocket: return "Toutes les prises possibles sont déjà posées.";
                case RejectionReason.PremisesMissing: return "Ce matériel demande un local plus grand.";

                case RejectionReason.InvalidName: return "Choisissez un nom de 1 à 24 lettres ou chiffres.";
                case RejectionReason.TrainingInProgress: return "La version en cours n'est pas terminée.";
                case RejectionReason.NothingToCancel: return "Aucun entraînement n'est en cours.";
                case RejectionReason.NoComputerRunning: return "Aucun ordinateur n'est allumé pour calculer.";
                case RejectionReason.NotEnoughAiMemory: return "Vos ordinateurs n'ont pas assez de mémoire pour cette version. Il faut une meilleure carte graphique ou plus de mémoire.";
                case RejectionReason.UnknownModel: return "Créez d'abord votre IA.";
                case RejectionReason.NothingToTest: return "Aucune version n'attend son test.";
                case RejectionReason.HighestPlan: return "Vous avez déjà la puissance maximale.";
                case RejectionReason.UnknownOffer: return "Ce client est déjà reparti.";
                case RejectionReason.ContractInProgress: return "Terminez d'abord votre contrat en cours.";
                case RejectionReason.NoContract: return "Vous n'avez aucun contrat en cours.";
                case RejectionReason.UnknownPlayer: return "Ce joueur n'est plus dans la partie.";
                case RejectionReason.CrateNotReady: return "La prochaine caisse n'est pas encore arrivée.";
                case RejectionReason.UnknownCode: return "Ce code n'existe pas. Vérifiez les lettres.";
                case RejectionReason.CodeAlreadyUsed: return "Vous avez déjà utilisé ce code.";
                case RejectionReason.UnknownVehicle: return "Vous n'avez pas ce véhicule.";
                case RejectionReason.RegionMissing: return "Ce matériel ne se vend pas encore ici. Il vous attend dans une autre région.";
                case RejectionReason.LastRegion: return "Vous habitez déjà la dernière région.";
                case RejectionReason.NoVehicleOut: return "Sortez d'abord un véhicule de votre parking.";
                case RejectionReason.VehicleFull: return "Le coffre est plein. Il vous faut un véhicule plus grand.";
                case RejectionReason.VehicleLoaded: return "Videz d'abord le coffre de votre véhicule.";
                case RejectionReason.TooManyListings: return "Vous avez déjà six annonces en ligne. Retirez-en une ou vendez un PC.";
                case RejectionReason.OrderTooWeak: return "Ce PC n'est pas assez puissant pour cette commande.";
                case RejectionReason.AlreadyOwned: return "Vous l'avez déjà.";
                case RejectionReason.UnknownEmployee: return "Cette personne ne travaille pas ici.";
                case RejectionReason.NoWorkshop: return "Il faut un atelier : l'observatoire et le palais du lagon en ont un.";
                case RejectionReason.TeamFull: return "Il n'y a plus de poste libre dans l'atelier.";
                case RejectionReason.TeamIncomplete: return "Il faut au moins un monteur et un livreur.";
                case RejectionReason.EmployeeBusy: return "Laissez-lui d'abord finir ce PC.";
                case RejectionReason.UnknownShowcase: return "Aucune vitrine ne peut se poser ici.";
                case RejectionReason.CarpenterBusy: return "Émile finit d'abord la vitrine en cours.";
                case RejectionReason.InstallFirst: return "Ce client vous fait entrer : posez d'abord le PC sur son bureau.";
                case RejectionReason.AlreadyConnected: return "Ce câble est déjà branché.";
                case RejectionReason.CablesMissing: return "Il reste des câbles à brancher avant de l'allumer.";
                case RejectionReason.BeingInstalled: return "Ce PC est déjà installé chez le client.";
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
                case RejectionReason.WrongMachineKind: return "les pièces de serveur, de PC et de mini PC ne se mélangent pas.";
                default: return "les pièces sont incompatibles.";
            }
        }

        public static bool IsMissingPart(RejectionReason reason) =>
            reason >= RejectionReason.MissingCase && reason <= RejectionReason.MissingPowerSupply
            || reason == RejectionReason.MissingPowerCord || reason == RejectionReason.MissingNetworkCable;
    }
}
