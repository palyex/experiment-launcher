using System;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    public class MoneyTests
    {
        [TestCase(0, "0 €")]
        [TestCase(50000, "500 €")]
        [TestCase(125050, "1 250,50 €")]
        [TestCase(5, "0,05 €")]
        [TestCase(-120000, "-1 200 €")]
        [TestCase(123456789000, "1 234 567 890 €")]
        public void Le_format_francais_est_respecte(long cents, string expected)
        {
            Assert.AreEqual(expected, Money.FromCents(cents).ToString().Replace('\u00A0', ' '));
        }

        [Test]
        public void Un_depassement_de_capacite_est_signale_au_lieu_de_corrompre_le_montant()
        {
            Assert.Throws<OverflowException>(() => { Money _ = Money.FromCents(long.MaxValue) + Money.FromCents(1); });
        }

        [Test]
        public void Le_plus_petit_montant_possible_saffiche_sans_erreur()
        {
            StringAssert.StartsWith("-92", Money.FromCents(long.MinValue).ToString());
        }
    }

    public class WalletTests
    {
        [Test]
        public void Crediter_puis_debiter_donne_le_bon_solde_et_le_bon_historique()
        {
            var wallet = new Wallet();
            Assert.IsTrue(wallet.Credit(Money.FromEuros(500), TransactionReason.StartingCapital).IsAccepted);
            Assert.IsTrue(wallet.Debit(Money.FromEuros(120), TransactionReason.Debug).IsAccepted);

            Assert.AreEqual(Money.FromEuros(380), wallet.Balance);
            Assert.AreEqual(2, wallet.History.Count);
            Assert.AreEqual(Money.FromEuros(-120), wallet.History[1].Amount);
            Assert.AreEqual(Money.FromEuros(380), wallet.History[1].BalanceAfter);
        }

        [Test]
        public void Une_depense_trop_elevee_est_refusee_sans_toucher_au_solde()
        {
            var wallet = new Wallet();
            wallet.Credit(Money.FromEuros(100), TransactionReason.StartingCapital);
            int events = 0;
            wallet.Changed += _ => events++;

            Assert.AreEqual(RejectionReason.NotEnoughMoney, wallet.Debit(Money.FromCents(10001), TransactionReason.Debug).Reason);
            Assert.AreEqual(Money.FromEuros(100), wallet.Balance);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void On_peut_depenser_exactement_tout_son_argent()
        {
            var wallet = new Wallet();
            wallet.Credit(Money.FromEuros(100), TransactionReason.StartingCapital);
            Assert.IsTrue(wallet.Debit(Money.FromEuros(100), TransactionReason.Debug).IsAccepted);
            Assert.AreEqual(Money.Zero, wallet.Balance);
        }

        [TestCase(0)]
        [TestCase(-100)]
        public void Un_montant_nul_ou_negatif_est_refuse(long cents)
        {
            var wallet = new Wallet();
            wallet.Credit(Money.FromEuros(100), TransactionReason.StartingCapital);
            // Débiter -1 € ne doit surtout pas ajouter de l'argent.
            Assert.AreEqual(RejectionReason.InvalidAmount, wallet.Debit(Money.FromCents(cents), TransactionReason.Debug).Reason);
            Assert.AreEqual(RejectionReason.InvalidAmount, wallet.Credit(Money.FromCents(cents), TransactionReason.Debug).Reason);
            Assert.AreEqual(Money.FromEuros(100), wallet.Balance);
        }

        [Test]
        public void Un_credit_qui_deborderait_est_refuse()
        {
            var wallet = new Wallet();
            wallet.Credit(Money.FromCents(long.MaxValue), TransactionReason.Debug);
            Assert.AreEqual(RejectionReason.InvalidAmount, wallet.Credit(Money.FromCents(1), TransactionReason.Debug).Reason);
        }

        [Test]
        public void Lhistorique_est_limite()
        {
            var wallet = new Wallet();
            for (int i = 0; i < Wallet.MaxHistory + 10; i++) wallet.Credit(Money.FromCents(1), TransactionReason.Debug);
            Assert.AreEqual(Wallet.MaxHistory, wallet.History.Count);
            Assert.AreEqual(wallet.Balance, wallet.History[Wallet.MaxHistory - 1].BalanceAfter);
        }
    }
}
