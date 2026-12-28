using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Partie du personnage que l'on change. Chacune a toujours un choix, le premier du catalogue étant offert.</summary>
    public enum AvatarSlot { Skin = 0, Top, TopColor, Bottom, Hat, Glasses, Back, Hair, HairColor, Face, Shoes }

    public sealed class AvatarItem
    {
        internal AvatarItem(string id, AvatarSlot slot, string name, int euros = 0, int requiredLevel = 1, bool coversHair = false, bool hasOwnColour = false)
        {
            Id = id;
            Slot = slot;
            Name = name;
            Price = Money.FromEuros(euros);
            RequiredLevel = requiredLevel;
            CoversHair = coversHair;
            HasOwnColour = hasOwnColour;
        }

        public string Id { get; }
        public AvatarSlot Slot { get; }
        public string Name { get; }
        public Money Price { get; }
        public int RequiredLevel { get; }

        /// <summary>Chapeau qui couvre le dessus de la tête : seul le bas des cheveux dépasse.</summary>
        public bool CoversHair { get; }

        /// <summary>Haut qui garde sa couleur, quelle que soit celle choisie.</summary>
        public bool HasOwnColour { get; }
    }

    /// <summary>Ce que vend le magasin de vêtements. Les couleurs de peau sont gratuites.</summary>
    public static class AvatarCatalog
    {
        public static IReadOnlyList<AvatarItem> All { get; } = new[]
        {
            new AvatarItem("peau-jaune", AvatarSlot.Skin, "Jaune"), new AvatarItem("peau-orange", AvatarSlot.Skin, "Orange"), new AvatarItem("peau-corail", AvatarSlot.Skin, "Corail"),
            new AvatarItem("peau-rose", AvatarSlot.Skin, "Rose"), new AvatarItem("peau-violette", AvatarSlot.Skin, "Violet"), new AvatarItem("peau-bleue", AvatarSlot.Skin, "Bleu"),
            new AvatarItem("peau-turquoise", AvatarSlot.Skin, "Turquoise"), new AvatarItem("peau-verte", AvatarSlot.Skin, "Vert"), new AvatarItem("peau-blanche", AvatarSlot.Skin, "Blanc"),
            new AvatarItem("peau-noire", AvatarSlot.Skin, "Noir"), new AvatarItem("peau-menthe", AvatarSlot.Skin, "Menthe"), new AvatarItem("peau-lavande", AvatarSlot.Skin, "Lavande"),
            new AvatarItem("peau-chocolat", AvatarSlot.Skin, "Chocolat"), new AvatarItem("peau-sable", AvatarSlot.Skin, "Sable"), new AvatarItem("peau-argent", AvatarSlot.Skin, "Argent", 12000, 9),
            new AvatarItem("peau-or", AvatarSlot.Skin, "Or", 90000, 13),

            new AvatarItem("cheveux-aucun", AvatarSlot.Hair, "Rien"), new AvatarItem("cheveux-courts", AvatarSlot.Hair, "Courts", 40), new AvatarItem("cheveux-longs", AvatarSlot.Hair, "Longs", 40),
            new AvatarItem("cheveux-couettes", AvatarSlot.Hair, "Couettes", 60), new AvatarItem("cheveux-chignon", AvatarSlot.Hair, "Chignon", 60), new AvatarItem("cheveux-pics", AvatarSlot.Hair, "En pics", 90, 2),
            new AvatarItem("cheveux-afro", AvatarSlot.Hair, "Afro", 90, 2), new AvatarItem("cheveux-crete", AvatarSlot.Hair, "Crête", 150, 3),

            new AvatarItem("teinture-brun", AvatarSlot.HairColor, "Brun"), new AvatarItem("teinture-noir", AvatarSlot.HairColor, "Noir"), new AvatarItem("teinture-blond", AvatarSlot.HairColor, "Blond"),
            new AvatarItem("teinture-roux", AvatarSlot.HairColor, "Roux"), new AvatarItem("teinture-blanc", AvatarSlot.HairColor, "Blanc"), new AvatarItem("teinture-rose", AvatarSlot.HairColor, "Rose", 35),
            new AvatarItem("teinture-bleu", AvatarSlot.HairColor, "Bleu", 35), new AvatarItem("teinture-vert", AvatarSlot.HairColor, "Vert", 35),

            new AvatarItem("visage-aucun", AvatarSlot.Face, "Rien"), new AvatarItem("visage-sourire", AvatarSlot.Face, "Sourire", 10), new AvatarItem("visage-joues", AvatarSlot.Face, "Joues roses", 20),
            new AvatarItem("visage-rousseur", AvatarSlot.Face, "Taches de rousseur", 20), new AvatarItem("visage-moustache", AvatarSlot.Face, "Moustache", 45), new AvatarItem("visage-barbe", AvatarSlot.Face, "Barbe", 80, 2),
            new AvatarItem("visage-etoile", AvatarSlot.Face, "Étoile dorée", 260, 4),

            new AvatarItem("haut-aucun", AvatarSlot.Top, "Rien"), new AvatarItem("haut-tshirt", AvatarSlot.Top, "T-shirt", 45), new AvatarItem("haut-sweat", AvatarSlot.Top, "Sweat à capuche", 120, 2),
            new AvatarItem("haut-gilet", AvatarSlot.Top, "Gilet de chantier", 180, 4, hasOwnColour: true), new AvatarItem("haut-costume", AvatarSlot.Top, "Costume", 1500, 8),
            new AvatarItem("haut-maillot", AvatarSlot.Top, "Maillot numéro 7", 75), new AvatarItem("haut-pull", AvatarSlot.Top, "Pull d'hiver", 140, 2), new AvatarItem("haut-bomber", AvatarSlot.Top, "Blouson", 320, 4),
            new AvatarItem("haut-blouse", AvatarSlot.Top, "Blouse de laboratoire", 420, 5, hasOwnColour: true),

            new AvatarItem("tissu-blanc", AvatarSlot.TopColor, "Blanc"), new AvatarItem("tissu-noir", AvatarSlot.TopColor, "Noir", 25), new AvatarItem("tissu-rouge", AvatarSlot.TopColor, "Rouge", 25),
            new AvatarItem("tissu-bleu", AvatarSlot.TopColor, "Bleu", 25), new AvatarItem("tissu-vert", AvatarSlot.TopColor, "Vert", 25), new AvatarItem("tissu-violet", AvatarSlot.TopColor, "Violet", 25),
            new AvatarItem("tissu-orange", AvatarSlot.TopColor, "Orange", 25), new AvatarItem("tissu-or", AvatarSlot.TopColor, "Or", 2500, 9),

            new AvatarItem("bas-aucun", AvatarSlot.Bottom, "Rien"), new AvatarItem("bas-jean", AvatarSlot.Bottom, "Jean", 60), new AvatarItem("bas-noir", AvatarSlot.Bottom, "Pantalon noir", 60),
            new AvatarItem("bas-beige", AvatarSlot.Bottom, "Pantalon beige", 60), new AvatarItem("bas-rouge", AvatarSlot.Bottom, "Jogging rouge", 80, 2),
            new AvatarItem("bas-gris", AvatarSlot.Bottom, "Jogging gris", 80, 2), new AvatarItem("bas-blanc", AvatarSlot.Bottom, "Pantalon blanc", 70), new AvatarItem("bas-kaki", AvatarSlot.Bottom, "Pantalon kaki", 70),
            new AvatarItem("court-bleu", AvatarSlot.Bottom, "Short bleu", 50), new AvatarItem("court-rouge", AvatarSlot.Bottom, "Short rouge", 50), new AvatarItem("court-vert", AvatarSlot.Bottom, "Short vert", 50),

            new AvatarItem("pieds-aucun", AvatarSlot.Shoes, "Rien"), new AvatarItem("pieds-baskets", AvatarSlot.Shoes, "Baskets", 80), new AvatarItem("pieds-chaussons", AvatarSlot.Shoes, "Chaussons lapin", 65),
            new AvatarItem("pieds-bottes", AvatarSlot.Shoes, "Bottes fourrées", 130, 2), new AvatarItem("pieds-palmes", AvatarSlot.Shoes, "Palmes", 95, 3), new AvatarItem("pieds-patins", AvatarSlot.Shoes, "Patins à roulettes", 210, 4),
            new AvatarItem("pieds-mocassins", AvatarSlot.Shoes, "Mocassins vernis", 650, 7),

            new AvatarItem("tete-aucun", AvatarSlot.Hat, "Rien"), new AvatarItem("tete-casquette", AvatarSlot.Hat, "Casquette", 55, 1, true), new AvatarItem("tete-bonnet", AvatarSlot.Hat, "Bonnet", 55, 1, true),
            new AvatarItem("tete-casque-audio", AvatarSlot.Hat, "Casque audio", 190, 3), new AvatarItem("tete-chantier", AvatarSlot.Hat, "Casque de chantier", 140, 4, true),
            new AvatarItem("tete-haut-de-forme", AvatarSlot.Hat, "Haut-de-forme", 900, 7, true), new AvatarItem("tete-couronne", AvatarSlot.Hat, "Couronne", 25000, 12),
            new AvatarItem("tete-bob", AvatarSlot.Hat, "Bob", 45, 1, true), new AvatarItem("tete-oreilles", AvatarSlot.Hat, "Oreilles de chat", 70, 2), new AvatarItem("tete-fete", AvatarSlot.Hat, "Chapeau de fête", 35),
            new AvatarItem("tete-chef", AvatarSlot.Hat, "Toque de chef", 160, 3, true), new AvatarItem("tete-cowboy", AvatarSlot.Hat, "Chapeau de cow-boy", 240, 4, true), new AvatarItem("tete-viking", AvatarSlot.Hat, "Casque viking", 480, 5, true),
            new AvatarItem("tete-sorcier", AvatarSlot.Hat, "Chapeau de sorcier", 780, 6, true), new AvatarItem("tete-aureole", AvatarSlot.Hat, "Auréole", 6000, 10),

            new AvatarItem("yeux-aucun", AvatarSlot.Glasses, "Rien"), new AvatarItem("yeux-rondes", AvatarSlot.Glasses, "Lunettes rondes", 70), new AvatarItem("yeux-soleil", AvatarSlot.Glasses, "Lunettes de soleil", 110, 2),
            new AvatarItem("yeux-virtuel", AvatarSlot.Glasses, "Casque virtuel", 1200, 6), new AvatarItem("yeux-coeurs", AvatarSlot.Glasses, "Lunettes cœurs", 85), new AvatarItem("yeux-pixels", AvatarSlot.Glasses, "Lunettes pixel", 150, 3),
            new AvatarItem("yeux-ski", AvatarSlot.Glasses, "Masque de ski", 190, 4), new AvatarItem("yeux-monocle", AvatarSlot.Glasses, "Monocle", 1100, 8),

            new AvatarItem("dos-aucun", AvatarSlot.Back, "Rien"), new AvatarItem("dos-sac", AvatarSlot.Back, "Sac à dos", 90), new AvatarItem("dos-cape", AvatarSlot.Back, "Cape", 750, 5),
            new AvatarItem("dos-guitare", AvatarSlot.Back, "Guitare", 380, 3), new AvatarItem("dos-papillon", AvatarSlot.Back, "Ailes de papillon", 1400, 6), new AvatarItem("dos-ailes", AvatarSlot.Back, "Ailes d'ange", 5500, 9),
            new AvatarItem("dos-reacteur", AvatarSlot.Back, "Réacteur dorsal", 18000, 11)
        };

        public static AvatarItem Find(string id) => All.FirstOrDefault(item => item.Id == id);
        public static AvatarItem Default(AvatarSlot slot) => All.First(item => item.Slot == slot);
    }
}
