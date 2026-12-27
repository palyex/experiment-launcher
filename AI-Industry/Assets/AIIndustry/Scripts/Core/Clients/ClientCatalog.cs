using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum ContractSize
    {
        Small = 0,
        Medium,
        Large
    }

    /// <summary>Un client du quartier. Il ne s'intéresse qu'à une sorte d'IA.</summary>
    public sealed class ClientDefinition
    {
        internal ClientDefinition(string id, AiKind kind, ContractSize size, int minVersion)
        {
            Id = id;
            Kind = kind;
            Size = size;
            MinVersion = minVersion;
        }

        public string Id { get; }
        public AiKind Kind { get; }
        public ContractSize Size { get; }

        /// <summary>Version de l'IA à partir de laquelle il fait appel au joueur.</summary>
        public int MinVersion { get; }
    }

    /// <summary>Tous les clients et l'équilibrage de leurs contrats.</summary>
    public static class ClientCatalog
    {
        /// <summary>Part de la puissance réservée au client pendant un contrat. L'entraînement avance avec le reste.</summary>
        public const double ComputeShare = 0.5;

        public const int MaxTrust = 100, DeliveredTrust = 8, LateTrust = 12, AbandonedTrust = 6;

        /// <summary>Délai accordé, en nombre de fois la durée prévue avec un PC adapté à la version.</summary>
        private const double Patience = 3;
        private const double PayFactor = 1.5;

        private static readonly double[] Minutes = { 3, 6, 11 };
        private static readonly double[] Demands = { 0.6, 1, 1.6 };

        private static readonly ClientDefinition[] Definitions =
        {
            new ClientDefinition("librairie", AiKind.Text, ContractSize.Small, 1), new ClientDefinition("mairie", AiKind.Text, ContractSize.Small, 1),
            new ClientDefinition("journal", AiKind.Text, ContractSize.Medium, 3), new ClientDefinition("cabinet", AiKind.Text, ContractSize.Medium, 5), new ClientDefinition("editeur", AiKind.Text, ContractSize.Large, 7),
            new ClientDefinition("fleuriste", AiKind.Image, ContractSize.Small, 1), new ClientDefinition("photographe", AiKind.Image, ContractSize.Small, 1),
            new ClientDefinition("affiches", AiKind.Image, ContractSize.Medium, 3), new ClientDefinition("mode", AiKind.Image, ContractSize.Medium, 5), new ClientDefinition("cinema", AiKind.Image, ContractSize.Large, 7),
            new ClientDefinition("garagiste", AiKind.Code, ContractSize.Small, 1), new ClientDefinition("boulangerie", AiKind.Code, ContractSize.Small, 1),
            new ClientDefinition("transport", AiKind.Code, ContractSize.Medium, 3), new ClientDefinition("jeux", AiKind.Code, ContractSize.Medium, 5), new ClientDefinition("banque", AiKind.Code, ContractSize.Large, 7),
            new ClientDefinition("medecin", AiKind.Voice, ContractSize.Small, 1), new ClientDefinition("restaurant", AiKind.Voice, ContractSize.Small, 1),
            new ClientDefinition("radio", AiKind.Voice, ContractSize.Medium, 3), new ClientDefinition("musee", AiKind.Voice, ContractSize.Medium, 5), new ClientDefinition("gare", AiKind.Voice, ContractSize.Large, 7)
        };

        public static IReadOnlyList<ClientDefinition> All => Definitions;
        public static ClientDefinition Find(string id) => Definitions.FirstOrDefault(client => client.Id == id);

        /// <summary>
        /// Puissance attendue d'un joueur à cette version. Les contrats en dépendent, et non de la puissance
        /// réelle : éteindre ses PC pour recevoir des contrats plus faciles ne servirait à rien.
        /// </summary>
        public static double ExpectedCompute(int version) => AiCatalog.Work(version) / (60 + (version - 1) * 1740.0 / (AiCatalog.MaxVersion - 1));

        public static double Work(ContractSize size, int version) => ExpectedCompute(version) * Demands[(int)size] * ComputeShare * Minutes[(int)size] * 60;
        public static double Delay(ContractSize size) => Minutes[(int)size] * 60 * Patience;

        /// <summary>Paiement à la livraison. Un client qui a confiance paie jusqu'à moitié plus.</summary>
        public static Money Reward(ContractSize size, int version, int trust)
        {
            double cents = AiCatalog.TrainingIncome(ExpectedCompute(version) * Demands[(int)size], AiCatalog.Quality(version)) * Minutes[(int)size] * PayFactor;
            return Money.FromEuros((int)Math.Ceiling(cents / 100 * (1 + trust / (2.0 * MaxTrust))));
        }
    }
}
