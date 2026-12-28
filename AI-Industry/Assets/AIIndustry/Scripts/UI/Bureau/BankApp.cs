using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Banque : solde, revenus et derniers mouvements.</summary>
    internal sealed class BankApp : DesktopApp
    {
        private static readonly Color Amber = new Color32(236, 150, 26, 255), Grid = new Color32(220, 225, 236, 255);

        private Label _balance;
        private Label _income;
        private LineChart _chart;
        private VisualElement _movements;

        public override string Id => "banque";
        public override string Title => "Banque";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(940f, 680f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("banque");
            VisualElement left = body.Box("banque__gauche");
            left.Text("Solde", "etiquette");
            _balance = left.Text("", "banque__solde").Named("banque-solde");
            _income = left.Text("", "banque__revenu");
            _chart = new LineChart(Amber, Grid).With("banque__courbe");
            left.Add(_chart);
            left.Text("Solde après chacun des derniers mouvements de la session.", "note");
            VisualElement right = body.Box("banque__droite");
            right.Text("Mouvements", "titre-app");
            _movements = right.Scroll("banque__liste").Named("banque-mouvements");
        }

        public override void RefreshMoney() => Refresh(); // aucun bouton ici

        public override void Refresh()
        {
            _balance.text = Profile.Wallet.Balance.ToString();
            _income.text = Profile.Lab.IncomePerMinute.IsPositive ? $"+{Profile.Lab.IncomePerMinute} par minute grâce à votre IA" : "Aucun revenu. Entraînez votre IA pour en gagner.";
            IReadOnlyList<Transaction> history = Profile.Wallet.History;
            float[] balances = history.Select(entry => entry.BalanceAfter.Cents / 100f).ToArray();
            _chart.Set(balances, balances.Length > 0 ? balances.Max() * 1.1f : 1f);
            _movements.Clear();
            if (history.Count == 0) _movements.Text("Aucun mouvement depuis l'ouverture du jeu.", "vide");
            foreach (Transaction entry in history.Reverse())
            {
                VisualElement row = _movements.Box("mouvement");
                row.Text(Name(entry.Reason), "mouvement__nom");
                row.Text((entry.Amount.IsPositive ? "+" : "") + entry.Amount, entry.Amount.IsPositive ? "mouvement__montant mouvement__montant--gain" : "mouvement__montant");
            }
        }

        private static string Name(TransactionReason reason)
        {
            switch (reason)
            {
                case TransactionReason.StartingCapital: return "Capital de départ";
                case TransactionReason.Purchase: return "Achat chez Vis & Puces";
                case TransactionReason.Refund: return "Remboursement";
                case TransactionReason.TrainingData: return "Données d'entraînement";
                case TransactionReason.AiRevenue: return "Revenus de votre IA";
                case TransactionReason.ElectricityBill: return "Facture d'électricité";
                case TransactionReason.PowerPlan: return "Électricien";
                case TransactionReason.Equipment: return "Ventilateurs et climatiseurs";
                case TransactionReason.Contract: return "Contrat livré";
                case TransactionReason.Vehicle: return "Véhicules";
                case TransactionReason.Bonus: return "Bonus";
                case TransactionReason.Clothes: return "Vêtements";
                case TransactionReason.Pet: return "Animalerie";
                case TransactionReason.SecondHand: return "PC vendu d'occasion";
                case TransactionReason.Style: return "Décoration";
                case TransactionReason.Gift: return "Cadeau entre amis";
                case TransactionReason.Premises: return "Achat d'un local";
                case TransactionReason.Staff: return "Équipe de l'atelier";
                case TransactionReason.Carpenter: return "Menuisier";
                default: return "Outil de test";
            }
        }
    }
}
