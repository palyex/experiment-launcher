using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Habitant de la montagne à qui l'on livre des PC, à l'adresse du même numéro sur la carte.</summary>
    public sealed class CustomerDefinition
    {
        internal CustomerDefinition(string id, string name, string address, string wish)
        {
            Id = id;
            Name = name;
            Address = address;
            Wish = wish;
        }

        public string Id { get; }
        public string Name { get; }
        public string Address { get; }

        /// <summary>Ce qu'il veut faire de son PC, dans ses mots.</summary>
        public string Wish { get; }
    }

    /// <summary>Clients et prix des PC à livrer.</summary>
    public static class OrderCatalog
    {
        /// <summary>Ce que le client paie, par rapport au prix des pièces d'un PC qui convient.</summary>
        public const double Margin = 1.75;

        /// <summary>Le PC demandé est un peu moins puissant que le kit qui sert de modèle : on peut faire autrement, et moins cher.</summary>
        private const double Tolerance = 0.9;

        /// <summary>Temps pour livrer, en secondes de jeu.</summary>
        public const double DeliverySeconds = 1500;

        public static IReadOnlyList<CustomerDefinition> All { get; } = new[]
        {
            new CustomerDefinition("boulanger", "Le Fournil des Cimes", "1, place du Village", "Suivre mes commandes de brioches."),
            new CustomerDefinition("ecole", "L'école du village", "2, place du Village", "Faire découvrir l'IA aux enfants."),
            new CustomerDefinition("monteuse", "Inès, monteuse vidéo", "3, montée des Sapins", "Monter mes films de ski."),
            new CustomerDefinition("guide", "Le bureau des guides", "4, montée des Sapins", "Prévoir les avalanches."),
            new CustomerDefinition("musicien", "Malo, musicien", "5, chemin du Torrent", "Enregistrer mon album au calme."),
            new CustomerDefinition("hotel", "Hôtel du Grand Pic", "6, chemin du Torrent", "Gérer cent vingt chambres."),
            new CustomerDefinition("station", "La station de ski", "7, route du Belvédère", "Piloter les remontées."),
            new CustomerDefinition("meteo", "La station météo", "8, route du Belvédère", "Calculer la météo du massif.")
        };

        public static CustomerDefinition Find(string id) => All.FirstOrDefault(customer => customer.Id == id);

        /// <summary>PC que l'on peut demander à un joueur : ceux dont il peut acheter toutes les pièces.</summary>
        public static IReadOnlyList<ProductKit> Models(Func<ProductDefinition, RejectionReason> checkUnlocked) =>
            ProductKit.All.Where(kit => kit.Products.All(product => checkUnlocked(product) == RejectionReason.None)).ToArray();

        public static int Compute(ProductKit kit) => Math.Max(1, (int)(kit.Products.Sum(product => product.Compute) * Tolerance));
        public static int Memory(ProductKit kit) => (int)(kit.AiMemory * Tolerance);
        public static Money Reward(ProductKit kit) => Money.FromEuros((long)Math.Ceiling(kit.Price.Cents * Margin / 1000) * 10);
    }
}
