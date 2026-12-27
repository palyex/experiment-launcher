using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Vue en lecture seule : l'interface peut afficher le solde, pas le modifier.</summary>
    public interface IReadOnlyWallet
    {
        Money Balance { get; }

        /// <summary>Derniers mouvements, du plus ancien au plus récent.</summary>
        IReadOnlyList<Transaction> History { get; }
    }

    /// <summary>Argent d'un joueur. Le solde ne peut jamais devenir négatif.</summary>
    public sealed class Wallet : IReadOnlyWallet
    {
        public const int MaxHistory = 50;

        private readonly List<Transaction> _history = new List<Transaction>();

        public event Action<Transaction> Changed;

        public Money Balance { get; private set; }
        public IReadOnlyList<Transaction> History => _history;

        public CommandResult Credit(Money amount, TransactionReason reason)
        {
            if (!amount.IsPositive || amount.Cents > long.MaxValue - Balance.Cents)
                return CommandResult.Rejected(RejectionReason.InvalidAmount);

            Apply(amount, reason);
            return CommandResult.Accepted;
        }

        public CommandResult Debit(Money amount, TransactionReason reason)
        {
            if (!amount.IsPositive) return CommandResult.Rejected(RejectionReason.InvalidAmount);
            if (amount > Balance) return CommandResult.Rejected(RejectionReason.NotEnoughMoney);

            Apply(-amount, reason);
            return CommandResult.Accepted;
        }

        /// <summary>Reprend le solde d'une sauvegarde, sans l'annoncer comme un gain.</summary>
        internal void Restore(Money balance)
        {
            _history.Clear();
            Balance = balance.IsNegative ? Money.Zero : balance;
        }

        private void Apply(Money amount, TransactionReason reason)
        {
            Balance += amount;
            var transaction = new Transaction(amount, Balance, reason);
            // Les IA paient chaque seconde : leurs gains à la suite ne font qu'une ligne.
            int last = _history.Count - 1;
            if (reason == TransactionReason.AiRevenue && last >= 0 && _history[last].Reason == reason)
                _history[last] = new Transaction(_history[last].Amount + amount, Balance, reason);
            else
            {
                if (_history.Count == MaxHistory) _history.RemoveAt(0);
                _history.Add(transaction);
            }
            Changed?.Invoke(transaction);
        }
    }
}
