using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Locaux du jeu, du plus petit au plus grand.</summary>
    public enum Premises
    {
        Bedroom = 0,
        Garage,
        Warehouse,
        DataCenter,
        SmallChalet,
        LargeChalet,
        Refuge,
        Observatory
    }

    /// <summary>Ce que vaut un local : son prix, son installation électrique et la façon dont il chauffe.</summary>
    public sealed class PremisesDefinition
    {
        public Premises Premises { get; internal set; }
        public Region Region { get; internal set; }

        /// <summary>Taille du local dans sa région, à partir de 0. Un composant demande une taille, quelle que soit la région.</summary>
        public int Tier { get; internal set; }
        /// <summary>Température dehors, celle que prend le local quand rien ne tourne.</summary>
        public double OutsideTemperature => RegionCatalog.Get(Region).IsCold ? EnergyCatalog.ColdTemperature : EnergyCatalog.OutsideTemperature;
        public Money Price { get; internal set; }

        /// <summary>Version que l'IA doit avoir atteinte pour y emménager.</summary>
        public int RequiredVersion { get; internal set; }

        /// <summary>Vrai si l'on y monte des serveurs : quai au rez-de-chaussée, chariot élévateur, et étage pour les PC.</summary>
        public bool HasServers { get; internal set; }

        /// <summary>Vrai s'il a un atelier où une équipe monte des PC.</summary>
        public bool HasWorkshop { get; internal set; }

        /// <summary>Puissance de chaque installation électrique, en watts. La première est fournie.</summary>
        public IReadOnlyList<int> Capacities { get; internal set; }
        public IReadOnlyList<Money> PlanPrices { get; internal set; }

        /// <summary>Prix de la première prise ajoutée ; chaque suivante coûte une fois ce prix de plus.</summary>
        public Money SocketPrice { get; internal set; }

        /// <summary>Degrés gagnés par watt dégagé, porte fermée. Un grand volume chauffe moins vite.</summary>
        public double DegreesPerWatt { get; internal set; }

        public Money FanPrice { get; internal set; }
        public int FanWatts { get; internal set; }

        /// <summary>Nombre de climatiseurs qu'on peut y installer. -1 : le froid du dehors suffit, il n'y a même pas de ventilateur.</summary>
        public int AirConditioners { get; internal set; }
        public Money AirConditionerPrice { get; internal set; }
        public int AirConditionerWatts { get; internal set; }

        /// <summary>Chaleur que chaque climatiseur rejette dehors, en watts.</summary>
        public int AirConditionerCooling { get; internal set; }
    }

    /// <summary>Tous les locaux, dans l'ordre où l'on déménage. Tout leur équilibrage est ici.</summary>
    public static class PremisesCatalog
    {
        private static readonly PremisesDefinition[] Definitions =
        {
            new PremisesDefinition
            {
                Premises = Premises.Bedroom, Price = Money.Zero, Capacities = new[] { 600, 1200, 2400 }, PlanPrices = Euros(0, 250, 900), SocketPrice = Money.FromEuros(120), DegreesPerWatt = 0.03,
                FanPrice = Money.FromEuros(45), FanWatts = 45, AirConditioners = 1, AirConditionerPrice = Money.FromEuros(390), AirConditionerWatts = 450, AirConditionerCooling = 900
            },
            new PremisesDefinition
            {
                Premises = Premises.Garage, Tier = 1, Price = Money.FromEuros(6000), Capacities = new[] { 2400, 4000, 6500 }, PlanPrices = Euros(0, 1500, 4000), SocketPrice = Money.FromEuros(600), DegreesPerWatt = 0.012,
                FanPrice = Money.FromEuros(220), FanWatts = 90, AirConditioners = 2, AirConditionerPrice = Money.FromEuros(1400), AirConditionerWatts = 700, AirConditionerCooling = 1900
            },
            new PremisesDefinition
            {
                Premises = Premises.Warehouse, Tier = 2, Price = Money.FromEuros(90000), RequiredVersion = 10, HasServers = true, Capacities = new[] { 9000, 18000, 30000 }, PlanPrices = Euros(0, 18000, 48000), SocketPrice = Money.FromEuros(3500), DegreesPerWatt = 0.003,
                FanPrice = Money.FromEuros(1800), FanWatts = 260, AirConditioners = 3, AirConditionerPrice = Money.FromEuros(14000), AirConditionerWatts = 1600, AirConditionerCooling = 6500
            },
            new PremisesDefinition
            {
                Premises = Premises.DataCenter, Tier = 3, Price = Money.FromEuros(900000), RequiredVersion = 16, HasServers = true, Capacities = new[] { 28000, 60000, 110000 }, PlanPrices = Euros(0, 120000, 320000), SocketPrice = Money.FromEuros(14000), DegreesPerWatt = 0.0013,
                FanPrice = Money.FromEuros(9000), FanWatts = 600, AirConditioners = 3, AirConditionerPrice = Money.FromEuros(75000), AirConditionerWatts = 3600, AirConditionerCooling = 24000
            },
            new PremisesDefinition
            {
                Premises = Premises.SmallChalet, Region = Region.Mountain, Price = Money.FromEuros(250000), Capacities = new[] { 1500, 3000, 5000 }, PlanPrices = Euros(0, 12000, 38000), SocketPrice = Money.FromEuros(2500), DegreesPerWatt = 0.0004, AirConditioners = -1
            },
            new PremisesDefinition
            {
                Premises = Premises.LargeChalet, Region = Region.Mountain, Tier = 1, Price = Money.FromEuros(900000), RequiredVersion = 5, Capacities = new[] { 6000, 10000, 16000 }, PlanPrices = Euros(0, 60000, 160000), SocketPrice = Money.FromEuros(12000), DegreesPerWatt = 0.0003, AirConditioners = -1
            },
            new PremisesDefinition
            {
                Premises = Premises.Refuge, Region = Region.Mountain, Tier = 2, Price = Money.FromEuros(7500000), RequiredVersion = 12, HasServers = true, Capacities = new[] { 18000, 36000, 60000 }, PlanPrices = Euros(0, 400000, 1100000), SocketPrice = Money.FromEuros(60000), DegreesPerWatt = 0.0001, AirConditioners = -1
            },
            new PremisesDefinition
            {
                Premises = Premises.Observatory, Region = Region.Mountain, Tier = 3, Price = Money.FromEuros(50000000), RequiredVersion = 20, HasServers = true, HasWorkshop = true, Capacities = new[] { 60000, 120000, 220000 }, PlanPrices = Euros(0, 2500000, 7000000), SocketPrice = Money.FromEuros(250000), DegreesPerWatt = 0.00005, AirConditioners = -1
            }
        };

        public static IReadOnlyList<PremisesDefinition> All => Definitions;
        public static PremisesDefinition Get(Premises premises) => Definitions[(int)premises];

        /// <summary>Locaux d'une région, du plus petit au plus grand.</summary>
        public static IEnumerable<PremisesDefinition> In(Region region) => System.Array.FindAll(Definitions, item => item.Region == region);

        /// <summary>Local suivant de la même région, ou null si le joueur est déjà dans le plus grand.</summary>
        public static PremisesDefinition Next(Premises premises) => System.Array.Find(Definitions, item => item.Region == Get(premises).Region && item.Tier == Get(premises).Tier + 1);

        /// <summary>Local d'une région qui a la même taille que celui-ci.</summary>
        public static Premises Equivalent(Premises premises, Region region) => System.Array.Find(Definitions, item => item.Region == region && item.Tier == Get(premises).Tier).Premises;

        /// <summary>Vrai si ce local est au moins aussi grand que « required », dans n'importe quelle région.</summary>
        public static bool Reaches(Premises premises, Premises required) => Get(premises).Tier >= Get(required).Tier;

        private static Money[] Euros(params int[] prices) => System.Array.ConvertAll(prices, price => Money.FromEuros(price));
    }

    /// <summary>Un local tel qu'il existe dans la partie : ses appareils, ses dimensions et ses prises.</summary>
    public sealed class PremisesSite
    {
        public PremisesSite(Premises premises, IReadOnlyList<DeviceDefinition> devices, SpaceLayout layout)
        {
            Premises = premises;
            Devices = devices;
            Layout = layout;
        }

        public Premises Premises { get; }
        public IReadOnlyList<DeviceDefinition> Devices { get; }
        public SpaceLayout Layout { get; }
    }
}
