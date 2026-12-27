namespace AIIndustry.Core
{
    /// <summary>Origine d'un mouvement d'argent. À compléter à chaque phase (achat, contrat, facture...).</summary>
    public enum TransactionReason
    {
        StartingCapital = 0,
        Debug = 1,
        Purchase = 2,
        Refund = 3,
        /// <summary>Données d'entraînement.</summary>
        TrainingData = 4,
        /// <summary>Revenus des IA publiées.</summary>
        AiRevenue = 5
    }

    /// <summary>Un mouvement d'argent, avec le solde qui en résulte.</summary>
    public readonly struct Transaction
    {
        public Transaction(Money amount, Money balanceAfter, TransactionReason reason)
        {
            Amount = amount;
            BalanceAfter = balanceAfter;
            Reason = reason;
        }

        /// <summary>Positif pour un gain, négatif pour une dépense.</summary>
        public Money Amount { get; }
        public Money BalanceAfter { get; }
        public TransactionReason Reason { get; }
    }
}
