namespace AIIndustry.Core
{
    /// <summary>Les charms : de petits porte-clés à accrocher en haut d'un PC. Ils n'ont aucun effet sur sa puissance.</summary>
    internal static class CharmCatalog
    {
        public static readonly ProductDefinition[] Products =
        {
            Charm("canard", "Canard", 15), Charm("champignon", "Champignon", 18), Charm("donut", "Donut", 24, 2), Charm("fantome", "Petit fantôme", 35, 2),
            Charm("chat", "Chat noir", 49, 3), Charm("manette", "Manette", 79, 4), Charm("fusee", "Fusée", 120, 5), Charm("robot", "Robot", 190, 6),
            Charm("puce", "Puce IA", 350, 8), Charm("planete", "Planète", 690, 10), Charm("eclair", "Éclair", 1400, 13), Charm("diamant", "Diamant", 25000, 18),
            Charm("flocon", "Flocon", 900, 1, Region.Mountain), Charm("tortue", "Tortue", 2400, 1, Region.Islands), Charm("ananas", "Ananas", 2400, 1, Region.Islands)
        };

        private static ProductDefinition Charm(string id, string name, int price, int level = 1, Region region = Region.Town) => new ProductDefinition
        {
            Id = "charm-" + id, Name = name, Category = ComponentCategory.Charm, Price = Money.FromEuros(price), RequiredLevel = level, RequiredRegion = region
        };
    }
}
