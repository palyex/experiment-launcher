using System;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerProgress
    {
        long Experience { get; }
        int Level { get; }

        /// <summary>Expérience totale à laquelle le niveau actuel a commencé.</summary>
        long ExperienceForLevel { get; }
        long ExperienceForNextLevel { get; }
        Premises Premises { get; }

        /// <summary>Ce que coûte ici une chose au prix de la ville.</summary>
        Money Local(Money price);
    }

    /// <summary>Niveau d'un joueur : il débloque du matériel. L'expérience ne diminue jamais, sauf en changeant de région.</summary>
    public sealed class PlayerProgress : IReadOnlyPlayerProgress
    {
        public const int MaxLevel = 50;

        /// <summary>Second paramètre : vrai si un niveau vient d'être atteint.</summary>
        public event Action<bool> Changed;

        public long Experience { get; private set; }
        public int Level { get; private set; } = 1;
        public long ExperienceForLevel => Threshold(Level);
        public long ExperienceForNextLevel => Threshold(Level + 1);

        public Premises Premises { get; internal set; }
        public Money Local(Money price) => Money.FromCents(price.Cents * PriceFactor);
        private int PriceFactor => RegionCatalog.Of(Premises).PriceFactor;

        /// <summary>Expérience que vaut un paiement : la vie chère ne fait pas monter plus vite.</summary>
        internal long ExperienceFor(Money paid) => Math.Max(1, paid.Cents / 100 / PriceFactor);

        internal void Add(long amount)
        {
            if (amount <= 0) return;
            int before = Level;
            Restore(Experience + amount);
            Changed?.Invoke(Level > before);
        }

        internal void Reset()
        {
            Experience = 0;
            Level = 1;
        }

        internal void Restore(long experience)
        {
            Experience = Math.Max(0, Math.Min(experience, Threshold(MaxLevel)));
            while (Level < MaxLevel && Experience >= Threshold(Level + 1)) Level++;
        }

        /// <summary>120, 360, 720, 1200... : chaque niveau demande un peu plus que le précédent.</summary>
        private static long Threshold(int level) => 60L * level * (level - 1);
    }
}
