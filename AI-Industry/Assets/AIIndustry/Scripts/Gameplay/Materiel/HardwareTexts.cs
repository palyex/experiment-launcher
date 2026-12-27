using System.Collections.Generic;
using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Noms français du matériel, partagés par les objets 3D et l'interface.</summary>
    public static class HardwareTexts
    {
        public static string Name(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Boîtier";
                case ComponentCategory.Motherboard: return "Carte mère";
                case ComponentCategory.Processor: return "Processeur";
                case ComponentCategory.Cooler: return "Refroidisseur";
                case ComponentCategory.Memory: return "Mémoire";
                case ComponentCategory.Storage: return "Stockage";
                case ComponentCategory.PowerSupply: return "Alimentation";
                case ComponentCategory.GraphicsCard: return "Carte graphique";
                default: return category.ToString();
            }
        }

        public static string Name(CableKind cable)
        {
            switch (cable)
            {
                case CableKind.Motherboard: return "le câble de la carte mère";
                case CableKind.Processor: return "le câble du processeur";
                default: return "le câble de la carte graphique";
            }
        }

        /// <summary>Caractéristiques utiles au choix, par exemple « Support A4, DDR4, format compact ».</summary>
        public static string Specs(ProductDefinition product)
        {
            var parts = new List<string>();
            switch (product.Category)
            {
                case ComponentCategory.Case:
                    parts.Add(product.Format == BoardFormat.Compact ? "Carte mère compacte seulement" : "Toutes les cartes mères");
                    parts.Add($"carte graphique jusqu'à {product.LengthMm} mm");
                    break;
                case ComponentCategory.Motherboard:
                    parts.Add($"Support {product.Socket}");
                    parts.Add(product.MemoryType);
                    parts.Add(product.Format == BoardFormat.Compact ? "format compact" : "format standard");
                    break;
                case ComponentCategory.Processor:
                    parts.Add($"Support {product.Socket}");
                    parts.Add($"{product.WattsUsed} W");
                    parts.Add(product.HasGraphics ? "affiche sans carte graphique" : "carte graphique obligatoire");
                    break;
                case ComponentCategory.Cooler: parts.Add($"Pour un processeur jusqu'à {product.Capacity} W"); break;
                case ComponentCategory.Memory: parts.Add($"{product.Gigabytes} Go"); parts.Add(product.MemoryType); break;
                case ComponentCategory.Storage: parts.Add($"{product.Gigabytes} Go"); break;
                case ComponentCategory.PowerSupply: parts.Add($"Fournit {product.Capacity} W"); break;
                case ComponentCategory.GraphicsCard:
                    parts.Add($"{product.Gigabytes} Go");
                    parts.Add($"{product.WattsUsed} W");
                    parts.Add($"longueur {product.LengthMm} mm");
                    break;
            }
            return string.Join(", ", parts).Replace(" W", "\u00A0W").Replace(" mm", "\u00A0mm").Replace(" Go", "\u00A0Go");
        }
    }
}
