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

        /// <summary>Serveurs complets, pour le rez-de-chaussée des grands locaux.</summary>
        public static IReadOnlyList<ProductKit> Servers { get; } = new[]
        {
            new ProductKit("serveur-h1", "Serveur H1", "Votre première baie : huit accélérateurs.",
                "serveur-baie", "serveur-alim-6", "serveur-fond-s1", "serveur-cpu-128", "serveur-eau", "serveur-memoire-512", "serveur-disques-32", "serveur-gpu-h1"),
            new ProductKit("serveur-h2", "Serveur H2", "Une baie givrée, près de deux fois plus rapide.",
                "serveur-baie-givre", "serveur-alim-12", "serveur-fond-s1", "serveur-cpu-192", "serveur-eau", "serveur-memoire-1024", "serveur-disques-32", "serveur-gpu-h2"),
            new ProductKit("serveur-h3", "Serveur H3", "Le calcul d'un centre de données.",
                "serveur-baie-givre", "serveur-alim-12", "serveur-fond-s2", "serveur-cpu-384", "serveur-eau-pro", "serveur-memoire-1024", "serveur-disques-128", "serveur-gpu-h3"),
            new ProductKit("serveur-h4", "Serveur Royal H4", "Le sommet du jeu, bleu nuit et or.",
                "serveur-baie-royale", "serveur-alim-24", "serveur-fond-s2", "serveur-cpu-384", "serveur-eau-pro", "serveur-memoire-4096", "serveur-disques-128", "serveur-gpu-h4")
        };

        /// <summary>Mini PC, aux îles.</summary>
        public static IReadOnlyList<ProductKit> Minis { get; } = new[]
        {
            new ProductKit("mini-plage", "Mini Plage", "Il tient dans un sac de plage.",
                "mini-boitier-galet", "mini-alim-300", "mini-carte-m1", "mini-cpu-8", "mini-froid-s", "mini-memoire-32", "mini-stockage-1000", "mini-gpu-12"),
            new ProductKit("mini-corail", "Mini Corail", "Petit, vif, et bien refroidi.",
                "mini-boitier-corail", "mini-alim-600", "mini-carte-m1-corail", "mini-cpu-16", "mini-froid-l", "mini-memoire-96", "mini-stockage-4000", "mini-gpu-24"),
            new ProductKit("mini-lagon", "Mini Lagon", "Un aquarium de poche, avec un écran sur la pompe.",
                "mini-boitier-lagon", "mini-alim-600", "mini-carte-m1-corail", "mini-cpu-16", "mini-froid-eau", "mini-memoire-96", "mini-stockage-4000", "mini-gpu-48"),
            new ProductKit("mini-perle", "Mini Perle", "Nacre et or. La puissance d'une station dans la main.",
                "mini-boitier-perle", "mini-alim-1000", "mini-carte-m2", "mini-cpu-32", "mini-froid-eau", "mini-memoire-256", "mini-stockage-16000", "mini-gpu-128")
        };

        public static IReadOnlyList<ProductKit> All { get; } = new[]
        {
            new ProductKit("recup", "Kit Récup", "Vieux, lent, mais il démarre.",
                "boitier-recup", "alimentation-300", "carte-mere-a3", "processeur-2", "refroidisseur-xs", "memoire-ddr3-4", "stockage-128"),
            new ProductKit("compact", "Kit Compact", "Une vraie carte graphique dans un petit boîtier.",
                "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256", "graphique-4"),
            new ProductKit("atelier", "Kit Atelier", "De quoi entraîner des IA moyennes.",
                "boitier-standard", "alimentation-650", "carte-mere-b5", "processeur-10", "refroidisseur-l", "memoire-ddr5-32", "stockage-1000", "graphique-8"),
            new ProductKit("panda", "Kit Panda", "Tout doux dehors, vif dedans.",
                "boitier-panda", "alimentation-800", "carte-mere-b5-panda", "processeur-12", "refroidisseur-panda", "memoire-ddr5-32-panda", "stockage-1500", "graphique-11", "cables-roses"),
            new ProductKit("titan", "Kit Titan", "Les grandes IA à la maison.",
                "boitier-titan", "alimentation-1000", "carte-mere-b5-ultra", "processeur-16", "refroidisseur-xl", "memoire-ddr5-64", "stockage-2000", "graphique-24"),
            new ProductKit("arcade", "Kit Arcade", "Une borne de jeu qui entraîne des IA.",
                "boitier-arcade", "alimentation-1100", "carte-mere-b5-arcade", "processeur-18", "watercooling-arcade", "memoire-ddr5-72", "stockage-2500", "graphique-18", "cables-violets"),
            new ProductKit("neige", "Kit Neige", "Tout en blanc, refroidi à l'eau.",
                "boitier-aquarium-neige", "alimentation-850", "carte-mere-b5-ultra", "processeur-16", "watercooling-240-neige", "memoire-ddr5-48-neige", "stockage-2000", "graphique-28", "cables-blancs"),
            new ProductKit("nova", "Kit Nova", "Bleu nuit, avec un écran sur la carte graphique.",
                "boitier-nova", "alimentation-1200", "carte-mere-b5-nova", "processeur-20", "watercooling-ecran", "memoire-ddr5-96", "stockage-3000", "graphique-40", "cables-noirs"),
            new ProductKit("baie", "Kit Baie", "Un serveur de calcul pour l'entrepôt.",
                "boitier-baie", "alimentation-1600", "carte-mere-c6-apex", "processeur-pro-64", "watercooling-pro", "memoire-ddr5-192", "stockage-8000", "graphique-pro-128"),
            new ProductKit("couronne", "Kit Couronne", "Ce qui se fait de mieux.",
                "boitier-couronne", "alimentation-2000", "carte-mere-c6-apex", "processeur-pro-96", "watercooling-pro", "memoire-ddr5-256", "stockage-16000", "graphique-pro-192", "cables-or"),
            new ProductKit("chalet", "Kit Chalet", "Du bois, du laiton, et de quoi satisfaire tout le village.",
                "boitier-chalet", "alimentation-1000", "carte-mere-b5-ultra", "processeur-16", "refroidisseur-xl", "memoire-ddr5-64", "stockage-2000", "graphique-24", "cables-sapin"),
            new ProductKit("glacier", "Kit Glacier", "Taillé dans la glace, avec une aurore sur la carte graphique.",
                "boitier-glacier", "alimentation-1200", "carte-mere-b5-boreale", "processeur-28", "watercooling-glacier", "memoire-ddr5-128-givre", "stockage-6000", "graphique-56", "cables-sapin"),
            new ProductKit("aurore", "Kit Aurore", "Ce que la montagne fait de plus beau.",
                "boitier-aurore", "alimentation-2800", "carte-mere-c6-sommet", "processeur-pro-128", "watercooling-sommet", "memoire-ddr5-512", "stockage-32000", "graphique-pro-256", "cables-aurore"),
            new ProductKit("bambou", "Kit Bambou", "L'ambiance des îles, sans se ruiner.",
                "boitier-bambou", "alimentation-850", "carte-mere-b5-ultra", "processeur-18", "refroidisseur-alize", "memoire-ddr5-72", "stockage-2500", "graphique-18", "cables-lagon"),
            new ProductKit("lagon", "Kit Lagon", "Un récif vivant dans votre salon.",
                "boitier-recif", "alimentation-1800", "carte-mere-b5-lagon", "processeur-36", "watercooling-lagon", "memoire-ddr5-160", "stockage-12000", "graphique-72", "cables-lagon"),
            new ProductKit("volcan", "Kit Volcan", "Plus rien ne va plus vite. Attention, c'est chaud.",
                "boitier-volcan", "alimentation-3200", "carte-mere-c6-volcan", "processeur-pro-160", "watercooling-volcan", "memoire-ddr5-768", "stockage-64000", "graphique-pro-384", "cables-lave")
        };

        public string Id { get; }
        public string Name { get; }
        public string Pitch { get; }
        public IReadOnlyList<string> ProductIds { get; }

        public IEnumerable<ProductDefinition> Products =>
            ProductIds.Select(id => ProductCatalog.TryGet(id, out ProductDefinition product) ? product : null).Where(product => product != null);

        public bool IsMini => Products.All(product => product.IsMini);
        public Money Price => Products.Aggregate(Money.Zero, (total, product) => total + product.Price);
        public int AiMemory => ComputerBuild.AiMemoryOf(Products.FirstOrDefault(product => product.Category == ComponentCategory.GraphicsCard), Products.FirstOrDefault(product => product.Category == ComponentCategory.Memory));
        public int RequiredLevel => Products.Max(product => product.RequiredLevel);
        public Premises RequiredPremises => Products.Max(product => product.RequiredPremises);
        public Region RequiredRegion => Products.Max(product => product.RequiredRegion);
    }
}
