using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Ensemble de pièces compatibles, conseillé par la boutique. Il se paie au prix de ses pièces.</summary>
    public sealed class ProductKit
    {
        private ProductKit(string id, string name, string pitch, params string[] productIds)
        {
            Id = id;
            Name = name;
            Pitch = pitch;
            ProductIds = productIds;
        }

        public static IReadOnlyList<ProductKit> All { get; } = new[]
        {
            new ProductKit("recup", "Kit Récup", "Vieux, lent, mais il démarre.",
                "boitier-recup", "alimentation-300", "carte-mere-a3", "processeur-2", "refroidisseur-xs", "memoire-ddr3-4", "stockage-128"),
            new ProductKit("compact", "Kit Compact", "Une vraie carte graphique dans un petit boîtier.",
                "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256", "graphique-4"),
            new ProductKit("atelier", "Kit Atelier", "De quoi entraîner des IA moyennes.",
                "boitier-standard", "alimentation-650", "carte-mere-b5", "processeur-10", "refroidisseur-l", "memoire-ddr5-32", "stockage-1000", "graphique-8"),
            new ProductKit("titan", "Kit Titan", "Les grandes IA à la maison.",
                "boitier-titan", "alimentation-1000", "carte-mere-b5-ultra", "processeur-16", "refroidisseur-xl", "memoire-ddr5-64", "stockage-2000", "graphique-24")
        };

        public string Id { get; }
        public string Name { get; }
        public string Pitch { get; }
        public IReadOnlyList<string> ProductIds { get; }

        public IEnumerable<ProductDefinition> Products =>
            ProductIds.Select(id => ProductCatalog.TryGet(id, out ProductDefinition product) ? product : null).Where(product => product != null);

        public Money Price => Products.Aggregate(Money.Zero, (total, product) => total + product.Price);
        public int RequiredLevel => Products.Max(product => product.RequiredLevel);
    }
}
