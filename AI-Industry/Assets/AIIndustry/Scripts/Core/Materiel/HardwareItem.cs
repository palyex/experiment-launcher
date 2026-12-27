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
        /// <summary>Déballé et rangé : prêt à être monté.</summary>
        Stored,
        /// <summary>Monté dans la machine de l'établi.</summary>
        Installed
    }

    public interface IReadOnlyHardwareItem
    {
        int Id { get; }
        ProductDefinition Product { get; }
        ItemPlace Place { get; }

        /// <summary>Emplacement du carton devant la maison, réservé dès la commande.</summary>
        int ParcelSlot { get; }
        double SecondsLeft { get; }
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
        public int ParcelSlot { get; internal set; }
        public double SecondsLeft { get; internal set; }
    }
}
