using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Locaux du jeu, du plus petit au plus grand.</summary>
    public enum Premises
    {
        Bedroom = 0,
        Garage,
        Warehouse,
        DataCenter
    }

    /// <summary>Ce que vaut un local : son prix, son installation électrique et la façon dont il chauffe.</summary>
    public sealed class PremisesDefinition
    {
        public Premises Premises { get; internal set; }
        public Money Price { get; internal set; }

        /// <summary>Puissance de chaque installation électrique, en watts. La première est fournie.</summary>
        public IReadOnlyList<int> Capacities { get; internal set; }
        public IReadOnlyList<Money> PlanPrices { get; internal set; }

        /// <summary>Prix de la première prise ajoutée ; chaque suivante coûte une fois ce prix de plus.</summary>
        public Money SocketPrice { get; internal set; }

        /// <summary>Degrés gagnés par watt dégagé, porte fermée. Un grand volume chauffe moins vite.</summary>
        public double DegreesPerWatt { get; internal set; }

        public Money FanPrice { get; internal set; }
        public int FanWatts { get; internal set; }

        /// <summary>Nombre de climatiseurs qu'on peut y installer.</summary>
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
                Premises = Premises.Garage, Price = Money.FromEuros(6000), Capacities = new[] { 2400, 4000, 6500 }, PlanPrices = Euros(0, 1500, 4000), SocketPrice = Money.FromEuros(600), DegreesPerWatt = 0.012,
                FanPrice = Money.FromEuros(220), FanWatts = 90, AirConditioners = 2, AirConditionerPrice = Money.FromEuros(1400), AirConditionerWatts = 700, AirConditionerCooling = 1900
            },
            new PremisesDefinition
            {
                Premises = Premises.Warehouse, Price = Money.FromEuros(48000), Capacities = new[] { 7000, 12000, 18000 }, PlanPrices = Euros(0, 9000, 22000), SocketPrice = Money.FromEuros(2500), DegreesPerWatt = 0.005,
                FanPrice = Money.FromEuros(1200), FanWatts = 260, AirConditioners = 3, AirConditionerPrice = Money.FromEuros(7500), AirConditionerWatts = 1300, AirConditionerCooling = 3800
            },
            new PremisesDefinition
            {
                Premises = Premises.DataCenter, Price = Money.FromEuros(240000), Capacities = new[] { 16000, 30000, 48000 }, PlanPrices = Euros(0, 45000, 110000), SocketPrice = Money.FromEuros(9000), DegreesPerWatt = 0.0028,
                FanPrice = Money.FromEuros(5000), FanWatts = 600, AirConditioners = 3, AirConditionerPrice = Money.FromEuros(32000), AirConditionerWatts = 2600, AirConditionerCooling = 9000
            }
        };

        public static IReadOnlyList<PremisesDefinition> All => Definitions;
        public static PremisesDefinition Get(Premises premises) => Definitions[(int)premises];

        /// <summary>Local suivant, ou null si le joueur est déjà dans le plus grand.</summary>
        public static PremisesDefinition Next(Premises premises) => (int)premises + 1 < Definitions.Length ? Definitions[(int)premises + 1] : null;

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
