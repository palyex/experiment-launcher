using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Cartes du jeu.</summary>
    public enum Region
    {
        Town = 0,
        Mountain,
        Islands,
        Japan
    }

    public sealed class RegionDefinition
    {
        public Region Region { get; internal set; }

        /// <summary>Local où l'on arrive.</summary>
        public Premises FirstPremises { get; internal set; }

        /// <summary>Local qu'il faut occuper pour partir vers cette région.</summary>
        public Premises RequiredPremises { get; internal set; }

        /// <summary>Version que l'IA doit avoir atteinte pour y partir.</summary>
        public int RequiredVersion { get; internal set; }

        /// <summary>Ce que paie celui qui part : la route, le terrain et son premier local là-bas.</summary>
        public Money Price { get; internal set; }

        /// <summary>Multiplie les prix des composants, des décors et des données : le joueur arrive avec tout son argent.</summary>
        public int PriceFactor { get; internal set; }

        /// <summary>Multiplie ce que rapporte l'IA. Plus petit que les prix : la vie y est vraiment plus chère.</summary>
        public double IncomeFactor { get; internal set; }

        /// <summary>Vrai si le froid refroidit les machines : ni ventilateur, ni climatiseur.</summary>
        public bool IsCold { get; internal set; }

        /// <summary>Température dehors par temps clair.</summary>
        public double Temperature { get; internal set; } = EnergyCatalog.OutsideTemperature;

        /// <summary>Vrai s'il y a la mer : on y achète des bateaux, amarrés devant chez soi.</summary>
        public bool HasSea { get; internal set; }

        /// <summary>Vrai si l'on y dirige une entreprise : chaque bâtiment a son atelier et ses bureaux, et l'on recrute sur place.</summary>
        public bool IsCompany { get; internal set; }

        /// <summary>Vrai si l'on y commande des PC à livrer.</summary>
        public bool HasOrders { get; internal set; }
    }

    /// <summary>Régions, dans l'ordre où l'on y part. Partir est une renaissance : on n'emporte que son argent, ses véhicules, son avatar et ses animaux.</summary>
    public static class RegionCatalog
    {
        private static readonly RegionDefinition[] Definitions =
        {
            new RegionDefinition { Region = Region.Town, FirstPremises = Premises.Bedroom, Price = Money.Zero, PriceFactor = 1, IncomeFactor = 1 },
            new RegionDefinition { Region = Region.Mountain, FirstPremises = Premises.SmallChalet, RequiredPremises = Premises.DataCenter, RequiredVersion = 20, Price = Money.FromEuros(2000000), PriceFactor = 10, IncomeFactor = 6, IsCold = true, HasOrders = true, Temperature = EnergyCatalog.ColdTemperature },
            new RegionDefinition { Region = Region.Islands, FirstPremises = Premises.SmallVilla, RequiredPremises = Premises.Observatory, RequiredVersion = 26, Price = Money.FromEuros(150000000), PriceFactor = 60, IncomeFactor = 30, HasOrders = true, HasSea = true, Temperature = 29 },
            new RegionDefinition { Region = Region.Japan, FirstPremises = Premises.GreatHouse, RequiredPremises = Premises.LagoonPalace, RequiredVersion = 30, Price = Money.FromEuros(10000000000), PriceFactor = 400, IncomeFactor = 170, HasOrders = true, IsCompany = true, Temperature = 17 }
        };

        public static IReadOnlyList<RegionDefinition> All => Definitions;
        public static RegionDefinition Get(Region region) => Definitions[(int)region];
        public static RegionDefinition Of(Premises premises) => Get(PremisesCatalog.Get(premises).Region);

        /// <summary>Région suivante, ou null.</summary>
        public static RegionDefinition Next(Region region) => (int)region + 1 < Definitions.Length ? Definitions[(int)region + 1] : null;
    }
}
