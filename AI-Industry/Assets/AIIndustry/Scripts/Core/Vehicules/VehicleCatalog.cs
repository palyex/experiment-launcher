using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Partie d'un véhicule que l'on personnalise.</summary>
    public enum VehicleSlot { Paint = 0, Rims, Glow }

    /// <summary>Pièce que l'on améliore, d'un cran à la fois.</summary>
    public enum VehiclePart { Engine = 0, Tyres }

    public sealed class VehicleDefinition
    {
        internal VehicleDefinition(string id, string name, string pitch, int euros, int requiredLevel, float topSpeed, float acceleration, float grip, string paint, int cargo, float snowGrip, Region region = Region.Town, bool isBoat = false)
        {
            IsBoat = isBoat;
            Id = id;
            Name = name;
            Pitch = pitch;
            Price = Money.FromEuros(euros);
            RequiredLevel = requiredLevel;
            TopSpeed = topSpeed;
            Acceleration = acceleration;
            Grip = grip;
            OriginalPaint = paint;
            Cargo = cargo;
            SnowGrip = snowGrip;
            RequiredRegion = region;
        }

        public string Id { get; }

        /// <summary>Vrai s'il va sur l'eau : il s'amarre au ponton et reste dans sa région.</summary>
        public bool IsBoat { get; }
        public string Name { get; }
        public string Pitch { get; }
        public Money Price { get; }
        public int RequiredLevel { get; }

        /// <summary>En km/h, sans amélioration.</summary>
        public float TopSpeed { get; }

        /// <summary>En mètres par seconde carrée.</summary>
        public float Acceleration { get; }

        /// <summary>Tenue de route : vitesse à laquelle il tourne et freine, 1 pour la citadine.</summary>
        public float Grip { get; }
        public string OriginalPaint { get; }

        /// <summary>Nombre de PC qu'il transporte.</summary>
        public int Cargo { get; }

        /// <summary>Places de son coffre : un carton ou une pièce en prend une, un PC BoxesPerComputer.</summary>
        public int Space => Cargo * VehicleCatalog.BoxesPerComputer;

        /// <summary>Places assises, conducteur compris.</summary>
        public int Seats => 2;

        /// <summary>Part de sa tenue de route qui lui reste sur la neige.</summary>
        public float SnowGrip { get; }
        public Region RequiredRegion { get; }
    }

    public sealed class VehicleOption
    {
        internal VehicleOption(string id, VehicleSlot slot, string name, int euros)
        {
            Id = id;
            Slot = slot;
            Name = name;
            Price = Money.FromEuros(euros);
        }

        public string Id { get; }
        public VehicleSlot Slot { get; }
        public string Name { get; }
        public Money Price { get; }
    }

    /// <summary>Véhicules, peintures, jantes et néons en vente. Leurs couleurs et modèles sont décrits côté éditeur.</summary>
    public static class VehicleCatalog
    {
        public const int MaxUpgrade = 3, BoxesPerComputer = 4;

        /// <summary>Jantes et néon d'origine : rien à acheter.</summary>
        public const string OriginalRims = "jantes-alu", NoGlow = "neon-aucun";

        private static readonly int[] UpgradePercents = { 25, 45, 80 };

        public static IReadOnlyList<VehicleDefinition> All { get; } = new[]
        {
            new VehicleDefinition("quad", "Quad", "Petit prix, il se faufile partout.", 900, 3, 52, 6.5f, 1.25f, "peinture-orange", 1, 0.75f),
            new VehicleDefinition("voiture", "Citadine", "Rapide et confortable, la bonne à tout faire.", 2800, 5, 78, 6f, 1f, "peinture-bleue", 2, 0.5f),
            new VehicleDefinition("camion", "Petit camion", "Lourd et imposant. Personne ne vous manquera.", 9500, 8, 66, 4.2f, 0.75f, "peinture-blanche", 4, 0.6f),
            new VehicleDefinition("montagne", "Tout-terrain", "Quatre roues motrices et une benne. La neige ne l'arrête pas.", 380000, 4, 92, 7f, 1.05f, "peinture-rouge", 3, 0.95f, Region.Mountain),
            new VehicleDefinition("chenillette", "Chenillette", "Des chenilles et une grande soute : six PC, ou tout votre déménagement.", 1650000, 12, 60, 5.5f, 1f, "peinture-orange", 6, 1.1f, Region.Mountain),
            new VehicleDefinition("barque", "Barque à moteur", "Petite, stable et pas chère. De quoi rejoindre les premières îles.", 900000, 1, 34, 2.6f, 1.05f, "peinture-verte", 1, 1f, Region.Islands, true),
            new VehicleDefinition("horsbord", "Hors-bord", "Il décolle sur les vagues. Tenez bien vos PC.", 12000000, 6, 86, 6.5f, 1.2f, "peinture-blanche", 2, 1f, Region.Islands, true),
            new VehicleDefinition("caboteur", "Bateau de livraison", "Un pont immense et une coque lourde : huit PC, et presque aucune secousse.", 65000000, 11, 46, 2.4f, 0.8f, "peinture-bleue", 8, 1f, Region.Islands, true)
        };

        public static IReadOnlyList<VehicleOption> Options { get; } = new[]
        {
            new VehicleOption("peinture-bleue", VehicleSlot.Paint, "Bleu", 120), new VehicleOption("peinture-rouge", VehicleSlot.Paint, "Rouge", 120),
            new VehicleOption("peinture-orange", VehicleSlot.Paint, "Orange", 120), new VehicleOption("peinture-jaune", VehicleSlot.Paint, "Jaune", 120),
            new VehicleOption("peinture-verte", VehicleSlot.Paint, "Vert anglais", 120), new VehicleOption("peinture-rose", VehicleSlot.Paint, "Rose", 150),
            new VehicleOption("peinture-blanche", VehicleSlot.Paint, "Blanc", 120), new VehicleOption("peinture-grise", VehicleSlot.Paint, "Gris titane", 180),
            new VehicleOption("peinture-noire", VehicleSlot.Paint, "Noir profond", 240), new VehicleOption("peinture-or", VehicleSlot.Paint, "Or", 6000),

            new VehicleOption(OriginalRims, VehicleSlot.Rims, "Aluminium", 0), new VehicleOption("jantes-noires", VehicleSlot.Rims, "Noires", 220),
            new VehicleOption("jantes-blanches", VehicleSlot.Rims, "Blanches", 220), new VehicleOption("jantes-cuivre", VehicleSlot.Rims, "Cuivre", 420),
            new VehicleOption("jantes-or", VehicleSlot.Rims, "Or", 3000),

            new VehicleOption(NoGlow, VehicleSlot.Glow, "Sans néon", 0), new VehicleOption("neon-bleu", VehicleSlot.Glow, "Néon bleu", 650),
            new VehicleOption("neon-violet", VehicleSlot.Glow, "Néon violet", 650), new VehicleOption("neon-vert", VehicleSlot.Glow, "Néon vert", 650),
            new VehicleOption("neon-rouge", VehicleSlot.Glow, "Néon rouge", 650)
        };

        /// <summary>Le plus grand coffre, en places.</summary>
        public static int LargestSpace => All.Max(item => item.Space);

        public static VehicleDefinition Find(string id) => All.FirstOrDefault(item => item.Id == id);
        public static VehicleOption FindOption(string id) => Options.FirstOrDefault(item => item.Id == id);

        /// <param name="level">Cran visé, de 1 à MaxUpgrade.</param>
        public static Money UpgradePrice(VehicleDefinition vehicle, int level) => Money.FromCents(vehicle.Price.Cents * UpgradePercents[level - 1] / 100);
    }
}
