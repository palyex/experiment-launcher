using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Partie du personnage que l'on change. Chacune a toujours un choix, le premier du catalogue étant offert.</summary>
    public enum AvatarSlot { Skin = 0, Top, TopColor, Bottom, Hat, Glasses, Back }

    public sealed class AvatarItem
    {
        internal AvatarItem(string id, AvatarSlot slot, string name, int euros = 0, int requiredLevel = 1)
        {
            Id = id;
            Slot = slot;
            Name = name;
            Price = Money.FromEuros(euros);
            RequiredLevel = requiredLevel;
        }

        public string Id { get; }
        public AvatarSlot Slot { get; }
        public string Name { get; }
        public Money Price { get; }
        public int RequiredLevel { get; }
    }

    /// <summary>Ce que vend le magasin de vêtements. Les couleurs de peau sont gratuites.</summary>
    public static class AvatarCatalog
    {
        public static IReadOnlyList<AvatarItem> All { get; } = new[]
        {
            new AvatarItem("peau-jaune", AvatarSlot.Skin, "Jaune"), new AvatarItem("peau-orange", AvatarSlot.Skin, "Orange"), new AvatarItem("peau-corail", AvatarSlot.Skin, "Corail"),
            new AvatarItem("peau-rose", AvatarSlot.Skin, "Rose"), new AvatarItem("peau-violette", AvatarSlot.Skin, "Violet"), new AvatarItem("peau-bleue", AvatarSlot.Skin, "Bleu"),
            new AvatarItem("peau-turquoise", AvatarSlot.Skin, "Turquoise"), new AvatarItem("peau-verte", AvatarSlot.Skin, "Vert"), new AvatarItem("peau-blanche", AvatarSlot.Skin, "Blanc"),
            new AvatarItem("peau-noire", AvatarSlot.Skin, "Noir"),

            new AvatarItem("haut-aucun", AvatarSlot.Top, "Rien"), new AvatarItem("haut-tshirt", AvatarSlot.Top, "T-shirt", 45), new AvatarItem("haut-sweat", AvatarSlot.Top, "Sweat à capuche", 120, 2),
            new AvatarItem("haut-gilet", AvatarSlot.Top, "Gilet de chantier", 180, 4), new AvatarItem("haut-costume", AvatarSlot.Top, "Costume", 1500, 8),

            new AvatarItem("tissu-blanc", AvatarSlot.TopColor, "Blanc"), new AvatarItem("tissu-noir", AvatarSlot.TopColor, "Noir", 25), new AvatarItem("tissu-rouge", AvatarSlot.TopColor, "Rouge", 25),
            new AvatarItem("tissu-bleu", AvatarSlot.TopColor, "Bleu", 25), new AvatarItem("tissu-vert", AvatarSlot.TopColor, "Vert", 25), new AvatarItem("tissu-violet", AvatarSlot.TopColor, "Violet", 25),
            new AvatarItem("tissu-orange", AvatarSlot.TopColor, "Orange", 25), new AvatarItem("tissu-or", AvatarSlot.TopColor, "Or", 2500, 9),

            new AvatarItem("bas-aucun", AvatarSlot.Bottom, "Rien"), new AvatarItem("bas-jean", AvatarSlot.Bottom, "Jean", 60), new AvatarItem("bas-noir", AvatarSlot.Bottom, "Pantalon noir", 60),
            new AvatarItem("bas-beige", AvatarSlot.Bottom, "Pantalon beige", 60), new AvatarItem("bas-rouge", AvatarSlot.Bottom, "Jogging rouge", 80, 2),

            new AvatarItem("tete-aucun", AvatarSlot.Hat, "Rien"), new AvatarItem("tete-casquette", AvatarSlot.Hat, "Casquette", 55), new AvatarItem("tete-bonnet", AvatarSlot.Hat, "Bonnet", 55),
            new AvatarItem("tete-casque-audio", AvatarSlot.Hat, "Casque audio", 190, 3), new AvatarItem("tete-chantier", AvatarSlot.Hat, "Casque de chantier", 140, 4),
            new AvatarItem("tete-haut-de-forme", AvatarSlot.Hat, "Haut-de-forme", 900, 7), new AvatarItem("tete-couronne", AvatarSlot.Hat, "Couronne", 25000, 12),

            new AvatarItem("yeux-aucun", AvatarSlot.Glasses, "Rien"), new AvatarItem("yeux-rondes", AvatarSlot.Glasses, "Lunettes rondes", 70), new AvatarItem("yeux-soleil", AvatarSlot.Glasses, "Lunettes de soleil", 110, 2),
            new AvatarItem("yeux-virtuel", AvatarSlot.Glasses, "Casque virtuel", 1200, 6),

            new AvatarItem("dos-aucun", AvatarSlot.Back, "Rien"), new AvatarItem("dos-sac", AvatarSlot.Back, "Sac à dos", 90), new AvatarItem("dos-cape", AvatarSlot.Back, "Cape", 750, 5)
        };

        public static AvatarItem Find(string id) => All.FirstOrDefault(item => item.Id == id);
        public static AvatarItem Default(AvatarSlot slot) => All.First(item => item.Slot == slot);
    }
}
