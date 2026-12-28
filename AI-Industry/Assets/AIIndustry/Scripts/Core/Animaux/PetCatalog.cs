using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Façon de se déplacer d'un animal.</summary>
    public enum PetMove { Walk, Hop, Waddle, Fly }

    public sealed class PetDefinition
    {
        internal PetDefinition(string id, string name, string pitch, int euros, int requiredLevel, PetMove move = PetMove.Walk, float size = 1f)
        {
            Id = id;
            Name = name;
            Pitch = pitch;
            Price = Money.FromEuros(euros);
            RequiredLevel = requiredLevel;
            Move = move;
            Size = size;
        }

        public string Id { get; }
        public string Name { get; }
        public string Pitch { get; }
        public Money Price { get; }
        public int RequiredLevel { get; }
        public PetMove Move { get; }

        /// <summary>Taille par rapport au dessin d'origine.</summary>
        public float Size { get; }
    }

    /// <summary>Animaux de l'animalerie, du plus courant au plus rare.</summary>
    public static class PetCatalog
    {
        public static IReadOnlyList<PetDefinition> All { get; } = new[]
        {
            new PetDefinition("poussin", "Poussin", "Tout petit, très bavard.", 90, 1, PetMove.Waddle, 0.8f),
            new PetDefinition("hamster", "Hamster", "Ses joues sont toujours pleines.", 120, 1, PetMove.Walk, 0.8f),
            new PetDefinition("lapin", "Lapin", "Il avance par petits bonds.", 180, 1, PetMove.Hop),
            new PetDefinition("chat-roux", "Chat roux", "Il fera la sieste sur vos PC.", 260, 2),
            new PetDefinition("chat-noir", "Chat noir", "Il porte chance, quoi qu'on dise.", 260, 2),
            new PetDefinition("chien-shiba", "Shiba", "La queue en boucle et le regard fier.", 340, 2),
            new PetDefinition("chien-dalmatien", "Dalmatien", "Vingt-deux taches, comptées.", 380, 2),
            new PetDefinition("canard", "Canard", "Il se dandine derrière vous.", 420, 3, PetMove.Waddle),
            new PetDefinition("grenouille", "Grenouille", "Elle aime la pluie.", 460, 3, PetMove.Hop, 0.9f),
            new PetDefinition("cochon", "Cochon", "Curieux de tout, surtout des cartons.", 560, 3),
            new PetDefinition("herisson", "Hérisson", "Piquant dehors, tendre dedans.", 640, 4, PetMove.Walk, 0.85f),
            new PetDefinition("tortue", "Tortue", "Elle finit toujours par arriver.", 700, 4),
            new PetDefinition("mouton", "Mouton", "Un nuage avec quatre pattes.", 820, 4),
            new PetDefinition("ecureuil", "Écureuil", "Plus de queue que d'écureuil.", 950, 5, PetMove.Hop),
            new PetDefinition("vache", "Vache", "Elle regarde passer les voitures.", 1200, 5, PetMove.Walk, 1.25f),
            new PetDefinition("renard", "Renard", "Rusé, et il le sait.", 1500, 5),
            new PetDefinition("perroquet", "Perroquet", "Il répète vos mots de passe.", 1900, 6, PetMove.Fly),
            new PetDefinition("hibou", "Hibou", "Il veille pendant l'entraînement.", 2300, 6, PetMove.Fly),
            new PetDefinition("loup", "Loup", "Calme, tant qu'on ne touche pas au PC.", 2900, 7, PetMove.Walk, 1.15f),
            new PetDefinition("pingouin", "Pingouin", "L'écharpe est incluse.", 3600, 7, PetMove.Waddle, 1.1f),
            new PetDefinition("koala", "Koala", "Il dort vingt heures par jour. Pas aujourd'hui.", 4400, 8),
            new PetDefinition("panda-roux", "Panda roux", "Le masque est d'origine.", 5600, 8),
            new PetDefinition("panda", "Panda", "Noir, blanc, et très gourmand.", 7500, 9, PetMove.Walk, 1.15f),
            new PetDefinition("axolotl", "Axolotl", "Il sourit tout le temps.", 9800, 9),
            new PetDefinition("abeille", "Abeille", "Elle vole autour de vos idées.", 14000, 10, PetMove.Fly, 0.8f),
            new PetDefinition("robot", "Chien robot", "Batterie incluse, aboiement en option.", 28000, 11),
            new PetDefinition("licorne", "Licorne", "La crinière change selon la lumière.", 60000, 12, PetMove.Walk, 1.2f),
            new PetDefinition("dragon", "Bébé dragon", "Il chauffe un peu. Éloignez-le des PC.", 150000, 14, PetMove.Fly, 1.15f)
        };

        public static PetDefinition Find(string id) => All.FirstOrDefault(pet => pet.Id == id);
    }
}
