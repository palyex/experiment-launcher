using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// Tous les produits de la boutique, dans l'ordre d'affichage. Marques et modèles inventés.
    /// L'identifiant est écrit dans les sauvegardes : on peut changer un prix, jamais un identifiant.
    /// </summary>
    public static class ProductCatalog
    {
        /// <summary>Carte mère, ventilateurs et ports : consommation de base d'une machine.</summary>
        public const int BaseWatts = 60;

        private static readonly ProductDefinition[] Products =
        {
            new ProductDefinition { Id = "boitier-recup", Name = "Kolm Récup", Category = ComponentCategory.Case, Price = Money.FromEuros(12), Format = BoardFormat.Compact, LengthMm = 200 },
            new ProductDefinition { Id = "boitier-compact", Name = "Kolm Mini", Category = ComponentCategory.Case, Price = Money.FromEuros(45), Format = BoardFormat.Compact, LengthMm = 250 },
            new ProductDefinition { Id = "boitier-air", Name = "Kolm Air", Category = ComponentCategory.Case, Price = Money.FromEuros(65), Format = BoardFormat.Compact, LengthMm = 280, RequiredLevel = 2 },
            new ProductDefinition { Id = "boitier-standard", Name = "Kolm Tour", Category = ComponentCategory.Case, Price = Money.FromEuros(79), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 2 },
            new ProductDefinition { Id = "boitier-vision", Name = "Kolm Vision", Category = ComponentCategory.Case, Price = Money.FromEuros(149), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 4 },
            new ProductDefinition { Id = "boitier-titan", Name = "Kolm Titan", Category = ComponentCategory.Case, Price = Money.FromEuros(249), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 6 },
            new ProductDefinition { Id = "boitier-monolithe", Name = "Kolm Monolithe", Category = ComponentCategory.Case, Price = Money.FromEuros(590), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 9, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "carte-mere-a3", Name = "Vireo A3", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(25), Format = BoardFormat.Compact, Socket = "A3", MemoryType = "DDR3" },
            new ProductDefinition { Id = "carte-mere-a4", Name = "Vireo A4-M", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(69), Format = BoardFormat.Compact, Socket = "A4", MemoryType = "DDR4" },
            new ProductDefinition { Id = "carte-mere-a4-plus", Name = "Vireo A4+", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(99), Format = BoardFormat.Standard, Socket = "A4", MemoryType = "DDR4", RequiredLevel = 2 },
            new ProductDefinition { Id = "carte-mere-b5", Name = "Vireo B5 Pro", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(149), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 3 },
            new ProductDefinition { Id = "carte-mere-b5-ultra", Name = "Vireo B5 Ultra", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(289), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 6 },
            new ProductDefinition { Id = "carte-mere-c6", Name = "Vireo C6 Station", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(690), Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5", RequiredLevel = 9, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "processeur-2", Name = "Nivor 2", Category = ComponentCategory.Processor, Price = Money.FromEuros(15), Socket = "A3", WattsUsed = 45, Compute = 1, HasGraphics = true },
            new ProductDefinition { Id = "processeur-3", Name = "Nivor 3", Category = ComponentCategory.Processor, Price = Money.FromEuros(32), Socket = "A3", WattsUsed = 55, Compute = 2, HasGraphics = true },
            new ProductDefinition { Id = "processeur-4", Name = "Nivor 4", Category = ComponentCategory.Processor, Price = Money.FromEuros(79), Socket = "A4", WattsUsed = 65, Compute = 3, HasGraphics = true },
            new ProductDefinition { Id = "processeur-6", Name = "Nivor 6", Category = ComponentCategory.Processor, Price = Money.FromEuros(119), Socket = "A4", WattsUsed = 75, Compute = 5, HasGraphics = true, RequiredLevel = 2 },
            new ProductDefinition { Id = "processeur-8", Name = "Nivor 8", Category = ComponentCategory.Processor, Price = Money.FromEuros(169), Socket = "A4", WattsUsed = 95, Compute = 7, RequiredLevel = 3 },
            new ProductDefinition { Id = "processeur-10", Name = "Nivor 10", Category = ComponentCategory.Processor, Price = Money.FromEuros(239), Socket = "B5", WattsUsed = 105, Compute = 9, HasGraphics = true, RequiredLevel = 3 },
            new ProductDefinition { Id = "processeur-12", Name = "Nivor 12X", Category = ComponentCategory.Processor, Price = Money.FromEuros(329), Socket = "B5", WattsUsed = 125, Compute = 12, RequiredLevel = 4 },
            new ProductDefinition { Id = "processeur-16", Name = "Nivor 16X", Category = ComponentCategory.Processor, Price = Money.FromEuros(549), Socket = "B5", WattsUsed = 170, Compute = 18, RequiredLevel = 6 },
            new ProductDefinition { Id = "processeur-pro-32", Name = "Nivor Pro 32", Category = ComponentCategory.Processor, Price = Money.FromEuros(1490), Socket = "C6", WattsUsed = 280, Compute = 40, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "processeur-pro-64", Name = "Nivor Pro 64", Category = ComponentCategory.Processor, Price = Money.FromEuros(3200), Socket = "C6", WattsUsed = 350, Compute = 85, RequiredLevel = 12, RequiredPremises = Premises.Warehouse },

            new ProductDefinition { Id = "refroidisseur-xs", Name = "Brise XS", Category = ComponentCategory.Cooler, Price = Money.FromEuros(7), Capacity = 55 },
            new ProductDefinition { Id = "refroidisseur-s", Name = "Brise S", Category = ComponentCategory.Cooler, Price = Money.FromEuros(15), Capacity = 70 },
            new ProductDefinition { Id = "refroidisseur-m", Name = "Brise M", Category = ComponentCategory.Cooler, Price = Money.FromEuros(29), Capacity = 100, RequiredLevel = 2 },
            new ProductDefinition { Id = "refroidisseur-l", Name = "Brise L", Category = ComponentCategory.Cooler, Price = Money.FromEuros(45), Capacity = 140, RequiredLevel = 3 },
            new ProductDefinition { Id = "refroidisseur-xl", Name = "Brise XL Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(89), Capacity = 220, RequiredLevel = 5 },
            new ProductDefinition { Id = "refroidisseur-pro", Name = "Brise Pro Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(159), Capacity = 380, RequiredLevel = 9, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "memoire-ddr3-4", Name = "Lumen 4 Classique", Category = ComponentCategory.Memory, Price = Money.FromEuros(9), MemoryType = "DDR3", Gigabytes = 4 },
            new ProductDefinition { Id = "memoire-ddr3-8", Name = "Lumen 8 Classique", Category = ComponentCategory.Memory, Price = Money.FromEuros(17), MemoryType = "DDR3", Gigabytes = 8 },
            new ProductDefinition { Id = "memoire-ddr4-8", Name = "Lumen 8", Category = ComponentCategory.Memory, Price = Money.FromEuros(29), MemoryType = "DDR4", Gigabytes = 8 },
            new ProductDefinition { Id = "memoire-ddr4-16", Name = "Lumen 16", Category = ComponentCategory.Memory, Price = Money.FromEuros(49), MemoryType = "DDR4", Gigabytes = 16, RequiredLevel = 2 },
            new ProductDefinition { Id = "memoire-ddr4-32", Name = "Lumen 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(89), MemoryType = "DDR4", Gigabytes = 32, RequiredLevel = 3 },
            new ProductDefinition { Id = "memoire-ddr5-32", Name = "Lumen Max 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(119), MemoryType = "DDR5", Gigabytes = 32, RequiredLevel = 3 },
            new ProductDefinition { Id = "memoire-ddr5-64", Name = "Lumen Max 64", Category = ComponentCategory.Memory, Price = Money.FromEuros(229), MemoryType = "DDR5", Gigabytes = 64, RequiredLevel = 5 },
            new ProductDefinition { Id = "memoire-ddr5-128", Name = "Lumen Pro 128", Category = ComponentCategory.Memory, Price = Money.FromEuros(520), MemoryType = "DDR5", Gigabytes = 128, RequiredLevel = 9, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "stockage-128", Name = "Galet 128", Category = ComponentCategory.Storage, Price = Money.FromEuros(14), Gigabytes = 128 },
            new ProductDefinition { Id = "stockage-256", Name = "Galet 256", Category = ComponentCategory.Storage, Price = Money.FromEuros(29), Gigabytes = 256 },
            new ProductDefinition { Id = "stockage-512", Name = "Galet 512", Category = ComponentCategory.Storage, Price = Money.FromEuros(45), Gigabytes = 512, RequiredLevel = 2 },
            new ProductDefinition { Id = "stockage-1000", Name = "Galet 1000", Category = ComponentCategory.Storage, Price = Money.FromEuros(75), Gigabytes = 1000, RequiredLevel = 3 },
            new ProductDefinition { Id = "stockage-2000", Name = "Galet 2000", Category = ComponentCategory.Storage, Price = Money.FromEuros(139), Gigabytes = 2000, RequiredLevel = 5 },
            new ProductDefinition { Id = "stockage-4000", Name = "Galet 4000", Category = ComponentCategory.Storage, Price = Money.FromEuros(289), Gigabytes = 4000, RequiredLevel = 8, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "alimentation-300", Name = "Volta 300", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(18), Capacity = 300 },
            new ProductDefinition { Id = "alimentation-400", Name = "Volta 400", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(45), Capacity = 400 },
            new ProductDefinition { Id = "alimentation-550", Name = "Volta 550", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(65), Capacity = 550, RequiredLevel = 2 },
            new ProductDefinition { Id = "alimentation-650", Name = "Volta 650", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(85), Capacity = 650, RequiredLevel = 3 },
            new ProductDefinition { Id = "alimentation-850", Name = "Volta 850", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(119), Capacity = 850, RequiredLevel = 4 },
            new ProductDefinition { Id = "alimentation-1000", Name = "Volta 1000", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(159), Capacity = 1000, RequiredLevel = 5 },
            new ProductDefinition { Id = "alimentation-1300", Name = "Volta 1300", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(239), Capacity = 1300, RequiredLevel = 7 },
            new ProductDefinition { Id = "alimentation-1600", Name = "Volta 1600", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(390), Capacity = 1600, RequiredLevel = 9, RequiredPremises = Premises.Garage },

            new ProductDefinition { Id = "graphique-2", Name = "Oréa 2", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(49), WattsUsed = 35, LengthMm = 150, Gigabytes = 2, Compute = 4 },
            new ProductDefinition { Id = "graphique-4", Name = "Oréa 4", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(139), WattsUsed = 75, LengthMm = 170, Gigabytes = 4, Compute = 10 },
            new ProductDefinition { Id = "graphique-6", Name = "Oréa 6", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(199), WattsUsed = 110, LengthMm = 200, Gigabytes = 6, Compute = 16, RequiredLevel = 2 },
            new ProductDefinition { Id = "graphique-8", Name = "Oréa 8", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(279), WattsUsed = 145, LengthMm = 225, Gigabytes = 8, Compute = 24, RequiredLevel = 3 },
            new ProductDefinition { Id = "graphique-12", Name = "Oréa 12", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(389), WattsUsed = 200, LengthMm = 240, Gigabytes = 12, Compute = 36, RequiredLevel = 4 },
            new ProductDefinition { Id = "graphique-16", Name = "Oréa 16", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(599), WattsUsed = 260, LengthMm = 280, Gigabytes = 16, Compute = 56, RequiredLevel = 5 },
            new ProductDefinition { Id = "graphique-24", Name = "Oréa 24 Ultra", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(899), WattsUsed = 350, LengthMm = 300, Gigabytes = 24, Compute = 90, RequiredLevel = 6 },
            new ProductDefinition { Id = "graphique-32", Name = "Oréa 32 Titan", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(1690), WattsUsed = 450, LengthMm = 335, Gigabytes = 32, Compute = 150, RequiredLevel = 8 },
            new ProductDefinition { Id = "graphique-pro-48", Name = "Oréa Pro 48", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(4200), WattsUsed = 420, LengthMm = 270, Gigabytes = 48, Compute = 320, RequiredLevel = 10, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "graphique-pro-96", Name = "Oréa Pro 96", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(9900), WattsUsed = 600, LengthMm = 300, Gigabytes = 96, Compute = 760, RequiredLevel = 13, RequiredPremises = Premises.Warehouse },

            new ProductDefinition { Id = "cables-blancs", Name = "Tresse Blanche", Category = ComponentCategory.Cables, Price = Money.FromEuros(15), RequiredLevel = 2 },
            new ProductDefinition { Id = "cables-corail", Name = "Tresse Corail", Category = ComponentCategory.Cables, Price = Money.FromEuros(19), RequiredLevel = 2 },
            new ProductDefinition { Id = "cables-bleus", Name = "Tresse Océan", Category = ComponentCategory.Cables, Price = Money.FromEuros(19), RequiredLevel = 3 },
            new ProductDefinition { Id = "cables-or", Name = "Tresse Or", Category = ComponentCategory.Cables, Price = Money.FromEuros(45), RequiredLevel = 6 },

            new ProductDefinition { Id = "cordon-2", Name = "Secteur 2 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(6), LengthMm = 2000 },
            new ProductDefinition { Id = "cordon-3", Name = "Secteur 3 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(11), LengthMm = 3000 },
            new ProductDefinition { Id = "cordon-5", Name = "Secteur 5 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(18), LengthMm = 5000 },
            new ProductDefinition { Id = "cordon-8", Name = "Secteur 8 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(29), LengthMm = 8000 },
            new ProductDefinition { Id = "cordon-12", Name = "Secteur 12 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(42), LengthMm = 12000 },
            new ProductDefinition { Id = "cordon-corail-3", Name = "Tressé corail 3 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(24), LengthMm = 3000 },
            new ProductDefinition { Id = "cordon-blanc-5", Name = "Tressé blanc 5 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(34), LengthMm = 5000 },

            new ProductDefinition { Id = "reseau-2", Name = "Ether 2 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(4), LengthMm = 2000 },
            new ProductDefinition { Id = "reseau-5", Name = "Ether 5 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(9), LengthMm = 5000 },
            new ProductDefinition { Id = "reseau-10", Name = "Ether 10 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(15), LengthMm = 10000 },
            new ProductDefinition { Id = "reseau-20", Name = "Ether 20 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(26), LengthMm = 20000 },
            new ProductDefinition { Id = "reseau-blanc-5", Name = "Ether blanc 5 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(16), LengthMm = 5000 },
            new ProductDefinition { Id = "reseau-violet-10", Name = "Ether violet 10 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(29), LengthMm = 10000 }
        };

        private static readonly Dictionary<string, ProductDefinition> ById = Index();

        public static IReadOnlyList<ProductDefinition> All => Products;

        public static bool TryGet(string id, out ProductDefinition product)
        {
            product = null;
            return id != null && ById.TryGetValue(id, out product);
        }

        private static Dictionary<string, ProductDefinition> Index()
        {
            var index = new Dictionary<string, ProductDefinition>();
            foreach (ProductDefinition product in Products) index.Add(product.Id, product);
            return index;
        }
    }
}
