using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;

namespace AIIndustry.UI
{
    internal readonly struct Objective
    {
        public Objective(string title, string detail, bool isDone)
        {
            Title = title;
            Detail = detail;
            IsDone = isDone;
        }

        public string Title { get; }
        public string Detail { get; }
        public bool IsDone { get; }
    }

    /// <summary>Premiers pas du joueur, déduits de l'état de la partie : rien n'est enregistré à part.</summary>
    internal static class Objectives
    {
        public static IReadOnlyList<Objective> For(IReadOnlyPlayerProfile profile)
        {
            IReadOnlyPlayerHardware hardware = profile.Hardware;
            IReadOnlyComputerBuild computer = hardware.Computer;
            IReadOnlyAiModel model = profile.Lab.Model;
            bool built = hardware.HasBuiltComputer;
            int version = model?.Version ?? 0;
            ComponentCategory[] needed = ComputerBuild.BuildOrder.Where(category => !HardwareQueries.IsOptional(category)).ToArray();
            ComponentCategory[] missing = needed.Where(category => hardware.Items.All(item => item.Product.Category != category)).ToArray();
            bool onlyCords = missing.Length > 0 && missing.All(ComputerBuild.IsCord);
            bool atHome = hardware.Items.All(item => item.Place != ItemPlace.InTransit && item.Place != ItemPlace.Parcel);
            bool interior = computer.FindFaults().All(fault => fault == RejectionReason.MissingPowerCord || fault == RejectionReason.MissingNetworkCable || fault == RejectionReason.CordUnplugged);

            return new[]
            {
                new Objective(onlyCords ? "Commandez les câbles" : "Commandez un PC en pièces",
                    onlyCords ? "Il faut un câble d'alimentation et un câble internet pour brancher le PC." : "Touche B, puis la boutique Vis & Puces. Prenez un kit, un câble d'alimentation et un câble internet.", built || missing.Length == 0),
                new Objective("Allez chercher vos colis", "Un livreur les dépose sur le parking, devant la maison.", built || missing.Length == 0 && atHome),
                new Objective(hardware.CarriedCount > 0 ? "Posez vos cartons chez vous" : "Ouvrez vos cartons",
                    hardware.CarriedCount > 0 ? "Visez le sol, là où vous voulez monter votre PC." : "Ouvrez d'abord celui du boîtier et posez-le par terre.", built || missing.Length == 0 && atHome && hardware.CarriedCount == 0 && computer.Installed(ComponentCategory.Case) != null),
                new Objective("Montez votre PC", "Ouvrez les autres cartons et visez le boîtier avec chaque pièce. Commencez par l'alimentation et la carte mère.", built || interior),
                new Objective("Branchez et démarrez le PC", "Un câble va à une prise murale, l'autre à la box internet, près de la porte.", built),
                new Objective("Créez votre IA", "Dans l'Atelier IA, sur votre PC ou votre tablette.", model != null),
                new Objective("Sortez la version 1", "Entraînez-la, puis faites-lui passer son test. Vous gagnez de l'argent chaque seconde.", version >= 1),
                new Objective("Jetez vos cartons vides", "Pliez-les, prenez-en plusieurs, et portez-les au bac devant la maison.", built && hardware.EmptyBoxes.Count == 0),
                new Objective("Atteignez la version 4", "Chaque version dure plus longtemps et demande plus de mémoire. Il faudra une carte graphique.", version >= 4),
                new Objective("Montez un PC de 30 TOPS", "Plus votre PC est puissant, plus vous gagnez par minute.", computer.IsRunning && computer.Compute >= 30),
                new Objective("Rafraîchissez la chambre", "Un PC puissant chauffe et ralentit. L'application Énergie vend un ventilateur et un climatiseur.", profile.Energy.Owns(Equipment.Fan) || profile.Energy.Owns(Equipment.AirConditioner)),
                new Objective("Atteignez la version 8", "Regardez dans la boutique ce que votre niveau a débloqué.", version >= 8)
            };
        }
    }
}
