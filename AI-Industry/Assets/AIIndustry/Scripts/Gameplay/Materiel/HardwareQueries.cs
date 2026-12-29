using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Questions courantes sur le matériel d'un joueur, partagées par les objets 3D et l'interface.</summary>
    public static class HardwareQueries
    {
        public static bool IsStorageFull(this IReadOnlyPlayerHardware hardware) =>
            hardware.Items.Count(item => item.Place == ItemPlace.Stored) >= PlayerHardware.StorageSlots;

        /// <summary>Pièces rangées d'une catégorie : d'abord celles qui se montent maintenant, puis les plus chères.</summary>
        public static IReadOnlyList<IReadOnlyHardwareItem> Stock(this IReadOnlyPlayerHardware hardware, ComponentCategory category) =>
            hardware.Items.Where(item => item.Place == ItemPlace.Stored && item.Product.Category == category)
                .OrderBy(item => (hardware.Current?.Build.CheckFit(item.Product) ?? RejectionReason.None) == RejectionReason.None ? 0 : 1)
                .ThenByDescending(item => item.Product.Price.Cents).ToArray();

        /// <summary>Une machine démarre sans carte graphique (selon le processeur) sans gaines de couleur et sans charm.</summary>
        public static bool IsOptional(ComponentCategory category) => category == ComponentCategory.GraphicsCard || category == ComponentCategory.Cables || category == ComponentCategory.Charm;
    }
}
