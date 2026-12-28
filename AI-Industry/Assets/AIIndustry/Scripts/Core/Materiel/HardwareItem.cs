namespace AIIndustry.Core
{
    public enum ItemPlace
    {
        /// <summary>Commandé, en route.</summary>
        InTransit = 0,
        /// <summary>Dans son carton, devant la maison.</summary>
        Parcel,
        /// <summary>Encore emballé, dans les bras du joueur : il porte tous ses cartons en une fois.</summary>
        Carried,
        /// <summary>Déballé et rangé dans l'armoire.</summary>
        Stored,
        /// <summary>Monté dans la machine.</summary>
        Installed,
        /// <summary>Déballé, dans la main du joueur.</summary>
        Held,
        /// <summary>Dans son carton fermé, posé dans le local.</summary>
        Boxed,
        /// <summary>Déballé, posé dans le local.</summary>
        Loose,
        /// <summary>Dans son carton fermé, dans le coffre du véhicule.</summary>
        LoadedBox,
        /// <summary>Déballé, dans le coffre du véhicule.</summary>
        LoadedPart
    }

    public interface IReadOnlyHardwareItem
    {
        int Id { get; }
        ProductDefinition Product { get; }
        ItemPlace Place { get; }

        /// <summary>Emplacement du carton devant la maison, réservé dès la commande.</summary>
        int ParcelSlot { get; }
        double SecondsLeft { get; }

        /// <summary>Endroit où il est posé dans le local, s'il l'est.</summary>
        Placement Placement { get; }

        /// <summary>Multiprise posée : nom de ses prises, ou null.</summary>
        string StripId { get; }

        /// <summary>Multiprise posée : prise murale où elle est branchée, ou null si elle n'a pas de courant.</summary>
        string WallSocket { get; }
    }

    /// <summary>Un composant possédé par un joueur. Il existe toujours à un seul endroit.</summary>
    public sealed class HardwareItem : IReadOnlyHardwareItem
    {
        internal HardwareItem(int id, ProductDefinition product, ItemPlace place)
        {
            Id = id;
            Product = product;
            Place = place;
        }

        public int Id { get; }
        public ProductDefinition Product { get; }
        public ItemPlace Place { get; internal set; }

        /// <summary>Ami qui la tient, ou null si c'est son propriétaire. N'a de sens que dans des mains.</summary>
        public PlayerId? Holder { get; internal set; }
        public int ParcelSlot { get; internal set; }
        public double SecondsLeft { get; internal set; }
        public Placement Placement { get; internal set; }
        public string StripId { get; internal set; }
        public string WallSocket { get; internal set; }
    }

    public interface IReadOnlyEmptyBox
    {
        int Id { get; }

        /// <summary>Ce que le carton contenait : il en garde la taille.</summary>
        ComponentCategory Content { get; }

        /// <summary>Vrai pour un carton de pièce de serveur, bien plus grand.</summary>
        bool IsLarge { get; }
        bool IsCarried { get; }
        Placement Placement { get; }
    }

    /// <summary>Carton vide : il encombre le local tant que le joueur ne l'a pas jeté.</summary>
    public sealed class EmptyBox : IReadOnlyEmptyBox
    {
        internal EmptyBox(int id, ComponentCategory content, bool isLarge, Placement placement)
        {
            Id = id;
            IsLarge = isLarge;
            Content = content;
            Placement = placement;
        }

        public int Id { get; }
        public ComponentCategory Content { get; }
        public bool IsLarge { get; }
        public bool IsCarried { get; internal set; }
        internal PlayerId? Holder { get; set; }
        public Placement Placement { get; internal set; }
    }
}
