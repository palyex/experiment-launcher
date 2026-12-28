using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum BonusKind
    {
        Money = 0,
        /// <summary>Entraînement deux fois plus rapide pendant quelques minutes.</summary>
        Boost,
        /// <summary>Statue dorée de son personnage, devant chez soi.</summary>
        Statue,
        Clothes,
        /// <summary>Panneau admin, donné par un code très rare.</summary>
        Admin
    }

    /// <summary>Ce que donne une caisse ou un code.</summary>
    public readonly struct BonusGift
    {
        public BonusGift(BonusKind kind, Money money = default, double seconds = 0, string item = null)
        {
            Kind = kind;
            Money = money;
            Seconds = seconds;
            Item = item;
        }

        public BonusKind Kind { get; }
        public Money Money { get; }
        public double Seconds { get; }

        /// <summary>Identifiant du vêtement offert, ou null.</summary>
        public string Item { get; }
    }

    /// <summary>Codes à saisir dans l'application Bonus. Chacun ne sert qu'une fois par joueur.</summary>
    public static class BonusCatalog
    {
        /// <summary>Une caisse par journée du jeu, comptée en temps joué.</summary>
        public const double CrateSeconds = GameWorld.DaySeconds + GameWorld.NightSeconds;
        public const double BoostFactor = 2, MaxBoostSeconds = 3600;

        private static readonly Dictionary<string, BonusGift> Codes = new Dictionary<string, BonusGift>
        {
            ["VYRA"] = new BonusGift(BonusKind.Money, Money.FromEuros(400)),
            ["TURBO"] = new BonusGift(BonusKind.Boost, seconds: 600),
            ["STATUE"] = new BonusGift(BonusKind.Statue),
            ["FILROUGE"] = new BonusGift(BonusKind.Clothes, item: "yeux-soleil")
        };

        /// <summary>Accepte les minuscules et les espaces autour.</summary>
        public static string Clean(string code) => (code ?? "").Trim().ToUpperInvariant();

        public static bool TryFind(string code, out BonusGift gift) => Codes.TryGetValue(Clean(code), out gift);

        internal static IEnumerable<string> Known(IEnumerable<string> codes) => codes.Where(code => code != null && Codes.ContainsKey(code));

        /// <summary>Contenu d'une caisse. Elle suit le niveau, pour rester utile jusqu'au bout.</summary>
        /// <param name="dice">De 0 à 1.</param>
        internal static BonusGift OpenCrate(double dice, int level)
        {
            Money money = Money.FromEuros(60 + 40 * level * level);
            if (dice < 0.5) return new BonusGift(BonusKind.Money, money);
            if (dice < 0.85) return new BonusGift(BonusKind.Boost, seconds: 300);
            return new BonusGift(BonusKind.Money, Money.FromCents(money.Cents * 4));
        }
    }
}
