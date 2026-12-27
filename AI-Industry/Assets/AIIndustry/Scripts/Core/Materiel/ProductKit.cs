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
                "boitier-titan", "alimentation-1000", "carte-mere-b5-ultra", "processeur-16", "refroidisseur-xl", "memoire-ddr5-64", "stockage-2000", "graphique-24"),
            new ProductKit("neige", "Kit Neige", "Tout en blanc, refroidi à l'eau.",
                "boitier-aquarium-neige", "alimentation-850", "carte-mere-b5-ultra", "processeur-16", "watercooling-240-neige", "memoire-ddr5-48-neige", "stockage-2000", "graphique-28", "cables-blancs"),
            new ProductKit("nova", "Kit Nova", "Bleu nuit, avec un écran sur la carte graphique.",
                "boitier-nova", "alimentation-1200", "carte-mere-b5-nova", "processeur-20", "watercooling-ecran", "memoire-ddr5-96", "stockage-3000", "graphique-40", "cables-noirs"),
            new ProductKit("baie", "Kit Baie", "Un serveur de calcul pour l'entrepôt.",
                "boitier-baie", "alimentation-1600", "carte-mere-c6-apex", "processeur-pro-64", "watercooling-pro", "memoire-ddr5-192", "stockage-8000", "graphique-pro-128"),
            new ProductKit("couronne", "Kit Couronne", "Ce qui se fait de mieux.",
                "boitier-couronne", "alimentation-2000", "carte-mere-c6-apex", "processeur-pro-96", "watercooling-pro", "memoire-ddr5-256", "stockage-16000", "graphique-pro-192", "cables-or")
        };

        public string Id { get; }
        public string Name { get; }
        public string Pitch { get; }
        public IReadOnlyList<string> ProductIds { get; }

        public IEnumerable<ProductDefinition> Products =>
            ProductIds.Select(id => ProductCatalog.TryGet(id, out ProductDefinition product) ? product : null).Where(product => product != null);

        public Money Price => Products.Aggregate(Money.Zero, (total, product) => total + product.Price);
        public int RequiredLevel => Products.Max(product => product.RequiredLevel);
        public Premises RequiredPremises => Products.Max(product => product.RequiredPremises);
    }
}
