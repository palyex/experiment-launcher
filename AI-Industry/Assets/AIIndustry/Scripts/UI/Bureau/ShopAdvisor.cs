using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;

namespace AIIndustry.UI
{
    /// <summary>Le vendeur : dit ce qui est débloqué, ce qui va avec le PC du joueur, et ce qu'il lui manque.</summary>
    internal sealed class ShopAdvisor
    {
        private readonly Func<IReadOnlyPlayerProfile> _buyer;

        /// <param name="buyer">Celui qui paie : le joueur, ou l'ami pour qui il commande.</param>
        public ShopAdvisor(Func<IReadOnlyPlayerProfile> buyer) => _buyer = buyer;

        private IReadOnlyPlayerProfile Buyer => _buyer();

        /// <summary>PC que l'on conseille : celui en chantier, sinon le dernier. Ou null.</summary>
        public IReadOnlyComputer Machine => Buyer.Hardware.CurrentFor(false);

        public string LockText(ProductDefinition product)
        {
            switch (Buyer.CheckUnlocked(product))
            {
                case RejectionReason.RegionMissing: return RegionTexts.Lock(product.RequiredRegion);
                case RejectionReason.PremisesMissing: return HardwareTexts.Name(PlaceFor(product.RequiredPremises));
                case RejectionReason.LevelTooLow: return $"Niveau {product.RequiredLevel}";
                default: return null;
            }
        }

        public string LockText(ProductKit kit) => kit.RequiredRegion > PremisesCatalog.Get(Buyer.Progress.Premises).Region ? RegionTexts.Lock(kit.RequiredRegion)
            : !PremisesCatalog.Reaches(Buyer.Progress.Premises, kit.RequiredPremises) ? HardwareTexts.Name(PlaceFor(kit.RequiredPremises))
            : Buyer.Progress.Level < kit.RequiredLevel ? $"Niveau {kit.RequiredLevel}" : null;

        /// <summary>Dans la région du joueur, le local assez grand pour ce composant.</summary>
        private Premises PlaceFor(Premises required) => PremisesCatalog.Equivalent(required, PremisesCatalog.Get(Buyer.Progress.Premises).Region);

        /// <summary>Prévient avant l'achat si la pièce ne va pas avec ce qui est déjà monté.</summary>
        public string ConflictText(ProductDefinition product)
        {
            RejectionReason reason = Buyer.Hardware.CurrentFor(product.IsServer)?.Build.CheckFit(product) ?? RejectionReason.None;
            return reason == RejectionReason.None ? null : (product.IsServer ? "Avec votre serveur, " : "Avec votre PC, ") + RejectionTexts.Conflict(reason);
        }

        /// <summary>Pièces obligatoires que le PC en chantier n'a pas, et que le joueur ne possède pas déjà.</summary>
        public ComponentCategory[] Missing()
        {
            IReadOnlyComputer machine = Machine;
            if (machine == null || machine.Build.IsSealed) return Array.Empty<ComponentCategory>();
            return ComputerBuild.BuildOrder.Where(category => !HardwareQueries.IsOptional(category) && machine.Build.Installed(category) == null
                && Buyer.Hardware.Items.All(item => item.Place == ItemPlace.Installed || item.Product.Category != category || machine.Build.CheckFit(item.Product) != RejectionReason.None)).ToArray();
        }

        /// <summary>La meilleure pièce de cette sorte qui va avec le PC, sans vider le porte-monnaie.</summary>
        /// <param name="budget">Somme à ne pas dépasser. Si rien n'y tient, on propose la moins chère.</param>
        public ProductDefinition Suggest(ComponentCategory category, Money budget)
        {
            ProductDefinition[] fitting = ProductCatalog.All.Where(product => product.Category == category && !product.IsServer && product.IsMini == IsMini(category)
                && LockText(product) == null && ConflictText(product) == null).OrderBy(product => product.Price.Cents).ToArray();
            return fitting.LastOrDefault(product => Buyer.Progress.Local(product.Price) <= budget) ?? fitting.FirstOrDefault();
        }

        /// <summary>Les câbles muraux sont les mêmes pour tous les PC.</summary>
        private bool IsMini(ComponentCategory category) => !ComputerBuild.IsCord(category) && Machine != null && Machine.Build.IsMini;

        /// <summary>Ce qui fait la force d'une pièce dans son rayon : calcul, watts ou gigaoctets.</summary>
        public static double Strength(ProductDefinition product) =>
            product.Compute > 0 ? product.Compute : product.Category == ComponentCategory.Cooler || product.Category == ComponentCategory.PowerSupply ? product.Capacity : product.Gigabytes;
    }
}
