using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;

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
            bool built = hardware.HasBuiltComputer;
            bool computerOn = profile.Space.TryGetDevice(PlayerProfile.PersonalComputerId, out DeviceState state) && state.IsRunning;
            bool Owns(bool unpacked) => ComputerBuild.BuildOrder.Where(category => category != ComponentCategory.GraphicsCard && category != ComponentCategory.Cables)
                .All(category => hardware.Items.Any(item => item.Product.Category == category && (!unpacked || item.Place == ItemPlace.Stored || item.Place == ItemPlace.Installed)));

            return new[]
            {
                new Objective("Allumez le vieil ordinateur", "Il est à droite de l'écran, sur le bureau. Visez ensuite l'écran pour l'utiliser.", built || computerOn || hardware.Items.Count > 0),
                new Objective("Commandez un PC en pièces", "Dans la boutique de l'ordinateur. Le Kit Récup contient tout ce qu'il faut.", built || Owns(false)),
                new Objective(hardware.CarriedCount > 0 ? "Déballez vos colis" : "Allez chercher vos colis",
                    hardware.CarriedCount > 0 ? "Posez-les sur l'établi, près de la fenêtre." : "Un livreur les dépose sur le parking, devant la maison.", built || Owns(true)),
                new Objective("Montez et démarrez votre PC", "Sur l'établi, une pièce après l'autre.", built),
                new Objective("Entraînez votre première IA", "Avec l'Atelier IA, sur l'un de vos ordinateurs.", profile.Lab.Models.Count > 0),
                new Objective("Mettez-la en ligne", "Publiée, elle rapporte de l'argent toutes les dix secondes.", profile.Lab.Models.Any(model => model.IsPublished || model.Earned.IsPositive)),
                new Objective("Atteignez le niveau 3", "Entraîner et publier des IA donne de l'expérience et débloque du matériel.", profile.Progress.Level >= 3),
                new Objective("Montez un PC de 30 TOPS", "Une meilleure carte graphique entraîne des IA plus grandes, plus vite.", hardware.Computer.IsRunning && hardware.Computer.Compute >= 30),
                new Objective("Rafraîchissez la chambre", "Un PC puissant chauffe et ralentit. L'application Énergie vend un ventilateur et un climatiseur.", profile.Energy.Owns(Equipment.Fan) || profile.Energy.Owns(Equipment.AirConditioner))
            };
        }
    }
}
