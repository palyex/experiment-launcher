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
        /// <summary>Revenus des IA, en entraînement ou publiées.</summary>
        AiRevenue = 5,
        ElectricityBill = 6,
        /// <summary>Travaux de l'électricien.</summary>
        PowerPlan = 7,
        /// <summary>Ventilateur, climatiseur.</summary>
        Equipment = 8,
        /// <summary>Achat d'un local.</summary>
        Premises = 9,
        /// <summary>Contrat livré à un client.</summary>
        Contract = 10,
        /// <summary>Peintures, sols et lumières.</summary>
        Style = 11,
        /// <summary>Argent donné entre amis.</summary>
        Gift = 12,
        /// <summary>Véhicules, leurs améliorations et leurs peintures.</summary>
        Vehicle = 13,
        Clothes = 14,
        /// <summary>Caisse du jour ou code.</summary>
        Bonus = 15,
        /// <summary>Adoption d'un animal.</summary>
        Pet = 16,
        /// <summary>PC vendu d'occasion.</summary>
        SecondHand = 17,
        /// <summary>Embauche.</summary>
        Staff = 18,
        /// <summary>Vitrines posées par le menuisier.</summary>
        Carpenter = 19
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
