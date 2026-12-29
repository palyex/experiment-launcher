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
            IReadOnlyComputerBuild computer = hardware.Current?.Build;
            IReadOnlyAiModel model = profile.Lab.Model;
            bool built = hardware.HasBuiltComputer;
            int version = model?.Version ?? 0;
            ComponentCategory[] needed = ComputerBuild.BuildOrder.Where(category => !HardwareQueries.IsOptional(category)).ToArray();
            ComponentCategory[] missing = needed.Where(category => hardware.Items.All(item => item.Product.Category != category)).ToArray();
            bool onlyCords = missing.Length > 0 && missing.All(ComputerBuild.IsCord);
            bool atHome = hardware.Items.All(item => item.Place != ItemPlace.InTransit && item.Place != ItemPlace.Parcel);
            bool interior = computer != null && computer.FindFaults().All(fault => fault == RejectionReason.MissingPowerCord || fault == RejectionReason.MissingNetworkCable || fault == RejectionReason.CordUnplugged);

            PremisesDefinition home = PremisesCatalog.Get(profile.Progress.Premises);
            Objective[] start =
            {
                new Objective(onlyCords ? "Commandez les câbles" : "Commandez un PC en pièces",
                    onlyCords ? "Il faut un câble d'alimentation et un câble internet pour brancher le PC." : "Allumez l'ordinateur du bureau et ouvrez la boutique Vis & Puces. Prenez un kit, un câble d'alimentation et un câble internet.", built || missing.Length == 0),
                new Objective("Allez chercher vos colis", "Un livreur les dépose sur le parking, devant chez vous.", built || missing.Length == 0 && atHome),
                new Objective(hardware.CarriedCount > 0 ? "Posez vos cartons chez vous" : "Ouvrez vos cartons",
                    hardware.CarriedCount > 0 ? "Visez le sol, là où vous voulez monter votre PC." : "Ouvrez d'abord celui du boîtier et posez-le par terre.", built || missing.Length == 0 && atHome && hardware.CarriedCount == 0 && computer != null),
                new Objective("Montez votre PC", "Ouvrez les autres cartons et visez le boîtier avec chaque pièce. Commencez par l'alimentation et la carte mère.", built || interior),
                new Objective("Branchez et démarrez le PC", "Fixez un câble au PC, puis visez une prise murale avec l'autre bout. Même chose avec la box internet, près de la porte.", built),
                new Objective("Créez votre IA", "Dans l'Atelier IA, sur l'ordinateur du bureau.", model != null),
                new Objective("Sortez la version 1", "Entraînez-la, puis faites-lui passer son test. Vous gagnez de l'argent chaque seconde.", version >= 1),
                new Objective("Jetez vos cartons vides", "Pliez-les, prenez-en plusieurs, et portez-les au bac devant chez vous.", built && hardware.EmptyBoxes.Count == 0),
                new Objective("Livrez votre premier contrat", "Des clients vous attendent dans l'application Clients. Gardez vos PC allumés jusqu'à la livraison.", profile.Clients.Delivered > 0)
            };
            return start.Concat(home.Region == Region.Japan ? InJapan(profile, home) : home.Region == Region.Islands ? InIslands(profile, home) : home.Region == Region.Mountain ? InMountain(profile, home) : InTown(profile, home)).ToArray();
        }

        private static IEnumerable<Objective> InTown(IReadOnlyPlayerProfile profile, PremisesDefinition home)
        {
            IReadOnlyPlayerHardware hardware = profile.Hardware;
            int version = profile.Lab.Model?.Version ?? 0;
            RegionDefinition mountain = RegionCatalog.Get(Region.Mountain);
            return new[]
            {
                new Objective("Atteignez la version 4", "Chaque version dure plus longtemps et demande plus de mémoire. Il faudra une carte graphique.", version >= 4),
                new Objective("Montez un PC de 30 TOPS", "Plus votre PC est puissant, plus vous gagnez par minute.", hardware.Computers.Any(item => item.Build.IsRunning && item.Build.Compute >= 30)),
                new Objective("Offrez-vous un véhicule", "L'application Véhicules les vend dès le niveau 3. Il vous attendra sur sa place, devant chez vous.", profile.Garage.Vehicles.Count > 0),
                new Objective("Changez de tenue", "Suivez la rue jusqu'à l'avenue, derrière les maisons : le magasin Fil Rouge habille votre personnage.", IsDressed(profile.Avatar)),
                new Objective("Rafraîchissez la pièce", "Un PC puissant chauffe et ralentit. L'application Énergie vend un ventilateur et un climatiseur.", profile.Energy.Owns(Equipment.Fan) || profile.Energy.Owns(Equipment.AirConditioner)),
                new Objective("Faites tourner deux PC", "Ils travaillent ensemble pour votre IA. Une prise par PC : l'électricien peut en ajouter.", hardware.Computers.Count(item => item.Build.IsRunning) >= 2 || home.Tier > 0),
                new Objective("Atteignez la version 8", "Regardez dans la boutique ce que votre niveau a débloqué.", version >= 8),
                new Objective("Emménagez dans le garage", "L'application Immobilier vend des locaux plus grands : plus de prises, plus de puissance, de nouveaux composants.", home.Tier > 0),
                new Objective("Emménagez dans l'entrepôt", $"Il faut {PremisesCatalog.Get(Premises.Warehouse).Price} et une IA en version {PremisesCatalog.Get(Premises.Warehouse).RequiredVersion}. Serveurs en bas, PC à l'étage.", home.Tier > 1),
                new Objective("Faites venir votre première baie", "Rayon Serveurs de la boutique. Elle arrive sur le quai, et le chariot élévateur la met à sa place.", hardware.Computers.Any(item => item.Build.IsServer)),
                new Objective("Démarrez un serveur", "Il se monte pièce par pièce, comme un PC, puis se branche au mur du fond.", hardware.Computers.Any(item => item.Build.IsServer && item.Build.IsRunning)),
                new Objective("Ouvrez votre centre de données", $"Il faut {PremisesCatalog.Get(Premises.DataCenter).Price} et une IA en version {PremisesCatalog.Get(Premises.DataCenter).RequiredVersion}.", home.Tier > 2),
                new Objective("Partez à la montagne", $"Application Région : il faut {mountain.Price} et une IA en version {mountain.RequiredVersion}. Vous gardez argent, véhicules, avatar et animaux.", false)
            };
        }

        private static IEnumerable<Objective> InMountain(IReadOnlyPlayerProfile profile, PremisesDefinition home)
        {
            IReadOnlyPlayerHardware hardware = profile.Hardware;
            PremisesDefinition large = PremisesCatalog.Get(Premises.LargeChalet), refuge = PremisesCatalog.Get(Premises.Refuge), top = PremisesCatalog.Get(Premises.Observatory);
            RegionDefinition islands = RegionCatalog.Get(Region.Islands);
            bool sells = profile.Orders.Delivered > 0;
            return new[]
            {
                new Objective("Acceptez une commande de PC", "Application Clients, onglet PC à livrer : les habitants de Valcime disent ce qu'il leur faut.", sells || profile.Orders.All.Any(order => order.IsAccepted)),
                new Objective("Chargez le PC dans votre véhicule", "Ouvrez le coffre, puis posez-le dedans. Pas de véhicule assez grand ? L'application Véhicules vend un tout-terrain.", sells || hardware.Computers.Any(item => item.IsLoaded)),
                new Objective("Livrez votre premier PC", "Descendez la route jusqu'au village : un faisceau orange signale la porte du client. Roulez doucement, le PC craint les chocs.", sells),
                new Objective("Emménagez dans le grand chalet", $"Il faut {large.Price} et une IA en version {large.RequiredVersion}.", home.Tier >= large.Tier),
                new Objective("Livrez cinq PC", "Plus votre niveau monte, plus les commandes paient.", profile.Orders.Delivered >= 5),
                new Objective("Emménagez dans le refuge des cimes", $"Il faut {refuge.Price} et une IA en version {refuge.RequiredVersion}. Serveurs en bas, PC à l'étage.", home.Tier >= refuge.Tier),
                new Objective("Démarrez un serveur", "Il se monte pièce par pièce, comme un PC, puis se branche au mur du fond.", hardware.Computers.Any(item => item.Build.IsServer && item.Build.IsRunning)),
                new Objective("Ouvrez l'observatoire", $"Il faut {top.Price} et une IA en version {top.RequiredVersion}.", home.Tier >= top.Tier),
                new Objective("Partez aux îles", $"Application Région : il faut {islands.Price} et une IA en version {islands.RequiredVersion}. Vous gardez argent, véhicules, avatar et animaux.", false)
            };
        }

        private static IEnumerable<Objective> InIslands(IReadOnlyPlayerProfile profile, PremisesDefinition home)
        {
            IReadOnlyPlayerHardware hardware = profile.Hardware;
            IReadOnlyPlayerOrders orders = profile.Orders;
            PremisesDefinition large = PremisesCatalog.Get(Premises.LargeVilla), marina = PremisesCatalog.Get(Premises.Marina), palace = PremisesCatalog.Get(Premises.LagoonPalace);
            RegionDefinition japan = RegionCatalog.Get(Region.Japan);
            bool sells = orders.Delivered > 0;
            return new[]
            {
                new Objective("Achetez un bateau", "Application Véhicules : la barque suffit pour commencer. Elle vous attend à votre ponton.", profile.Garage.Vehicles.Any(vehicle => vehicle.Definition.IsBoat)),
                new Objective("Acceptez une commande de PC", "Application Clients, onglet PC à livrer. Certains habitants n'ont la place que pour un mini PC.", sells || orders.All.Any(order => order.IsAccepted)),
                new Objective("Montez un mini PC", "Rayon Mini PC de la boutique. Trois fois plus petit qu'un PC, et il prend une seule place à bord.", hardware.Computers.Any(item => item.Build.IsMini && item.Build.FindFaults().All(fault => fault == RejectionReason.MissingPowerCord || fault == RejectionReason.MissingNetworkCable || fault == RejectionReason.CordUnplugged))),
                new Objective("Installez un PC chez un client", "Posez le PC à bord, suivez la flèche et accostez à son île. Sonnez, entrez, posez le PC, branchez ses trois câbles, puis allumez-le.", sells),
                new Objective("Faites une tournée de trois livraisons", "Livrez un client après l'autre sans attendre : le pourboire grossit à chaque fois.", orders.Tour >= 3 || orders.Delivered >= 8),
                new Objective("Rafraîchissez la villa", "Il fait chaud ici. L'application Énergie vend un climatiseur.", profile.Energy.Owns(Equipment.AirConditioner)),
                new Objective("Emménagez dans la grande villa", $"Il faut {large.Price} et une IA en version {large.RequiredVersion}.", home.Tier >= large.Tier),
                new Objective("Obtenez 4,5 étoiles", "Douze avis au moins. Un PC intact et livré vite vaut toujours cinq étoiles.", orders.Reviews >= 12 && orders.Rating >= 4.5),
                new Objective("Emménagez à la marina", $"Il faut {marina.Price} et une IA en version {marina.RequiredVersion}. Serveurs en bas, PC à l'étage.", home.Tier >= marina.Tier),
                new Objective("Démarrez un serveur", "Il se monte pièce par pièce, comme un PC, puis se branche au mur du fond.", hardware.Computers.Any(item => item.Build.IsServer && item.Build.IsRunning)),
                new Objective("Ouvrez le palais du lagon", $"Il faut {palace.Price} et une IA en version {palace.RequiredVersion}.", home.Tier >= palace.Tier),
                new Objective("Partez au Japon", $"Application Région : il faut {japan.Price} et une IA en version {japan.RequiredVersion}. Une entreprise entière vous y attend.", false)
            };
        }

        private static IEnumerable<Objective> InJapan(IReadOnlyPlayerProfile profile, PremisesDefinition home)
        {
            IReadOnlyPlayerStaff staff = profile.Staff;
            PremisesDefinition castle = PremisesCatalog.Get(Premises.CastleOffice), factory = PremisesCatalog.Get(Premises.RobotFactory), tower = PremisesCatalog.Get(Premises.SkyTower);
            int Count(StaffRole role) => staff.Team.Count(item => item.Definition.Role == role);
            return new[]
            {
                new Objective("Livrez votre premier PC", "Application Clients, onglet PC à livrer : les commerçants d'Asagiri vous attendent.", profile.Orders.Delivered > 0 || staff.Sold > 0),
                new Objective("Recrutez un monteur et un livreur", "Application Équipe : ils fabriquent et livrent les PC à votre place.", Count(StaffRole.Builder) > 0 && Count(StaffRole.Courier) > 0),
                new Objective("Laissez l'équipe prendre les commandes", "Le bouton est en haut de l'application Équipe. L'entreprise tourne alors toute seule.", staff.TakesOrders),
                new Objective("Embauchez un commercial", "Il amène plus de clients, et chaque vente rapporte davantage.", Count(StaffRole.Seller) > 0),
                new Objective("Embauchez un ingénieur", "Il améliore votre IA : elle gagne plus chaque seconde.", Count(StaffRole.Engineer) > 0),
                new Objective("Emménagez dans le château des machines", $"Il faut {castle.Price} et une IA en version {castle.RequiredVersion}.", home.Tier >= castle.Tier),
                new Objective("Vendez vingt PC avec l'entreprise", "Plus l'équipe est grande et rapide, plus les ventes s'enchaînent.", staff.Sold >= 20),
                new Objective("Ouvrez l'usine Hikari", $"Il faut {factory.Price} et une IA en version {factory.RequiredVersion}. Serveurs en bas, bureaux à l'étage.", home.Tier >= factory.Tier),
                new Objective("Dirigez dix personnes", "Tous métiers confondus. Vos bureaux se remplissent.", staff.Team.Count >= 10),
                new Objective("Installez-vous dans la tour Asagiri", $"Il faut {tower.Price} et une IA en version {tower.RequiredVersion}.", home.Tier >= tower.Tier)
            };
        }

        private static bool IsDressed(IReadOnlyPlayerAvatar avatar) => ((AvatarSlot[])System.Enum.GetValues(typeof(AvatarSlot))).Any(slot => avatar.Current(slot) != AvatarCatalog.Default(slot));
    }
}
