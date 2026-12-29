namespace AIIndustry.Core
{
    public interface IReadOnlyComputer
    {
        /// <summary>Numéro donné à la pose du boîtier. Il ne change pas tant que le PC existe.</summary>
        int Id { get; }
        IReadOnlyComputerBuild Build { get; }

        /// <summary>Où il est posé. Sans intérêt tant qu'il est porté.</summary>
        Placement Placement { get; }
        bool IsCarried { get; }

        /// <summary>Ami qui le porte, ou null si c'est son propriétaire. N'a de sens que s'il est porté.</summary>
        PlayerId? Holder { get; }

        /// <summary>Vrai s'il est dans le véhicule du joueur, prêt à être livré.</summary>
        bool IsLoaded { get; }

        /// <summary>Client chez qui il est en train d'être installé, ou null.</summary>
        string AtCustomer { get; }

        /// <summary>Vrai s'il n'est pas à la maison : dans le véhicule, ou chez un client.</summary>
        bool IsAway { get; }

        /// <summary>Secoué pendant le transport : 0 intact, 1 très abîmé. L'allumer chez soi le remet en état.</summary>
        double Wear { get; }
        double Temperature { get; }

        /// <summary>1 à pleine vitesse, moins s'il est trop chaud.</summary>
        double Speed { get; }

        /// <summary>Réglage de l'écran du watercooling. Il reste au PC si l'on change de refroidisseur.</summary>
        ScreenFace ScreenFace { get; }
        ScreenTint ScreenTint { get; }
    }

    /// <summary>Un PC du joueur : son montage, sa place dans le local et sa température.</summary>
    public sealed class Computer : IReadOnlyComputer
    {
        internal Computer(int id, Placement placement)
        {
            Id = id;
            Placement = placement;
        }

        public int Id { get; }
        public ComputerBuild Build { get; } = new ComputerBuild();
        IReadOnlyComputerBuild IReadOnlyComputer.Build => Build;
        public Placement Placement { get; internal set; }
        public bool IsCarried { get; internal set; }
        public PlayerId? Holder { get; internal set; }
        public bool IsLoaded { get; internal set; }
        public string AtCustomer { get; internal set; }
        public bool IsAway => IsLoaded || AtCustomer != null;
        public double Temperature { get; internal set; } = EnergyCatalog.OutsideTemperature;
        public double Wear { get; internal set; }
        public double Speed => EnergyCatalog.SpeedAt(Temperature);
        public ScreenFace ScreenFace { get; internal set; }
        public ScreenTint ScreenTint { get; internal set; }

        /// <summary>Vrai entre l'annonce « trop chaud » et le retour à la normale.</summary>
        internal bool IsSlowed { get; set; }
    }
}
