using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>
    /// Pièces des serveurs, à partir de l'entrepôt. Une baie se monte comme un PC, pièce par pièce et dans le même ordre,
    /// mais avec ses propres pièces : bien plus grandes, bien plus puissantes, et bien plus chères.
    /// </summary>
    public static class ServerCatalog
    {
        public static IReadOnlyList<ProductDefinition> Products { get; } = new[]
        {
            Part("serveur-baie", "Kolm Rack 42", ComponentCategory.Case, 9500, Premises.Warehouse, 18),
            Part("serveur-baie-givre", "Kolm Rack Givre", ComponentCategory.Case, 14000, Premises.Warehouse, 22),
            Part("serveur-baie-royale", "Kolm Rack Royal", ComponentCategory.Case, 46000, Premises.DataCenter, 34),

            Part("serveur-alim-6", "Volta Rack 6", ComponentCategory.PowerSupply, 4200, Premises.Warehouse, 18, capacity: 6000),
            Part("serveur-alim-12", "Volta Rack 12", ComponentCategory.PowerSupply, 9800, Premises.Warehouse, 24, capacity: 12000),
            Part("serveur-alim-24", "Volta Rack 24 Or", ComponentCategory.PowerSupply, 28000, Premises.DataCenter, 34, capacity: 24000),

            Part("serveur-fond-s1", "Vireo Rack S1", ComponentCategory.Motherboard, 7600, Premises.Warehouse, 18, socket: "S1", memory: "ECC"),
            Part("serveur-fond-s2", "Vireo Rack S2 Or", ComponentCategory.Motherboard, 31000, Premises.DataCenter, 30, socket: "S2", memory: "ECC"),

            Part("serveur-cpu-128", "Nivor Orbe 128, la paire", ComponentCategory.Processor, 8900, Premises.Warehouse, 18, socket: "S1", watts: 560, compute: 340),
            Part("serveur-cpu-192", "Nivor Orbe 192, la paire", ComponentCategory.Processor, 16500, Premises.Warehouse, 24, socket: "S1", watts: 780, compute: 620),
            Part("serveur-cpu-384", "Nivor Orbe X 384, la paire", ComponentCategory.Processor, 58000, Premises.DataCenter, 30, socket: "S2", watts: 1300, compute: 1700),

            Part("serveur-memoire-512", "Lumen ECC 512", ComponentCategory.Memory, 5200, Premises.Warehouse, 18, memory: "ECC", gigabytes: 512),
            Part("serveur-memoire-1024", "Lumen ECC 1024", ComponentCategory.Memory, 9400, Premises.Warehouse, 22, memory: "ECC", gigabytes: 1024),
            Part("serveur-memoire-4096", "Lumen ECC 4096 Or", ComponentCategory.Memory, 39000, Premises.DataCenter, 32, memory: "ECC", gigabytes: 4096),

            Part("serveur-disques-32", "Galet Rack 32 To", ComponentCategory.Storage, 4800, Premises.Warehouse, 18, gigabytes: 32000),
            Part("serveur-disques-128", "Galet Rack 128 To Or", ComponentCategory.Storage, 22000, Premises.DataCenter, 30, gigabytes: 128000),

            Part("serveur-eau", "Banquise Rack", ComponentCategory.Cooler, 3900, Premises.Warehouse, 18, capacity: 1000),
            Part("serveur-eau-pro", "Banquise Rack Pro", ComponentCategory.Cooler, 14500, Premises.DataCenter, 30, capacity: 2400),

            Part("serveur-gpu-h1", "Oréa H1, 8 modules", ComponentCategory.GraphicsCard, 64000, Premises.Warehouse, 18, watts: 3600, compute: 4800, gigabytes: 768),
            Part("serveur-gpu-h2", "Oréa H2, 8 modules", ComponentCategory.GraphicsCard, 118000, Premises.Warehouse, 26, watts: 5400, compute: 8600, gigabytes: 1152),
            Part("serveur-gpu-h3", "Oréa H3, 8 modules", ComponentCategory.GraphicsCard, 260000, Premises.DataCenter, 32, watts: 8600, compute: 17500, gigabytes: 2304),
            Part("serveur-gpu-h4", "Oréa H4 Or, 8 modules", ComponentCategory.GraphicsCard, 560000, Premises.DataCenter, 40, watts: 13500, compute: 36000, gigabytes: 4608)
        };

        private static ProductDefinition Part(string id, string name, ComponentCategory category, int euros, Premises premises, int level,
            int capacity = 0, string socket = null, string memory = null, int watts = 0, int compute = 0, int gigabytes = 0) => new ProductDefinition
        {
            Id = id, Name = name, Category = category, Price = Money.FromEuros(euros), RequiredPremises = premises, RequiredLevel = level, IsServer = true,
            Format = BoardFormat.Standard, LengthMm = category == ComponentCategory.Case ? 600 : 0, Capacity = capacity, Socket = socket, MemoryType = memory, WattsUsed = watts, Compute = compute, Gigabytes = gigabytes
        };
    }
}
