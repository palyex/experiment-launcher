using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Habitant à qui l'on livre des PC, à l'adresse du même numéro sur la carte.</summary>
    public sealed class CustomerDefinition
    {
        internal CustomerDefinition(string id, string name, string address, string wish, Region region = Region.Mountain, string island = null, bool wantsMini = false)
        {
            Region = region;
            Island = island;
            WantsMini = wantsMini;
            Id = id;
            Name = name;
            Address = address;
            Wish = wish;
        }

        public string Id { get; }
        public Region Region { get; }

        /// <summary>Île où il habite, ou null si l'on y va par la route.</summary>
        public string Island { get; }

        /// <summary>Vrai s'il n'a la place que pour un mini PC.</summary>
        public bool WantsMini { get; }

        /// <summary>Vrai s'il fait entrer le joueur, pour que le PC soit posé, branché et démarré chez lui.</summary>
        public bool WantsInstall => Region == Region.Islands;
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
            new CustomerDefinition("meteo", "La station météo", "8, route du Belvédère", "Calculer la météo du massif."),

            new CustomerDefinition("paillote", "La paillote de Moana", "1, quai du Lagon", "Prendre les commandes sans quitter le bar.", Region.Islands, wantsMini: true),
            new CustomerDefinition("voile", "L'école de voile", "2, quai du Lagon", "Suivre mes élèves en mer.", Region.Islands),
            new CustomerDefinition("tortues", "Le refuge des tortues", "3, île aux Tortues", "Reconnaître chaque tortue à ses taches.", Region.Islands, "île aux Tortues"),
            new CustomerDefinition("phare", "La gardienne du phare", "4, île du Phare", "Surveiller les passages, jour et nuit.", Region.Islands, "île du Phare", true),
            new CustomerDefinition("plongee", "Le club de plongée", "5, île des Coraux", "Cartographier le récif.", Region.Islands, "île des Coraux"),
            new CustomerDefinition("surf", "Nalu, champion de surf", "6, île de la Vague", "Prévoir la vague parfaite.", Region.Islands, "île de la Vague", true),
            new CustomerDefinition("pilotis", "Hôtel des Pilotis", "7, atoll des Pilotis", "Accueillir les voyageurs du monde entier.", Region.Islands, "atoll des Pilotis"),
            new CustomerDefinition("volcan", "L'observatoire du volcan", "8, île du Volcan", "Écouter gronder la montagne.", Region.Islands, "île du Volcan"),

            new CustomerDefinition("ramen", "Ramen Kuma", "1, rue des Lanternes", "Garder vingt bouillons à la bonne température.", Region.Japan),
            new CustomerDefinition("arcade", "Salle d'arcade Pikopiko", "2, rue des Lanternes", "Faire tourner quarante bornes à la fois.", Region.Japan),
            new CustomerDefinition("manga", "L'atelier de manga", "3, rue des Lanternes", "Encrer mes planches avant l'aube.", Region.Japan),
            new CustomerDefinition("the", "La maison de thé", "4, allée des Cerisiers", "Prévoir la floraison, au jour près.", Region.Japan),
            new CustomerDefinition("temple", "Le temple du Renard", "5, allée des Cerisiers", "Compter les vœux du Nouvel An.", Region.Japan),
            new CustomerDefinition("dojo", "Le dojo de maître Oda", "6, allée des Cerisiers", "Revoir chaque mouvement au ralenti.", Region.Japan),
            new CustomerDefinition("gare", "La gare d'Asagiri", "7, avenue de la Gare", "Que chaque train parte à la seconde.", Region.Japan),
            new CustomerDefinition("konbini", "Konbini 24", "8, avenue de la Gare", "Ne jamais manquer d'onigiris.", Region.Japan),
            new CustomerDefinition("robots", "Le laboratoire des robots", "9, avenue de la Gare", "Apprendre à marcher à notre robot.", Region.Japan),
            new CustomerDefinition("bains", "Les bains de la Source", "10, chemin du Torii", "Tenir l'eau à quarante et un degrés.", Region.Japan),
            new CustomerDefinition("jardin", "Le jardin des Carpes", "11, chemin du Torii", "Reconnaître chaque carpe par son nom.", Region.Japan),
            new CustomerDefinition("musique", "Studio Koto", "12, chemin du Torii", "Mêler le koto et la musique électronique.", Region.Japan)
        };

        /// <summary>Temps du premier démarrage chez le client : son IA s'installe sous ses yeux.</summary>
        public const double BootSeconds = 7;

        public static CustomerDefinition Find(string id) => All.FirstOrDefault(customer => customer.Id == id);

        /// <summary>Clients d'une région.</summary>
        public static IEnumerable<CustomerDefinition> In(Region region) => All.Where(customer => customer.Region == region);

        /// <summary>Temps entre deux livraisons pour rester dans la même tournée.</summary>
        public const double TourSeconds = 420;

        /// <summary>Plus grand nombre de livraisons récompensées dans une tournée.</summary>
        public const int LongestTour = 5;

        /// <summary>Pourboire, en part du prix : livré vite, sans une égratignure, et dans une tournée.</summary>
        /// <param name="left">Part du délai qui restait, de 0 à 1.</param>
        /// <param name="wear">État du PC, de 0 (intact) à 1.</param>
        /// <param name="tour">Rang dans la tournée, à partir de 1.</param>
        public static double TipShare(double left, double wear, int tour) =>
            wear > ScratchedWear ? 0 : (left >= FastShare ? 0.1 : 0) + (wear <= 0 ? 0.1 : 0) + 0.05 * (Math.Min(tour, LongestTour) - 1);

        /// <summary>Au-delà, le PC est rayé : ni pourboire, ni bon avis.</summary>
        public const double ScratchedWear = 0.3;

        /// <summary>Part du délai qui doit rester pour que la livraison compte comme rapide.</summary>
        public const double FastShare = 0.5;

        /// <summary>Un PC très abîmé est payé 40 % de moins.</summary>
        public static double PaidShare(double wear) => 1 - 0.4 * wear;

        /// <summary>Avis du client, de 1 à 5 étoiles.</summary>
        public static int Stars(double left, double wear)
        {
            int stars = wear <= 0.05 ? 5 : wear <= ScratchedWear ? 4 : wear <= 0.65 ? 3 : 2;
            return left < 0.1 ? stars - 1 : stars;
        }

        /// <summary>Mini PC que l'on peut demander, du plus simple au plus beau.</summary>
        public static IReadOnlyList<ProductKit> Minis(Func<ProductDefinition, RejectionReason> checkUnlocked) =>
            ProductKit.Minis.Where(kit => kit.Products.All(product => checkUnlocked(product) == RejectionReason.None)).ToArray();

        /// <summary>PC que l'on peut demander à un joueur : ceux dont il peut acheter toutes les pièces.</summary>
        public static IReadOnlyList<ProductKit> Models(Func<ProductDefinition, RejectionReason> checkUnlocked) =>
            ProductKit.All.Where(kit => kit.Products.All(product => checkUnlocked(product) == RejectionReason.None)).ToArray();

        public static int Compute(ProductKit kit) => Math.Max(1, (int)(kit.Products.Sum(product => product.Compute) * Tolerance));
        public static int Memory(ProductKit kit) => (int)(kit.AiMemory * Tolerance);
        public static Money Reward(ProductKit kit) => Money.FromEuros((long)Math.Ceiling(kit.Price.Cents * Margin / 1000) * 10);
    }
}
