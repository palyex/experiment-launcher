using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Ce que le joueur peut personnaliser.</summary>
    public enum StyleTarget
    {
        Computer = 0,
        DeskLight,
        Chair,
        Walls,
        Floor,
        Facade,
        Door,
        FacadeLights
    }

    public sealed class StyleDefinition
    {
        internal StyleDefinition(string id, StyleTarget target, string name, int euros, int requiredLevel)
        {
            Id = id;
            Target = target;
            Name = name;
            Price = Money.FromEuros(euros);
            RequiredLevel = requiredLevel;
        }

        public string Id { get; }
        public StyleTarget Target { get; }
        public string Name { get; }
        public Money Price { get; }
        public int RequiredLevel { get; }
    }

    /// <summary>
    /// Peintures, sols et lumières en vente. L'apparence de chaque style est décrite dans StyleBuilder, côté éditeur.
    /// Sans style choisi, chaque local garde son aspect d'origine.
    /// </summary>
    public static class StyleCatalog
    {
        private static readonly StyleDefinition[] Definitions =
        {
            new StyleDefinition("pc-neige", StyleTarget.Computer, "Blanc neige", 40, 1), new StyleDefinition("pc-noir", StyleTarget.Computer, "Noir mat", 60, 1),
            new StyleDefinition("pc-menthe", StyleTarget.Computer, "Menthe", 90, 2), new StyleDefinition("pc-corail", StyleTarget.Computer, "Corail", 90, 2),
            new StyleDefinition("pc-nuit", StyleTarget.Computer, "Bleu nuit", 160, 4), new StyleDefinition("pc-or", StyleTarget.Computer, "Or brossé", 2500, 9),

            new StyleDefinition("led-blanc", StyleTarget.DeskLight, "Blanc chaud", 35, 1), new StyleDefinition("led-bleu", StyleTarget.DeskLight, "Bleu", 55, 1),
            new StyleDefinition("led-violet", StyleTarget.DeskLight, "Violet", 55, 2), new StyleDefinition("led-corail", StyleTarget.DeskLight, "Corail", 55, 2),
            new StyleDefinition("led-vert", StyleTarget.DeskLight, "Vert", 55, 3),

            new StyleDefinition("chaise-noire", StyleTarget.Chair, "Noir", 45, 1), new StyleDefinition("chaise-rouge", StyleTarget.Chair, "Rouge", 65, 1),
            new StyleDefinition("chaise-bleue", StyleTarget.Chair, "Bleu roi", 65, 2), new StyleDefinition("chaise-creme", StyleTarget.Chair, "Crème", 80, 3),

            new StyleDefinition("mur-sauge", StyleTarget.Walls, "Vert sauge", 80, 1), new StyleDefinition("mur-ciel", StyleTarget.Walls, "Bleu ciel", 80, 1),
            new StyleDefinition("mur-terre", StyleTarget.Walls, "Terre cuite", 120, 2), new StyleDefinition("mur-nuit", StyleTarget.Walls, "Bleu nuit", 180, 3),
            new StyleDefinition("mur-brique", StyleTarget.Walls, "Briques", 650, 5), new StyleDefinition("mur-bois", StyleTarget.Walls, "Lambris", 900, 6),
            new StyleDefinition("mur-beton", StyleTarget.Walls, "Béton brut", 1400, 8),

            new StyleDefinition("sol-noyer", StyleTarget.Floor, "Parquet noyer", 150, 1), new StyleDefinition("sol-gris", StyleTarget.Floor, "Parquet gris", 150, 2),
            new StyleDefinition("sol-moquette", StyleTarget.Floor, "Moquette bleue", 220, 3), new StyleDefinition("sol-dalles", StyleTarget.Floor, "Dalles de pierre", 600, 5),
            new StyleDefinition("sol-beton", StyleTarget.Floor, "Béton ciré", 1200, 7),

            new StyleDefinition("facade-blanche", StyleTarget.Facade, "Enduit blanc", 300, 2), new StyleDefinition("facade-ocre", StyleTarget.Facade, "Enduit ocre", 300, 2),
            new StyleDefinition("facade-bleue", StyleTarget.Facade, "Enduit bleu gris", 350, 3), new StyleDefinition("facade-brique", StyleTarget.Facade, "Briques claires", 1200, 5),
            new StyleDefinition("facade-bois", StyleTarget.Facade, "Planches", 1800, 6), new StyleDefinition("facade-sombre", StyleTarget.Facade, "Bardage noir", 4500, 9),

            new StyleDefinition("porte-rouge", StyleTarget.Door, "Rouge", 70, 1), new StyleDefinition("porte-verte", StyleTarget.Door, "Vert sapin", 70, 1),
            new StyleDefinition("porte-bleue", StyleTarget.Door, "Bleu", 70, 2), new StyleDefinition("porte-noire", StyleTarget.Door, "Noir", 110, 3),

            new StyleDefinition("guirlande-chaude", StyleTarget.FacadeLights, "Blanc chaud", 90, 2), new StyleDefinition("guirlande-bleue", StyleTarget.FacadeLights, "Bleu glacier", 120, 3),
            new StyleDefinition("guirlande-fete", StyleTarget.FacadeLights, "Multicolore", 160, 4)
        };

        public static IReadOnlyList<StyleDefinition> All => Definitions;
        public static StyleDefinition Find(string id) => Definitions.FirstOrDefault(style => style.Id == id);
    }
}
