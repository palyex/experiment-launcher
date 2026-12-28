using System;

namespace AIIndustry.Core
{
    public enum AiKind
    {
        Text = 0,
        Image,
        Code,
        Voice
    }

    public enum AiData
    {
        /// <summary>Trouvées partout, gratuites, pleines d'erreurs.</summary>
        Public = 0,
        Selected,
        Expert
    }

    /// <summary>
    /// Ce que demande et ce que vaut chaque version de l'IA. Chaque version demande plus de mémoire et plus de
    /// calcul que la précédente : il faut de meilleurs PC, puis plusieurs. Tout l'équilibrage est ici.
    /// </summary>
    public static class AiCatalog
    {
        // Les durées visées vont d'une minute à une trentaine, avec un PC adapté à la version. À partir de la 21, il faut des serveurs.
        private static readonly int[] Memories = { 2, 2, 2, 4, 6, 8, 12, 16, 16, 24, 32, 48, 96, 96, 128, 192, 256, 384, 512, 768, 1200, 2000, 3400, 5600, 9000, 14000 };
        private static readonly double[] Works =
        {
            60, 150, 450, 1500, 3200, 5600, 11500, 22000, 30000, 52000, 100000, 260000, 700000, 900000, 1500000, 2200000, 3600000, 6000000, 9500000, 15000000,
            28000000, 52000000, 95000000, 170000000, 300000000, 520000000
        };

        /// <summary>Part du revenu d'entraînement gagnée quand l'IA sert ses utilisateurs sans apprendre.</summary>
        public const double ServingShare = 0.5;

        public static int MaxVersion => Works.Length;

        /// <summary>Travail total ; divisé par la puissance de calcul, il donne la durée en secondes.</summary>
        public static double Work(int version) => Works[version - 1];

        /// <summary>Mémoire d'IA nécessaire, en Go.</summary>
        public static int Memory(int version) => Memories[version - 1];

        /// <summary>De bonnes données font apprendre plus vite.</summary>
        public static double Speed(AiData data) => data == AiData.Expert ? 1.7 : data == AiData.Selected ? 1.3 : 1;

        public static Money DataPrice(int version, AiData data)
        {
            if (data == AiData.Public) return Money.Zero;
            double euros = 3 * ExactMath.Pow(version, 1.5) * (data == AiData.Expert ? 2.6 : 1);
            return Money.FromEuros((int)Math.Ceiling(euros));
        }

        /// <summary>Score au test, qui grandit à chaque version.</summary>
        public static int Quality(int version) => 20 + 7 * (Math.Max(1, version) - 1);

        /// <summary>Centimes gagnés par minute d'entraînement. Un plus gros PC et une meilleure IA rapportent plus.</summary>
        public static double TrainingIncome(double compute, int quality) => compute <= 0 ? 0 : ExactMath.Pow(compute, 0.6) * quality * 25;

        public static int Experience(int version) => (int)(40 * ExactMath.Pow(version, 1.6));
    }

    public interface IReadOnlyAiModel
    {
        string Name { get; }
        AiKind Kind { get; }

        /// <summary>Dernière version validée au test ; 0 tant que la première ne l'est pas.</summary>
        int Version { get; }
        int Quality { get; }
        Money Earned { get; }
        AiLook Look { get; }
    }

    public sealed class AiModel : IReadOnlyAiModel
    {
        internal AiModel(string name, AiKind kind)
        {
            Name = name;
            Kind = kind;
        }

        public string Name { get; internal set; }
        public AiKind Kind { get; }
        public AiLook Look { get; internal set; }
        public int Version { get; internal set; }
        public int Quality => AiCatalog.Quality(Version);
        public Money Earned => Money.FromCents((long)EarnedCents);

        /// <summary>Avec les fractions de centime : l'IA paie chaque seconde.</summary>
        internal double EarnedCents { get; set; }
    }
}
