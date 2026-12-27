using System;

namespace AIIndustry.Core
{
    /// <summary>Locaux du jeu, du plus petit au plus grand.</summary>
    public enum Premises
    {
        Bedroom = 0,
        Garage,
        Warehouse
    }

    public interface IReadOnlyPlayerProgress
    {
        long Experience { get; }
        int Level { get; }

        /// <summary>Expérience totale à laquelle le niveau actuel a commencé.</summary>
        long ExperienceForLevel { get; }
        long ExperienceForNextLevel { get; }
        Premises Premises { get; }
    }

    /// <summary>Niveau d'un joueur : il débloque du matériel. L'expérience ne diminue jamais.</summary>
    public sealed class PlayerProgress : IReadOnlyPlayerProgress
    {
        public const int MaxLevel = 50;

        /// <summary>Second paramètre : vrai si un niveau vient d'être atteint.</summary>
        public event Action<bool> Changed;

        public long Experience { get; private set; }
        public int Level { get; private set; } = 1;
        public long ExperienceForLevel => Threshold(Level);
        public long ExperienceForNextLevel => Threshold(Level + 1);

        /// <summary>Les autres locaux arrivent avec les déménagements.</summary>
        public Premises Premises => Premises.Bedroom;

        internal void Add(long amount)
        {
            if (amount <= 0) return;
            int before = Level;
            Restore(Experience + amount);
            Changed?.Invoke(Level > before);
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
