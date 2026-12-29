using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// Pièces des mini PC, vendues aux îles. Un mini PC se monte comme un grand, avec des pièces à sa taille :
    /// plus chères, un peu moins puissantes, mais il tient dans une main et prend quatre fois moins de place dans un bateau.
    /// </summary>
    public static class MiniCatalog
    {
        /// <summary>Taille d'un mini PC, par rapport à un PC normal : deux fois et demie plus petit.</summary>
        public const float Scale = 0.4f;

        public static IReadOnlyList<ProductDefinition> Products { get; } = new[]
        {
            Part("mini-boitier-galet", "Galet Mini", ComponentCategory.Case, 300, 1),
            Part("mini-boitier-corail", "Corail Mini", ComponentCategory.Case, 510, 4),
            Part("mini-boitier-lagon", "Lagon Mini", ComponentCategory.Case, 900, 7, tier: Premises.Garage),
            Part("mini-boitier-perle", "Perle Mini", ComponentCategory.Case, 2400, 12, tier: Premises.Warehouse),

            Part("mini-alim-300", "Volta Mini 300", ComponentCategory.PowerSupply, 190, 1, capacity: 300),
            Part("mini-alim-600", "Volta Mini 600", ComponentCategory.PowerSupply, 420, 5, capacity: 600),
            Part("mini-alim-1000", "Volta Mini 1000 Or", ComponentCategory.PowerSupply, 1250, 11, tier: Premises.Warehouse, capacity: 1000),

            Part("mini-carte-m1", "Vireo Mini M1", ComponentCategory.Motherboard, 340, 1, socket: "M1", memory: "SO5"),
            Part("mini-carte-m1-corail", "Vireo Mini Corail", ComponentCategory.Motherboard, 620, 5, socket: "M1", memory: "SO5"),
            Part("mini-carte-m2", "Vireo Mini M2 Or", ComponentCategory.Motherboard, 2000, 11, tier: Premises.Warehouse, socket: "M2", memory: "SO5"),

            Part("mini-cpu-8", "Nivor Mini 8", ComponentCategory.Processor, 450, 1, socket: "M1", watts: 45, compute: 14, hasGraphics: true),
            Part("mini-cpu-16", "Nivor Mini 16", ComponentCategory.Processor, 1020, 5, socket: "M1", watts: 75, compute: 30, hasGraphics: true),
            Part("mini-cpu-32", "Nivor Mini 32", ComponentCategory.Processor, 4160, 11, tier: Premises.Warehouse, socket: "M2", watts: 130, compute: 92, hasGraphics: true),

            Part("mini-froid-s", "Brise Mini", ComponentCategory.Cooler, 110, 1, capacity: 60),
            Part("mini-froid-l", "Brise Mini Cuivre", ComponentCategory.Cooler, 270, 4, capacity: 110),
            Part("mini-froid-eau", "Banquise Mini", ComponentCategory.Cooler, 990, 9, tier: Premises.Garage, capacity: 210, hasScreen: true),

            Part("mini-memoire-32", "Lumen Mini 32", ComponentCategory.Memory, 350, 1, memory: "SO5", gigabytes: 32),
            Part("mini-memoire-96", "Lumen Mini 96", ComponentCategory.Memory, 1020, 6, memory: "SO5", gigabytes: 96),
            Part("mini-memoire-256", "Lumen Mini 256 Or", ComponentCategory.Memory, 5280, 12, tier: Premises.Warehouse, memory: "SO5", gigabytes: 256),

            Part("mini-stockage-1000", "Galet Mini 1000", ComponentCategory.Storage, 220, 1, gigabytes: 1000),
            Part("mini-stockage-4000", "Galet Mini 4000", ComponentCategory.Storage, 770, 6, gigabytes: 4000),
            Part("mini-stockage-16000", "Galet Mini 16000 Or", ComponentCategory.Storage, 4320, 12, tier: Premises.Warehouse, gigabytes: 16000),

            Part("mini-gpu-12", "Oréa Mini 12", ComponentCategory.GraphicsCard, 1150, 2, watts: 90, compute: 105, gigabytes: 12),
            Part("mini-gpu-24", "Oréa Mini 24 Corail", ComponentCategory.GraphicsCard, 3440, 6, watts: 170, compute: 290, gigabytes: 24),
            Part("mini-gpu-48", "Oréa Mini 48 Lagon", ComponentCategory.GraphicsCard, 10990, 9, tier: Premises.Garage, watts: 280, compute: 640, gigabytes: 48),
            Part("mini-gpu-128", "Oréa Mini 128 Or", ComponentCategory.GraphicsCard, 28000, 14, tier: Premises.Warehouse, watts: 480, compute: 1500, gigabytes: 128)
        };

        private static ProductDefinition Part(string id, string name, ComponentCategory category, int euros, int level, Premises tier = Premises.Bedroom,
            int capacity = 0, string socket = null, string memory = null, int watts = 0, int compute = 0, int gigabytes = 0, bool hasGraphics = false, bool hasScreen = false) => new ProductDefinition
        {
            Id = id, Name = name, Category = category, Price = Money.FromEuros(euros), RequiredRegion = Region.Islands, RequiredPremises = tier, RequiredLevel = level, IsMini = true, Scale = Scale,
            Format = BoardFormat.Compact, LengthMm = category == ComponentCategory.Case ? 130 : category == ComponentCategory.GraphicsCard ? 120 : 0,
            Capacity = capacity, Socket = socket, MemoryType = memory, WattsUsed = watts, Compute = compute, Gigabytes = gigabytes, HasGraphics = hasGraphics, HasScreen = hasScreen
        };
    }
}
