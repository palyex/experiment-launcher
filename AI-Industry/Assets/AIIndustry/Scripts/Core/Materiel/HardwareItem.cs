namespace AIIndustry.Core
{
    public enum ItemPlace
    {
        /// <summary>Commandé, en route.</summary>
        InTransit = 0,
        /// <summary>Dans son carton, près de la porte.</summary>
        Parcel,
        /// <summary>Dans les mains du joueur : un seul objet à la fois.</summary>
        Carried,
        /// <summary>Dans le meuble de rangement.</summary>
        Stored,
        /// <summary>Monté dans la machine de l'établi.</summary>
        Installed
    }

    public interface IReadOnlyHardwareItem
    {
        int Id { get; }
        ProductDefinition Product { get; }
        ItemPlace Place { get; }

        /// <summary>Emplacement du carton près de la porte, réservé dès la commande.</summary>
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
