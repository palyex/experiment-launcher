using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>PC numéroté, en nombre limité dans le monde. Il est livré monté et scellé.</summary>
    public sealed class EditionDefinition
    {
        internal EditionDefinition(string id, string name, int copies, int freeCopies, Money price, params ProductDefinition[] parts)
        {
            Id = id;
            Name = name;
            Copies = copies;
            FreeCopies = freeCopies;
            Price = price;
            Parts = parts;
            foreach (ProductDefinition part in parts) part.Edition = id;
        }

        public string Id { get; }
        public string Name { get; }

        /// <summary>Exemplaires dans le monde, tous joueurs confondus.</summary>
        public int Copies { get; }
        public int FreeCopies { get; }

        /// <summary>Prix à partir du premier exemplaire payant. Le même dans toutes les régions.</summary>
        public Money Price { get; }
        public IReadOnlyList<ProductDefinition> Parts { get; }

        public Money PriceOf(int number) => number <= FreeCopies ? Money.Zero : Price;
        public ProductDefinition Part(ComponentCategory category) => Parts.First(part => part.Category == category);
    }

    /// <summary>Séries limitées. Leurs pièces ne se vendent pas à part : la boutique ne les montre pas dans ses rayons.</summary>
    public static class EditionCatalog
    {
        public static EditionDefinition Jojo { get; } = new EditionDefinition("jojolebg35120", "PC jojolebg35120", 50, 5, Money.FromEuros(10000000),
            new ProductDefinition { Id = "boitier-jojo", Name = "Tour jojolebg35120", Category = ComponentCategory.Case, Format = BoardFormat.Standard, LengthMm = 350, Scale = 1.85f },
            new ProductDefinition { Id = "alimentation-jojo", Name = "Volta Rouge 3500", Category = ComponentCategory.PowerSupply, Capacity = 3500 },
            new ProductDefinition { Id = "carte-mere-jojo", Name = "Vireo Rouge 35120", Category = ComponentCategory.Motherboard, Format = BoardFormat.Standard, Socket = "C6", MemoryType = "DDR5" },
            new ProductDefinition { Id = "processeur-jojo", Name = "Nivor Rouge 35120", Category = ComponentCategory.Processor, Socket = "C6", WattsUsed = 320, Compute = 520 },
            new ProductDefinition { Id = "watercooling-jojo", Name = "Banquise Rouge", Category = ComponentCategory.Cooler, Capacity = 900, HasScreen = true },
            new ProductDefinition { Id = "memoire-jojo", Name = "Lumen Rouge 1024", Category = ComponentCategory.Memory, MemoryType = "DDR5", Gigabytes = 1024 },
            new ProductDefinition { Id = "stockage-jojo", Name = "Galet Rouge 64000", Category = ComponentCategory.Storage, Gigabytes = 64000 },
            new ProductDefinition { Id = "graphique-jojo", Name = "Oréa Rouge 35120", Category = ComponentCategory.GraphicsCard, WattsUsed = 780, LengthMm = 340, Gigabytes = 320, Compute = 5600 },
            new ProductDefinition { Id = "cables-jojo", Name = "Tresse Rouge", Category = ComponentCategory.Cables },
            new ProductDefinition { Id = "cordon-jojo", Name = "Cordon Rouge", Category = ComponentCategory.PowerCord, LengthMm = 12000 },
            new ProductDefinition { Id = "reseau-jojo", Name = "Réseau Rouge", Category = ComponentCategory.NetworkCable, LengthMm = 20000 });

        public static IReadOnlyList<EditionDefinition> All { get; } = new[] { Jojo };
        public static EditionDefinition Find(string id) => All.FirstOrDefault(edition => edition.Id == id);
        internal static IEnumerable<ProductDefinition> Products => All.SelectMany(edition => edition.Parts);
    }
}
