namespace AIIndustry.Core
{
    public enum AiKind
    {
        Text = 0,
        Image,
        Code,
        Voice
    }

    public enum AiSize
    {
        Small = 0,
        Medium,
        Large,
        Giant
    }

    public enum AiData
    {
        /// <summary>Trouvées partout, gratuites, pleines d'erreurs.</summary>
        Public = 0,
        Selected,
        Expert
    }

    /// <summary>Ce que demande et ce que vaut chaque choix de l'atelier.</summary>
    public static class AiCatalog
    {
        /// <summary>Travail total ; divisé par la puissance de calcul, il donne la durée en secondes.</summary>
        public static int Work(AiSize size) => new[] { 180, 1800, 12000, 70000 }[(int)size];

        /// <summary>Mémoire nécessaire, en Go.</summary>
        public static int Memory(AiSize size) => new[] { 2, 8, 24, 48 }[(int)size];

        public static Money DataPrice(AiSize size, AiData data) =>
            Money.FromEuros(new[] { 0, 25, 80 }[(int)data] * new[] { 1, 4, 14, 50 }[(int)size]);

        public static int Quality(AiSize size, AiData data) =>
            (int)System.Math.Round(new[] { 42, 63, 82, 98 }[(int)size] * new[] { 0.7, 0.85, 1.0 }[(int)data]);

        public const int MaxVersion = 6, QualityPerVersion = 2;

        /// <summary>Travail pour passer à la version suivante : de plus en plus long.</summary>
        public static double RefineWork(AiSize size, int version) => Work(size) * (double)version;

        /// <summary>
        /// Centimes gagnés par minute pendant qu'une IA apprend : 8 centimes par TOPS et par point de qualité.
        /// Un plus gros PC et une meilleure IA rapportent donc plus.
        /// </summary>
        public static double TrainingIncome(double compute, int quality) => compute * quality * 8;

        public static int Experience(AiSize size) => new[] { 40, 150, 500, 1500 }[(int)size];
    }

    public interface IReadOnlyAiModel
    {
        string Name { get; }
        AiKind Kind { get; }
        AiSize Size { get; }
        AiData Data { get; }

        /// <summary>De 0 à 100.</summary>
        int Quality { get; }
        bool IsPublished { get; }

        /// <summary>1 à la fin de l'entraînement, puis une de plus à chaque perfectionnement.</summary>
        int Version { get; }

        /// <summary>Intérêt du public, de 1 à la sortie vers 0,2 : il faut sortir de nouvelles IA.</summary>
        double Interest { get; }
        Money IncomePerMinute { get; }
        Money Earned { get; }
    }

    public sealed class AiModel : IReadOnlyAiModel
    {
        private const double HalfLifeSeconds = 480;

        internal AiModel(string name, AiKind kind, AiSize size, AiData data)
        {
            Name = name;
            Kind = kind;
            Size = size;
            Data = data;
        }

        public string Name { get; }
        public AiKind Kind { get; }
        public AiSize Size { get; }
        public AiData Data { get; }
        public int Version { get; internal set; } = 1;
        public int Quality => System.Math.Min(100, AiCatalog.Quality(Size, Data) + (Version - 1) * AiCatalog.QualityPerVersion);
        public bool IsPublished { get; internal set; }
        public Money Earned => Money.FromCents((long)EarnedCents);

        /// <summary>Avec les fractions de centime : une IA paie chaque seconde.</summary>
        internal double EarnedCents { get; set; }

        /// <summary>Secondes écoulées depuis la publication.</summary>
        internal double Age { get; set; }

        public double Interest => 0.2 + 0.8 * System.Math.Pow(0.5, Age / HalfLifeSeconds);
        public Money IncomePerMinute => Money.FromCents((long)ExactIncome);
        internal double ExactIncome => Quality * Quality * 2 * Interest;
    }
}
