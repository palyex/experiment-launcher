namespace AIIndustry.Core
{
    public enum ComponentCategory
    {
        Case = 0,
        Motherboard,
        Processor,
        Cooler,
        Memory,
        Storage,
        PowerSupply,
        GraphicsCard,
        /// <summary>Gaines de couleur, facultatives : l'alimentation est livrée avec des câbles noirs.</summary>
        Cables,
        /// <summary>Câble d'alimentation, du PC à une prise murale.</summary>
        PowerCord,
        /// <summary>Câble internet, du PC à la box.</summary>
        NetworkCable,
        /// <summary>Multiprise : elle se pose au sol, se branche au mur et sert plusieurs PC. Ne se monte pas dans un PC.</summary>
        PowerStrip,
        /// <summary>Petit porte-clés accroché en haut d'un PC. Purement décoratif.</summary>
        Charm
    }

    /// <summary>Taille d'une carte mère : une grande ne rentre pas dans un boîtier compact.</summary>
    public enum BoardFormat
    {
        Compact = 1,
        Standard = 2
    }

    /// <summary>
    /// Fiche d'un produit de la boutique. Seules les valeurs utiles à sa catégorie sont remplies.
    /// </summary>
    public sealed class ProductDefinition
    {
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public ComponentCategory Category { get; internal set; }
        public Money Price { get; internal set; }

        /// <summary>Support du processeur : carte mère et processeur doivent avoir le même.</summary>
        public string Socket { get; internal set; }

        /// <summary>Génération de mémoire : carte mère et mémoire doivent avoir la même.</summary>
        public string MemoryType { get; internal set; }

        /// <summary>Carte mère : sa taille. Boîtier : la plus grande qu'il accepte.</summary>
        public BoardFormat Format { get; internal set; }

        /// <summary>Carte graphique et câble : sa longueur. Boîtier : la place disponible.</summary>
        public int LengthMm { get; internal set; }

        /// <summary>Consommation, en watts.</summary>
        public int WattsUsed { get; internal set; }

        /// <summary>Alimentation : watts fournis. Refroidisseur : watts de chaleur évacués.</summary>
        public int Capacity { get; internal set; }

        /// <summary>Mémoire ou stockage, en Go.</summary>
        public int Gigabytes { get; internal set; }

        /// <summary>Watercooling dont la pompe porte un écran.</summary>
        public bool HasScreen { get; internal set; }

        /// <summary>Processeur capable d'afficher une image sans carte graphique.</summary>
        public bool HasGraphics { get; internal set; }

        /// <summary>Puissance de calcul pour l'IA : ce qu'une seconde de travail fait avancer.</summary>
        public int Compute { get; internal set; }

        /// <summary>Multiprise : nombre de prises.</summary>
        public int Outlets { get; internal set; }

        /// <summary>Pièce de serveur : elle ne va que dans une baie, et une baie n'accepte qu'elles.</summary>
        public bool IsServer { get; internal set; }

        /// <summary>Pièce de mini PC : elle ne va que dans un mini boîtier, et il n'accepte qu'elles.</summary>
        public bool IsMini { get; internal set; }

        /// <summary>Boîtier : places que le PC monté prend dans un coffre.</summary>
        public int TrunkSpace => IsMini ? 1 : VehicleCatalog.BoxesPerComputer;

        /// <summary>Série limitée dont elle fait partie, ou null. Un PC de série limitée est scellé : ni démontage, ni vente.</summary>
        public string Edition { get; internal set; }

        /// <summary>Taille du PC monté, par rapport à un PC normal. Une pièce de mini PC a la taille de son boîtier.</summary>
        public float Scale { get; internal set; } = 1f;

        /// <summary>Niveau à atteindre pour l'acheter.</summary>
        public int RequiredLevel { get; internal set; } = 1;

        /// <summary>Local à posséder pour l'acheter.</summary>
        public Premises RequiredPremises { get; internal set; } = Premises.Bedroom;

        /// <summary>Région où l'on commence à le vendre.</summary>
        public Region RequiredRegion { get; internal set; }
    }
}
