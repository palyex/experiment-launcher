using System.Collections.Generic;
using System.Linq;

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

        private static readonly ProductDefinition[] Parts =
        {
            new ProductDefinition { Id = "boitier-recup", Name = "Kolm Récup", Category = ComponentCategory.Case, Price = Money.FromEuros(12), Format = BoardFormat.Compact, LengthMm = 200 },
            new ProductDefinition { Id = "boitier-compact", Name = "Kolm Mini", Category = ComponentCategory.Case, Price = Money.FromEuros(45), Format = BoardFormat.Compact, LengthMm = 250 },
            new ProductDefinition { Id = "boitier-air", Name = "Kolm Air", Category = ComponentCategory.Case, Price = Money.FromEuros(65), Format = BoardFormat.Compact, LengthMm = 280, RequiredLevel = 2 },
            new ProductDefinition { Id = "boitier-standard", Name = "Kolm Tour", Category = ComponentCategory.Case, Price = Money.FromEuros(79), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 2 },
            new ProductDefinition { Id = "boitier-vision", Name = "Kolm Vision", Category = ComponentCategory.Case, Price = Money.FromEuros(149), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 4 },
            new ProductDefinition { Id = "boitier-titan", Name = "Kolm Titan", Category = ComponentCategory.Case, Price = Money.FromEuros(249), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 6 },
            new ProductDefinition { Id = "boitier-monolithe", Name = "Kolm Monolithe", Category = ComponentCategory.Case, Price = Money.FromEuros(590), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "boitier-nomade", Name = "Kolm Nomade", Category = ComponentCategory.Case, Price = Money.FromEuros(95), Format = BoardFormat.Compact, LengthMm = 280, RequiredLevel = 3 },
            new ProductDefinition { Id = "boitier-nordique", Name = "Kolm Nordique", Category = ComponentCategory.Case, Price = Money.FromEuros(189), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 4 },
            new ProductDefinition { Id = "boitier-squelette", Name = "Kolm Squelette", Category = ComponentCategory.Case, Price = Money.FromEuros(279), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 6 },
            new ProductDefinition { Id = "boitier-aquarium", Name = "Kolm Aquarium", Category = ComponentCategory.Case, Price = Money.FromEuros(349), Format = BoardFormat.Standard, LengthMm = 340, RequiredLevel = 7 },
            new ProductDefinition { Id = "boitier-aquarium-neige", Name = "Kolm Aquarium Neige", Category = ComponentCategory.Case, Price = Money.FromEuros(369), Format = BoardFormat.Standard, LengthMm = 340, RequiredLevel = 7 },
            new ProductDefinition { Id = "boitier-prisme", Name = "Kolm Prisme", Category = ComponentCategory.Case, Price = Money.FromEuros(690), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "boitier-nova", Name = "Kolm Nova", Category = ComponentCategory.Case, Price = Money.FromEuros(890), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 11, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "boitier-baie", Name = "Kolm Baie 8", Category = ComponentCategory.Case, Price = Money.FromEuros(1450), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 12, RequiredPremises = Premises.Warehouse },
            new ProductDefinition { Id = "boitier-couronne", Name = "Kolm Couronne", Category = ComponentCategory.Case, Price = Money.FromEuros(4900), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 16, RequiredPremises = Premises.DataCenter },

            new ProductDefinition { Id = "carte-mere-a3", Name = "Vireo A3", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(25), Format = BoardFormat.Compact, Socket = "A3", MemoryType = "DDR3" },
            new ProductDefinition { Id = "carte-mere-a4", Name = "Vireo A4-M", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(69), Format = BoardFormat.Compact, Socket = "A4", MemoryType = "DDR4" },
            new ProductDefinition { Id = "carte-mere-a4-plus", Name = "Vireo A4+", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(99), Format = BoardFormat.Standard, Socket = "A4", MemoryType = "DDR4", RequiredLevel = 2 },
            new ProductDefinition { Id = "carte-mere-b5", Name = "Vireo B5 Pro", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(149), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 3 },
            new ProductDefinition { Id = "carte-mere-b5-ultra", Name = "Vireo B5 Ultra", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(289), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 6 },
            new ProductDefinition { Id = "carte-mere-c6", Name = "Vireo C6 Station", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(690), Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5", RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "carte-mere-a4-neige", Name = "Vireo A4 Neige", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(135), Format = BoardFormat.Standard, Socket = "A4", MemoryType = "DDR4", RequiredLevel = 3 },
            new ProductDefinition { Id = "carte-mere-b5-mini", Name = "Vireo B5-M", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(129), Format = BoardFormat.Compact, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 3 },
            new ProductDefinition { Id = "carte-mere-b5-nova", Name = "Vireo B5 Nova", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(420), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 8 },
            new ProductDefinition { Id = "carte-mere-c6-apex", Name = "Vireo C6 Apex", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(1690), Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5", RequiredLevel = 12, RequiredPremises = Premises.Warehouse },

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
            new ProductDefinition { Id = "processeur-5", Name = "Nivor 5", Category = ComponentCategory.Processor, Price = Money.FromEuros(99), Socket = "A4", WattsUsed = 65, Compute = 4, HasGraphics = true },
            new ProductDefinition { Id = "processeur-14", Name = "Nivor 14X", Category = ComponentCategory.Processor, Price = Money.FromEuros(429), Socket = "B5", WattsUsed = 145, Compute = 15, RequiredLevel = 5 },
            new ProductDefinition { Id = "processeur-20", Name = "Nivor 20X", Category = ComponentCategory.Processor, Price = Money.FromEuros(790), Socket = "B5", WattsUsed = 210, Compute = 25, RequiredLevel = 7 },
            new ProductDefinition { Id = "processeur-pro-24", Name = "Nivor Pro 24", Category = ComponentCategory.Processor, Price = Money.FromEuros(1090), Socket = "C6", WattsUsed = 230, Compute = 30, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "processeur-pro-96", Name = "Nivor Pro 96", Category = ComponentCategory.Processor, Price = Money.FromEuros(7800), Socket = "C6", WattsUsed = 500, Compute = 190, RequiredLevel = 16, RequiredPremises = Premises.DataCenter },

            new ProductDefinition { Id = "refroidisseur-xs", Name = "Brise XS", Category = ComponentCategory.Cooler, Price = Money.FromEuros(7), Capacity = 55 },
            new ProductDefinition { Id = "refroidisseur-s", Name = "Brise S", Category = ComponentCategory.Cooler, Price = Money.FromEuros(15), Capacity = 70 },
            new ProductDefinition { Id = "refroidisseur-m", Name = "Brise M", Category = ComponentCategory.Cooler, Price = Money.FromEuros(29), Capacity = 100, RequiredLevel = 2 },
            new ProductDefinition { Id = "refroidisseur-l", Name = "Brise L", Category = ComponentCategory.Cooler, Price = Money.FromEuros(45), Capacity = 140, RequiredLevel = 3 },
            new ProductDefinition { Id = "refroidisseur-xl", Name = "Brise XL Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(89), Capacity = 220, RequiredLevel = 5 },
            new ProductDefinition { Id = "refroidisseur-pro", Name = "Brise Pro Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(159), Capacity = 380, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "refroidisseur-neige", Name = "Brise L Neige", Category = ComponentCategory.Cooler, Price = Money.FromEuros(55), Capacity = 145, RequiredLevel = 3 },
            new ProductDefinition { Id = "refroidisseur-nova", Name = "Brise Nova Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(125), Capacity = 250, RequiredLevel = 7 },
            new ProductDefinition { Id = "watercooling-240", Name = "Banquise 240", Category = ComponentCategory.Cooler, Price = Money.FromEuros(149), Capacity = 280, HasScreen = true, RequiredLevel = 6 },
            new ProductDefinition { Id = "watercooling-240-neige", Name = "Banquise 240 Neige", Category = ComponentCategory.Cooler, Price = Money.FromEuros(159), Capacity = 280, HasScreen = true, RequiredLevel = 6 },
            new ProductDefinition { Id = "watercooling-ecran", Name = "Banquise Écran", Category = ComponentCategory.Cooler, Price = Money.FromEuros(239), Capacity = 320, HasScreen = true, RequiredLevel = 8 },
            new ProductDefinition { Id = "watercooling-pro", Name = "Banquise Pro", Category = ComponentCategory.Cooler, Price = Money.FromEuros(490), Capacity = 560, HasScreen = true, RequiredLevel = 12, RequiredPremises = Premises.Warehouse },

            new ProductDefinition { Id = "memoire-ddr3-4", Name = "Lumen 4 Classique", Category = ComponentCategory.Memory, Price = Money.FromEuros(9), MemoryType = "DDR3", Gigabytes = 4 },
            new ProductDefinition { Id = "memoire-ddr3-8", Name = "Lumen 8 Classique", Category = ComponentCategory.Memory, Price = Money.FromEuros(17), MemoryType = "DDR3", Gigabytes = 8 },
            new ProductDefinition { Id = "memoire-ddr4-8", Name = "Lumen 8", Category = ComponentCategory.Memory, Price = Money.FromEuros(29), MemoryType = "DDR4", Gigabytes = 8 },
            new ProductDefinition { Id = "memoire-ddr4-16", Name = "Lumen 16", Category = ComponentCategory.Memory, Price = Money.FromEuros(49), MemoryType = "DDR4", Gigabytes = 16, RequiredLevel = 2 },
            new ProductDefinition { Id = "memoire-ddr4-32", Name = "Lumen 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(89), MemoryType = "DDR4", Gigabytes = 32, RequiredLevel = 3 },
            new ProductDefinition { Id = "memoire-ddr5-32", Name = "Lumen Max 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(119), MemoryType = "DDR5", Gigabytes = 32, RequiredLevel = 3 },
            new ProductDefinition { Id = "memoire-ddr5-64", Name = "Lumen Max 64", Category = ComponentCategory.Memory, Price = Money.FromEuros(229), MemoryType = "DDR5", Gigabytes = 64, RequiredLevel = 5 },
            new ProductDefinition { Id = "memoire-ddr5-128", Name = "Lumen Pro 128", Category = ComponentCategory.Memory, Price = Money.FromEuros(520), MemoryType = "DDR5", Gigabytes = 128, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "memoire-ddr4-64", Name = "Lumen 64", Category = ComponentCategory.Memory, Price = Money.FromEuros(165), MemoryType = "DDR4", Gigabytes = 64, RequiredLevel = 4 },
            new ProductDefinition { Id = "memoire-ddr5-48-neige", Name = "Lumen Max 48 Neige", Category = ComponentCategory.Memory, Price = Money.FromEuros(179), MemoryType = "DDR5", Gigabytes = 48, RequiredLevel = 4 },
            new ProductDefinition { Id = "memoire-ddr5-96", Name = "Lumen Nova 96", Category = ComponentCategory.Memory, Price = Money.FromEuros(359), MemoryType = "DDR5", Gigabytes = 96, RequiredLevel = 7 },
            new ProductDefinition { Id = "memoire-ddr5-192", Name = "Lumen Pro 192", Category = ComponentCategory.Memory, Price = Money.FromEuros(980), MemoryType = "DDR5", Gigabytes = 192, RequiredLevel = 12, RequiredPremises = Premises.Warehouse },
            new ProductDefinition { Id = "memoire-ddr5-256", Name = "Lumen Pro 256 Or", Category = ComponentCategory.Memory, Price = Money.FromEuros(2400), MemoryType = "DDR5", Gigabytes = 256, RequiredLevel = 15, RequiredPremises = Premises.DataCenter },

            new ProductDefinition { Id = "stockage-128", Name = "Galet 128", Category = ComponentCategory.Storage, Price = Money.FromEuros(14), Gigabytes = 128 },
            new ProductDefinition { Id = "stockage-256", Name = "Galet 256", Category = ComponentCategory.Storage, Price = Money.FromEuros(29), Gigabytes = 256 },
            new ProductDefinition { Id = "stockage-512", Name = "Galet 512", Category = ComponentCategory.Storage, Price = Money.FromEuros(45), Gigabytes = 512, RequiredLevel = 2 },
            new ProductDefinition { Id = "stockage-1000", Name = "Galet 1000", Category = ComponentCategory.Storage, Price = Money.FromEuros(75), Gigabytes = 1000, RequiredLevel = 3 },
            new ProductDefinition { Id = "stockage-2000", Name = "Galet 2000", Category = ComponentCategory.Storage, Price = Money.FromEuros(139), Gigabytes = 2000, RequiredLevel = 5 },
            new ProductDefinition { Id = "stockage-4000", Name = "Galet 4000", Category = ComponentCategory.Storage, Price = Money.FromEuros(289), Gigabytes = 4000, RequiredLevel = 8, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "stockage-3000", Name = "Galet Nova 3000", Category = ComponentCategory.Storage, Price = Money.FromEuros(209), Gigabytes = 3000, RequiredLevel = 7 },
            new ProductDefinition { Id = "stockage-8000", Name = "Galet Pro 8000", Category = ComponentCategory.Storage, Price = Money.FromEuros(690), Gigabytes = 8000, RequiredLevel = 12, RequiredPremises = Premises.Warehouse },
            new ProductDefinition { Id = "stockage-16000", Name = "Galet Pro 16000 Or", Category = ComponentCategory.Storage, Price = Money.FromEuros(1900), Gigabytes = 16000, RequiredLevel = 15, RequiredPremises = Premises.DataCenter },

            new ProductDefinition { Id = "alimentation-300", Name = "Volta 300", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(18), Capacity = 300 },
            new ProductDefinition { Id = "alimentation-400", Name = "Volta 400", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(45), Capacity = 400 },
            new ProductDefinition { Id = "alimentation-550", Name = "Volta 550", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(65), Capacity = 550, RequiredLevel = 2 },
            new ProductDefinition { Id = "alimentation-650", Name = "Volta 650", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(85), Capacity = 650, RequiredLevel = 3 },
            new ProductDefinition { Id = "alimentation-850", Name = "Volta 850", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(119), Capacity = 850, RequiredLevel = 4 },
            new ProductDefinition { Id = "alimentation-1000", Name = "Volta 1000", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(159), Capacity = 1000, RequiredLevel = 5 },
            new ProductDefinition { Id = "alimentation-1300", Name = "Volta 1300", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(239), Capacity = 1300, RequiredLevel = 7 },
            new ProductDefinition { Id = "alimentation-1600", Name = "Volta 1600", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(390), Capacity = 1600, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "alimentation-750", Name = "Volta 750", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(99), Capacity = 750, RequiredLevel = 4 },
            new ProductDefinition { Id = "alimentation-1200", Name = "Volta Nova 1200", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(209), Capacity = 1200, RequiredLevel = 6 },
            new ProductDefinition { Id = "alimentation-2000", Name = "Volta Pro 2000", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(890), Capacity = 2000, RequiredLevel = 13, RequiredPremises = Premises.Warehouse },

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
            new ProductDefinition { Id = "graphique-3", Name = "Oréa 3", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(89), WattsUsed = 55, LengthMm = 160, Gigabytes = 3, Compute = 7 },
            new ProductDefinition { Id = "graphique-10", Name = "Oréa 10 Neige", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(335), WattsUsed = 170, LengthMm = 230, Gigabytes = 10, Compute = 30, RequiredLevel = 4 },
            new ProductDefinition { Id = "graphique-14", Name = "Oréa 14 Épure", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(489), WattsUsed = 225, LengthMm = 250, Gigabytes = 14, Compute = 45, RequiredLevel = 5 },
            new ProductDefinition { Id = "graphique-20", Name = "Oréa 20 Néon", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(745), WattsUsed = 300, LengthMm = 290, Gigabytes = 20, Compute = 72, RequiredLevel = 6 },
            new ProductDefinition { Id = "graphique-28", Name = "Oréa 28 Givre", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(1290), WattsUsed = 400, LengthMm = 310, Gigabytes = 28, Compute = 118, RequiredLevel = 7 },
            new ProductDefinition { Id = "graphique-40", Name = "Oréa 40 Nova", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(2690), WattsUsed = 520, LengthMm = 335, Gigabytes = 40, Compute = 215, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "graphique-pro-24", Name = "Oréa Pro 24", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(1990), WattsUsed = 250, LengthMm = 250, Gigabytes = 24, Compute = 165, RequiredLevel = 9, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "graphique-pro-128", Name = "Oréa Pro 128", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(17900), WattsUsed = 750, LengthMm = 290, Gigabytes = 128, Compute = 1250, RequiredLevel = 15, RequiredPremises = Premises.Warehouse },
            new ProductDefinition { Id = "graphique-pro-192", Name = "Oréa Pro 192", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(39000), WattsUsed = 1100, LengthMm = 310, Gigabytes = 192, Compute = 2500, RequiredLevel = 17, RequiredPremises = Premises.DataCenter },

            new ProductDefinition { Id = "cables-blancs", Name = "Tresse Blanche", Category = ComponentCategory.Cables, Price = Money.FromEuros(15), RequiredLevel = 2 },
            new ProductDefinition { Id = "cables-corail", Name = "Tresse Corail", Category = ComponentCategory.Cables, Price = Money.FromEuros(19), RequiredLevel = 2 },
            new ProductDefinition { Id = "cables-bleus", Name = "Tresse Océan", Category = ComponentCategory.Cables, Price = Money.FromEuros(19), RequiredLevel = 3 },
            new ProductDefinition { Id = "cables-or", Name = "Tresse Or", Category = ComponentCategory.Cables, Price = Money.FromEuros(45), RequiredLevel = 6 },
            new ProductDefinition { Id = "cables-noirs", Name = "Tresse Nuit", Category = ComponentCategory.Cables, Price = Money.FromEuros(12), RequiredLevel = 2 },
            new ProductDefinition { Id = "cables-menthe", Name = "Tresse Menthe", Category = ComponentCategory.Cables, Price = Money.FromEuros(22), RequiredLevel = 3 },
            new ProductDefinition { Id = "cables-roses", Name = "Tresse Rose", Category = ComponentCategory.Cables, Price = Money.FromEuros(22), RequiredLevel = 4 },
            new ProductDefinition { Id = "cables-violets", Name = "Tresse Violette", Category = ComponentCategory.Cables, Price = Money.FromEuros(29), RequiredLevel = 5 },

            new ProductDefinition { Id = "cordon-2", Name = "Secteur 2 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(6), LengthMm = 2000 },
            new ProductDefinition { Id = "cordon-3", Name = "Secteur 3 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(11), LengthMm = 3000 },
            new ProductDefinition { Id = "cordon-5", Name = "Secteur 5 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(18), LengthMm = 5000 },
            new ProductDefinition { Id = "cordon-8", Name = "Secteur 8 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(29), LengthMm = 8000 },
            new ProductDefinition { Id = "cordon-12", Name = "Secteur 12 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(42), LengthMm = 12000 },
            new ProductDefinition { Id = "cordon-corail-3", Name = "Tressé corail 3 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(24), LengthMm = 3000 },
            new ProductDefinition { Id = "cordon-blanc-5", Name = "Tressé blanc 5 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(34), LengthMm = 5000 },
            new ProductDefinition { Id = "cordon-violet-8", Name = "Tressé violet 8 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(52), LengthMm = 8000 },

            new ProductDefinition { Id = "reseau-2", Name = "Ether 2 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(4), LengthMm = 2000 },
            new ProductDefinition { Id = "reseau-5", Name = "Ether 5 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(9), LengthMm = 5000 },
            new ProductDefinition { Id = "reseau-10", Name = "Ether 10 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(15), LengthMm = 10000 },
            new ProductDefinition { Id = "reseau-20", Name = "Ether 20 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(26), LengthMm = 20000 },
            new ProductDefinition { Id = "reseau-blanc-5", Name = "Ether blanc 5 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(16), LengthMm = 5000 },
            new ProductDefinition { Id = "reseau-violet-10", Name = "Ether violet 10 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(29), LengthMm = 10000 },
            new ProductDefinition { Id = "reseau-corail-5", Name = "Ether corail 5 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(16), LengthMm = 5000 },
            new ProductDefinition { Id = "reseau-blanc-20", Name = "Ether blanc 20 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(44), LengthMm = 20000 },

            new ProductDefinition { Id = "multiprise-4", Name = "Quarto 4 prises", Category = ComponentCategory.PowerStrip, Price = Money.FromEuros(16), Outlets = 4, LengthMm = 2000 },
            new ProductDefinition { Id = "multiprise-6", Name = "Sexto 6 prises", Category = ComponentCategory.PowerStrip, Price = Money.FromEuros(39), Outlets = 6, LengthMm = 3000, RequiredLevel = 3 },
            new ProductDefinition { Id = "multiprise-8", Name = "Octo Alu 8 prises", Category = ComponentCategory.PowerStrip, Price = Money.FromEuros(120), Outlets = 8, LengthMm = 5000, RequiredLevel = 6 },

            // Vendus à la montagne seulement.
            new ProductDefinition { Id = "boitier-chalet", Name = "Kolm Chalet", Category = ComponentCategory.Case, Price = Money.FromEuros(260), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 3, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "boitier-glacier", Name = "Kolm Glacier", Category = ComponentCategory.Case, Price = Money.FromEuros(980), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "boitier-aurore", Name = "Kolm Aurore", Category = ComponentCategory.Case, Price = Money.FromEuros(7900), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "carte-mere-b5-boreale", Name = "Vireo B5 Boréale", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(560), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "carte-mere-c6-sommet", Name = "Vireo C6 Sommet", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(3900), Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5", RequiredLevel = 16, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "processeur-28", Name = "Nivor 28X", Category = ComponentCategory.Processor, Price = Money.FromEuros(1250), Socket = "B5", WattsUsed = 260, Compute = 40, RequiredLevel = 9, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "processeur-pro-128", Name = "Nivor Pro 128", Category = ComponentCategory.Processor, Price = Money.FromEuros(14500), Socket = "C6", WattsUsed = 620, Compute = 340, RequiredLevel = 18, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "watercooling-glacier", Name = "Banquise Glacier", Category = ComponentCategory.Cooler, Price = Money.FromEuros(390), Capacity = 420, HasScreen = true, RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "watercooling-sommet", Name = "Banquise Sommet", Category = ComponentCategory.Cooler, Price = Money.FromEuros(1200), Capacity = 760, HasScreen = true, RequiredLevel = 16, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "memoire-ddr5-128-givre", Name = "Lumen Givre 128", Category = ComponentCategory.Memory, Price = Money.FromEuros(540), MemoryType = "DDR5", Gigabytes = 128, RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "memoire-ddr5-512", Name = "Lumen Aurore 512", Category = ComponentCategory.Memory, Price = Money.FromEuros(5200), MemoryType = "DDR5", Gigabytes = 512, RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "stockage-6000", Name = "Galet Glacier 6000", Category = ComponentCategory.Storage, Price = Money.FromEuros(460), Gigabytes = 6000, RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "stockage-32000", Name = "Galet Aurore 32000", Category = ComponentCategory.Storage, Price = Money.FromEuros(4100), Gigabytes = 32000, RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "alimentation-2800", Name = "Volta Sommet 2800", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(2100), Capacity = 2800, RequiredLevel = 16, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "graphique-56", Name = "Oréa 56 Glacier", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(4900), WattsUsed = 600, LengthMm = 340, Gigabytes = 56, Compute = 420, RequiredLevel = 10, RequiredPremises = Premises.Garage, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "graphique-pro-256", Name = "Oréa Pro 256 Aurore", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(72000), WattsUsed = 1500, LengthMm = 330, Gigabytes = 256, Compute = 4400, RequiredLevel = 19, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "cables-sapin", Name = "Tresse Sapin", Category = ComponentCategory.Cables, Price = Money.FromEuros(49), RequiredLevel = 3, RequiredRegion = Region.Mountain },
            new ProductDefinition { Id = "cables-aurore", Name = "Tresse Aurore", Category = ComponentCategory.Cables, Price = Money.FromEuros(190), RequiredLevel = 12, RequiredRegion = Region.Mountain },
            // Collections Panda, Arcade et Hi-Fi
            new ProductDefinition { Id = "boitier-panda", Name = "Kolm Panda", Category = ComponentCategory.Case, Price = Money.FromEuros(229), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 4 },
            new ProductDefinition { Id = "boitier-arcade", Name = "Kolm Arcade", Category = ComponentCategory.Case, Price = Money.FromEuros(389), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 6 },
            new ProductDefinition { Id = "boitier-hifi", Name = "Kolm Hi-Fi", Category = ComponentCategory.Case, Price = Money.FromEuros(459), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 7 },
            new ProductDefinition { Id = "carte-mere-b5-panda", Name = "Vireo B5 Panda", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(179), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 4 },
            new ProductDefinition { Id = "carte-mere-b5-arcade", Name = "Vireo B5 Arcade", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(339), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 7 },
            new ProductDefinition { Id = "processeur-18", Name = "Nivor 18X", Category = ComponentCategory.Processor, Price = Money.FromEuros(660), Socket = "B5", WattsUsed = 185, Compute = 21, RequiredLevel = 6 },
            new ProductDefinition { Id = "processeur-24", Name = "Nivor 24X", Category = ComponentCategory.Processor, Price = Money.FromEuros(980), Socket = "B5", WattsUsed = 235, Compute = 32, RequiredLevel = 8 },
            new ProductDefinition { Id = "processeur-pro-48", Name = "Nivor Pro 48", Category = ComponentCategory.Processor, Price = Money.FromEuros(2300), Socket = "C6", WattsUsed = 320, Compute = 60, RequiredLevel = 11, RequiredPremises = Premises.Garage },
            new ProductDefinition { Id = "refroidisseur-panda", Name = "Brise L Panda", Category = ComponentCategory.Cooler, Price = Money.FromEuros(59), Capacity = 155, RequiredLevel = 4 },
            new ProductDefinition { Id = "watercooling-arcade", Name = "Banquise Arcade", Category = ComponentCategory.Cooler, Price = Money.FromEuros(265), Capacity = 350, HasScreen = true, RequiredLevel = 8 },
            new ProductDefinition { Id = "memoire-ddr5-32-panda", Name = "Lumen Panda 32", Category = ComponentCategory.Memory, Price = Money.FromEuros(135), MemoryType = "DDR5", Gigabytes = 32, RequiredLevel = 4 },
            new ProductDefinition { Id = "memoire-ddr5-72", Name = "Lumen Arcade 72", Category = ComponentCategory.Memory, Price = Money.FromEuros(269), MemoryType = "DDR5", Gigabytes = 72, RequiredLevel = 6 },
            new ProductDefinition { Id = "stockage-1500", Name = "Galet Panda 1500", Category = ComponentCategory.Storage, Price = Money.FromEuros(109), Gigabytes = 1500, RequiredLevel = 4 },
            new ProductDefinition { Id = "stockage-2500", Name = "Galet Arcade 2500", Category = ComponentCategory.Storage, Price = Money.FromEuros(175), Gigabytes = 2500, RequiredLevel = 6 },
            new ProductDefinition { Id = "alimentation-800", Name = "Volta Panda 800", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(112), Capacity = 800, RequiredLevel = 4 },
            new ProductDefinition { Id = "alimentation-1100", Name = "Volta Arcade 1100", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(185), Capacity = 1100, RequiredLevel = 6 },
            new ProductDefinition { Id = "graphique-11", Name = "Oréa 11 Panda", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(365), WattsUsed = 185, LengthMm = 230, Gigabytes = 11, Compute = 33, RequiredLevel = 4 },
            new ProductDefinition { Id = "graphique-18", Name = "Oréa 18 Arcade", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(672), WattsUsed = 280, LengthMm = 285, Gigabytes = 18, Compute = 64, RequiredLevel = 6 },
            // Ne se vendent qu'aux îles
            new ProductDefinition { Id = "boitier-bambou", Name = "Kolm Bambou", Category = ComponentCategory.Case, Price = Money.FromEuros(420), Format = BoardFormat.Standard, LengthMm = 320, RequiredLevel = 3, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "boitier-hublot", Name = "Kolm Hublot", Category = ComponentCategory.Case, Price = Money.FromEuros(1450), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "boitier-recif", Name = "Kolm Récif", Category = ComponentCategory.Case, Price = Money.FromEuros(3200), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 11, RequiredPremises = Premises.Warehouse, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "boitier-volcan", Name = "Kolm Volcan", Category = ComponentCategory.Case, Price = Money.FromEuros(12500), Format = BoardFormat.Standard, LengthMm = 350, RequiredLevel = 18, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "carte-mere-b5-lagon", Name = "Vireo B5 Lagon", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(780), Format = BoardFormat.Standard, Socket = "B5", MemoryType = "DDR5", RequiredLevel = 8, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "carte-mere-c6-volcan", Name = "Vireo C6 Volcan", Category = ComponentCategory.Motherboard, Price = Money.FromEuros(5900), Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5", RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "processeur-36", Name = "Nivor 36X", Category = ComponentCategory.Processor, Price = Money.FromEuros(1900), Socket = "B5", WattsUsed = 290, Compute = 54, RequiredLevel = 10, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "processeur-pro-160", Name = "Nivor Pro 160", Category = ComponentCategory.Processor, Price = Money.FromEuros(23000), Socket = "C6", WattsUsed = 720, Compute = 520, RequiredLevel = 19, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "refroidisseur-alize", Name = "Brise Alizé Duo", Category = ComponentCategory.Cooler, Price = Money.FromEuros(210), Capacity = 360, RequiredLevel = 4, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "watercooling-lagon", Name = "Banquise Lagon", Category = ComponentCategory.Cooler, Price = Money.FromEuros(560), Capacity = 520, HasScreen = true, RequiredLevel = 9, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "watercooling-volcan", Name = "Banquise Volcan", Category = ComponentCategory.Cooler, Price = Money.FromEuros(1900), Capacity = 960, HasScreen = true, RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "memoire-ddr5-160", Name = "Lumen Lagon 160", Category = ComponentCategory.Memory, Price = Money.FromEuros(790), MemoryType = "DDR5", Gigabytes = 160, RequiredLevel = 10, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "memoire-ddr5-768", Name = "Lumen Magma 768", Category = ComponentCategory.Memory, Price = Money.FromEuros(8900), MemoryType = "DDR5", Gigabytes = 768, RequiredLevel = 18, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "stockage-12000", Name = "Galet Lagon 12000", Category = ComponentCategory.Storage, Price = Money.FromEuros(1250), Gigabytes = 12000, RequiredLevel = 11, RequiredPremises = Premises.Warehouse, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "stockage-64000", Name = "Galet Magma 64000", Category = ComponentCategory.Storage, Price = Money.FromEuros(8600), Gigabytes = 64000, RequiredLevel = 18, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "alimentation-1800", Name = "Volta Lagon 1800", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(640), Capacity = 1800, RequiredLevel = 9, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "alimentation-3200", Name = "Volta Magma 3200", Category = ComponentCategory.PowerSupply, Price = Money.FromEuros(2900), Capacity = 3200, RequiredLevel = 17, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "graphique-36", Name = "Oréa 36 Corail", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(2350), WattsUsed = 480, LengthMm = 335, Gigabytes = 36, Compute = 195, RequiredLevel = 8, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "graphique-72", Name = "Oréa 72 Lagon", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(7600), WattsUsed = 680, LengthMm = 340, Gigabytes = 72, Compute = 640, RequiredLevel = 11, RequiredPremises = Premises.Garage, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "graphique-pro-384", Name = "Oréa Pro 384 Volcan", Category = ComponentCategory.GraphicsCard, Price = Money.FromEuros(128000), WattsUsed = 1900, LengthMm = 335, Gigabytes = 384, Compute = 7600, RequiredLevel = 20, RequiredPremises = Premises.DataCenter, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "cables-lagon", Name = "Tresse Lagon", Category = ComponentCategory.Cables, Price = Money.FromEuros(59), RequiredLevel = 3, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "cables-lave", Name = "Tresse Lave", Category = ComponentCategory.Cables, Price = Money.FromEuros(240), RequiredLevel = 12, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "cordon-lagon-12", Name = "Tressé lagon 12 m", Category = ComponentCategory.PowerCord, Price = Money.FromEuros(89), LengthMm = 12000, RequiredLevel = 2, RequiredRegion = Region.Islands },
            new ProductDefinition { Id = "reseau-lagon-20", Name = "Ether lagon 20 m", Category = ComponentCategory.NetworkCable, Price = Money.FromEuros(69), LengthMm = 20000, RequiredLevel = 2, RequiredRegion = Region.Islands }
        };

        private static readonly ProductDefinition[] Products = Parts.Concat(CharmCatalog.Products).Concat(ServerCatalog.Products).Concat(MiniCatalog.Products).ToArray();
        private static readonly Dictionary<string, ProductDefinition> ById = Index();

        /// <summary>Ce qui se vend dans la boutique.</summary>
        public static IReadOnlyList<ProductDefinition> All => Products;

        /// <summary>Tout ce qui existe, séries limitées comprises.</summary>
        public static IEnumerable<ProductDefinition> Everything => ById.Values;

        public static bool TryGet(string id, out ProductDefinition product)
        {
            product = null;
            return id != null && ById.TryGetValue(id, out product);
        }

        private static Dictionary<string, ProductDefinition> Index()
        {
            var index = new Dictionary<string, ProductDefinition>();
            foreach (ProductDefinition product in Products.Concat(EditionCatalog.Products)) index.Add(product.Id, product);
            return index;
        }
    }
}
