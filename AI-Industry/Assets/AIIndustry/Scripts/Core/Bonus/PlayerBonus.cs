using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public interface IReadOnlyPlayerBonus
    {
        /// <summary>Temps de jeu avant la prochaine caisse, 0 si elle est là.</summary>
        double SecondsToCrate { get; }

        /// <summary>Temps restant d'entraînement accéléré. Il ne s'écoule que pendant un entraînement.</summary>
        double BoostSeconds { get; }
        bool HasStatue { get; }

        /// <summary>Codes déjà utilisés.</summary>
        IReadOnlyCollection<string> UsedCodes { get; }
    }

    /// <summary>Cadeaux d'un joueur : une caisse par journée jouée, et des codes.</summary>
    public sealed class PlayerBonus : IReadOnlyPlayerBonus
    {
        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly PlayerAvatar _avatar;
        private readonly Func<bool> _isTraining;
        private readonly SortedSet<string> _used = new SortedSet<string>(StringComparer.Ordinal);
        private uint _random;

        public PlayerBonus(Wallet wallet, PlayerProgress progress, PlayerAvatar avatar, Func<bool> isTraining, uint seed)
        {
            _wallet = wallet;
            _progress = progress;
            _avatar = avatar;
            _isTraining = isTraining;
            _random = seed == 0 ? 1u : seed;
        }

        /// <summary>Un cadeau vient d'être reçu.</summary>
        public event Action<BonusGift> Received;

        public double SecondsToCrate { get; private set; }
        public double BoostSeconds { get; private set; }
        public bool HasStatue { get; private set; }
        public IReadOnlyCollection<string> UsedCodes => _used;

        /// <summary>Multiplie la vitesse d'entraînement.</summary>
        internal double TrainingFactor => BoostSeconds > 0 ? BonusCatalog.BoostFactor : 1;

        internal void Advance(double seconds)
        {
            SecondsToCrate = Math.Max(0, SecondsToCrate - seconds);
            if (_isTraining()) BoostSeconds = Math.Max(0, BoostSeconds - seconds);
        }

        internal CommandResult OpenCrate()
        {
            if (SecondsToCrate > 0) return CommandResult.Rejected(RejectionReason.CrateNotReady);
            SecondsToCrate = BonusCatalog.CrateSeconds;
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            Give(BonusCatalog.OpenCrate(_random / (uint.MaxValue + 1.0), _progress.Level));
            return CommandResult.Accepted;
        }

        internal CommandResult UseCode(string code)
        {
            if (!BonusCatalog.TryFind(code, out BonusGift gift)) return CommandResult.Rejected(RejectionReason.UnknownCode);
            if (!_used.Add(BonusCatalog.Clean(code))) return CommandResult.Rejected(RejectionReason.CodeAlreadyUsed);
            Give(gift);
            return CommandResult.Accepted;
        }

        private void Give(BonusGift gift)
        {
            if (gift.Kind == BonusKind.Money) gift = new BonusGift(BonusKind.Money, _progress.Local(gift.Money));
            switch (gift.Kind)
            {
                case BonusKind.Money: _wallet.Credit(gift.Money, TransactionReason.Bonus); break;
                case BonusKind.Boost: BoostSeconds = Math.Min(BonusCatalog.MaxBoostSeconds, BoostSeconds + gift.Seconds); break;
                case BonusKind.Statue: HasStatue = true; break;
                case BonusKind.Clothes: _avatar.Offer(gift.Item); break;
            }
            Received?.Invoke(gift);
        }

        /// <summary>Annonce un cadeau remis ailleurs.</summary>
        internal void Tell(BonusGift gift) => Received?.Invoke(gift);

        internal void Reset()
        {
            SecondsToCrate = BoostSeconds = 0;
            HasStatue = false;
            _used.Clear();
        }

        internal BonusSave CreateSave() => new BonusSave { crateSeconds = SecondsToCrate, boostSeconds = BoostSeconds, statue = HasStatue, codes = _used.ToList(), random = _random };

        internal void Restore(BonusSave save)
        {
            if (save == null) return;
            SecondsToCrate = Within(save.crateSeconds, BonusCatalog.CrateSeconds);
            BoostSeconds = Within(save.boostSeconds, BonusCatalog.MaxBoostSeconds);
            HasStatue = save.statue;
            foreach (string code in BonusCatalog.Known(save.codes ?? new List<string>())) _used.Add(code);
            if (save.random != 0) _random = unchecked((uint)save.random);
            if (_random == 0) _random = 1u;
        }

        private static double Within(double value, double most) => value > 0 ? Math.Min(value, most) : 0;
    }
}
