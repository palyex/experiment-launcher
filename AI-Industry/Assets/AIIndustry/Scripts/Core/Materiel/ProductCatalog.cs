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
            new ProductDefinition { Id = "boitier-compact", Name = "Kolm Mini", Category = ComponentCategory.Case, Price = Money.FromEuros(45), Format = BoardFormat.Compact, LengthMm = 250 },
            new ProductDefinition { Id = "boitier-standard", Name = "Kolm Tour", Category = ComponentCategory.Case, Price = Money.FromEuros(79), Format = BoardFormat.Standard, LengthMm = 320 },

            new ProductDefinition { Id = "carte-mere-a4", Name = "Vireo A4-M", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(69), Format = BoardFormat.Compact, Socket = "A4", MemoryType = "DDR4" },
            new ProductDefinition { Id = "carte-mere-b5", Name = "Vireo B5 Pro", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(149), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5" },

            new ProductDefinition { Id = "processeur-4", Name = "Nivor 4", Category = ComponentCategory.Processor, Price = Money.FromEuros(79), Socket = "A4", WattsUsed = 65, HasGraphics = true },
            new ProductDefinition { Id = "processeur-8", Name = "Nivor 8", Category = ComponentCategory.Processor, Price = Money.FromEuros(169), Socket = "A4", WattsUsed = 95 },
            new ProductDefinition { Id = "processeur-12", Name = "Nivor 12X", Category = ComponentCategory.Processor, Price = Money.FromEuros(329), Socket = "B5", WattsUsed = 125 },

            new ProductDefinition { Id = "refroidisseur-s", Name = "Brise S", Category = ComponentCategory.Cooler, Price = Money.FromEuros(15), Capacity = 70 },
            new ProductDefinition { Id = "refroidisseur-l", Name = "Brise L", Category = ComponentCategory.Cooler, Price = Money.FromEuros(45), Capacity = 140 },

            new ProductDefinition { Id = "memoire-ddr4-8", Name = "Lumen 8", Category = ComponentCategory.Memory, Price = Money.FromEuros(29), MemoryType = "DDR4", Gigabytes = 8 },
            new ProductDefinition { Id = "memoire-ddr4-16", Name = "Lumen 16", Category = ComponentCategory.Memory, Price = Money.FromEuros(49), MemoryType = "DDR4", Gigabytes = 16 },
            new ProductDefinition { Id = "memoire-ddr5-32", Name = "Lumen Max 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(119), MemoryType = "DDR5", Gigabytes = 32 },

            new ProductDefinition { Id = "stockage-256", Name = "Galet 256", Category = ComponentCategory.Storage, Price = Money.FromEuros(29), Gigabytes = 256 },
            new ProductDefinition { Id = "stockage-1000", Name = "Galet 1000", Category = ComponentCategory.Storage, Price = Money.FromEuros(75), Gigabytes = 1000 },

            new ProductDefinition { Id = "alimentation-400", Name = "Volta 400", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(45), Capacity = 400 },
            new ProductDefinition { Id = "alimentation-650", Name = "Volta 650", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(85), Capacity = 650 },
            new ProductDefinition { Id = "alimentation-1000", Name = "Volta 1000", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(159), Capacity = 1000 },

            new ProductDefinition { Id = "graphique-4", Name = "Oréa 4", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(139), WattsUsed = 75, LengthMm = 170, Gigabytes = 4 },
            new ProductDefinition { Id = "graphique-12", Name = "Oréa 12", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(389), WattsUsed = 200, LengthMm = 240, Gigabytes = 12 },
            new ProductDefinition { Id = "graphique-24", Name = "Oréa 24 Ultra", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(899), WattsUsed = 350, LengthMm = 300, Gigabytes = 24 }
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
