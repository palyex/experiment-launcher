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
                case ComponentCategory.Cables: return "Gaines de câbles";
                case ComponentCategory.PowerCord: return "Câble d'alimentation";
                case ComponentCategory.NetworkCable: return "Câble internet";
                case ComponentCategory.PowerStrip: return "Multiprise";
                case ComponentCategory.Charm: return "Charm";
                default: return category.ToString();
            }
        }

        /// <summary>Avec son article, pour une phrase : « la carte mère ».</summary>
        public static string WithArticle(ComponentCategory category)
        {
            string name = Name(category).ToLowerInvariant();
            switch (category)
            {
                case ComponentCategory.Motherboard:
                case ComponentCategory.Memory:
                case ComponentCategory.PowerStrip:
                case ComponentCategory.GraphicsCard: return "la " + name;
                case ComponentCategory.PowerSupply: return "l'" + name;
                case ComponentCategory.Cables: return "les " + name;
                default: return "le " + name;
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

        private static string ServerPart(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Baie";
                case ComponentCategory.Motherboard: return "Fond de panier";
                case ComponentCategory.Processor: return "Processeurs";
                case ComponentCategory.Cooler: return "Refroidissement à eau";
                case ComponentCategory.Storage: return "Disques";
                case ComponentCategory.GraphicsCard: return "Accélérateurs";
                default: return Name(category);
            }
        }

        /// <summary>Nom d'une pièce, dans un PC ou dans un serveur.</summary>
        public static string Name(ComponentCategory category, bool isServer) => isServer ? ServerPart(category) : Name(category);

        /// <summary>Avec son article, dans un PC ou dans un serveur.</summary>
        public static string WithArticle(ComponentCategory category, bool isServer)
        {
            if (!isServer) return WithArticle(category);
            string name = ServerPart(category).ToLowerInvariant();
            switch (category)
            {
                case ComponentCategory.Case:
                case ComponentCategory.Memory: return "la " + name;
                case ComponentCategory.Processor:
                case ComponentCategory.Storage:
                case ComponentCategory.GraphicsCard: return "les " + name;
                default: return WithArticle(category).Replace(Name(category).ToLowerInvariant(), name).Replace("la ", "le ");
            }
        }

        /// <summary>« Votre PC » quand il est seul, sinon « PC 1 », « PC 2 »... dans l'ordre où ils ont été posés.</summary>
        public static string Name(IReadOnlyPlayerHardware hardware, IReadOnlyComputer computer)
        {
            // PC et serveurs ont chacun leur numérotation.
            bool isServer = computer.Build.IsServer;
            int rank = 1, count = 0;
            foreach (IReadOnlyComputer other in hardware.Computers)
            {
                if (other.Build.IsServer != isServer) continue;
                count++;
                if (other.Id < computer.Id) rank++;
            }
            return count < 2 ? isServer ? "Votre serveur" : "Votre PC" : $"{(isServer ? "Serveur" : "PC")} {rank}";
        }

        /// <summary>Puissance de calcul d'un produit ou d'une machine, par exemple « 36 TOPS ».</summary>
        public static string Compute(int compute) => $"{compute}\u00A0TOPS";

        public static string Name(Premises premises)
        {
            switch (premises)
            {
                case Premises.Garage: return "Garage";
                case Premises.Warehouse: return "Entrepôt";
                case Premises.DataCenter: return "Centre de données";
                case Premises.SmallChalet: return "Petit chalet";
                case Premises.LargeChalet: return "Grand chalet";
                case Premises.Refuge: return "Refuge des cimes";
                case Premises.Observatory: return "Observatoire";
                case Premises.SmallVilla: return "Petite villa";
                case Premises.LargeVilla: return "Grande villa";
                case Premises.Marina: return "Marina";
                case Premises.LagoonPalace: return "Palais du lagon";
                case Premises.GreatHouse: return "Grande maison";
                case Premises.CastleOffice: return "Château des machines";
                case Premises.RobotFactory: return "Usine Hikari";
                case Premises.SkyTower: return "Tour Asagiri";
                default: return "Chambre";
            }
        }

        /// <summary>Caractéristiques utiles au choix, par exemple « Support A4, DDR4, format compact ».</summary>
        public static string Specs(ProductDefinition product)
        {
            if (product.IsServer) return ServerSpecs(product);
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
                case ComponentCategory.PowerCord: parts.Add($"{product.LengthMm / 1000} m, du PC à une prise ou à une multiprise"); break;
                case ComponentCategory.PowerStrip: parts.Add($"{product.Outlets} PC sur une seule prise murale"); parts.Add($"câble de {product.LengthMm / 1000} m"); break;
                case ComponentCategory.NetworkCable: parts.Add($"{product.LengthMm / 1000} m, du PC à la box internet"); break;
                case ComponentCategory.Charm: parts.Add("Pour tous les PC"); break;
                case ComponentCategory.Cables: parts.Add("Habille les câbles de l'alimentation"); break;
            }
            return string.Join(", ", parts).Replace(" W", "\u00A0W").Replace(" mm", "\u00A0mm").Replace(" Go", "\u00A0Go");
        }

        private static string ServerSpecs(ProductDefinition product)
        {
            string watts = $"{product.WattsUsed / 1000.0:0.0}\u00A0kW";
            switch (product.Category)
            {
                case ComponentCategory.Case: return "Armoire vide, livrée sur votre quai";
                case ComponentCategory.Motherboard: return $"Support {product.Socket}, mémoire {product.MemoryType}";
                case ComponentCategory.Processor: return $"Support {product.Socket}, {product.WattsUsed}\u00A0W";
                case ComponentCategory.Cooler: return $"Pour des processeurs jusqu'à {product.Capacity}\u00A0W";
                case ComponentCategory.Memory: return $"{product.Gigabytes}\u00A0Go, {product.MemoryType}";
                case ComponentCategory.Storage: return $"{product.Gigabytes / 1000}\u00A0To";
                case ComponentCategory.PowerSupply: return $"Fournit {product.Capacity / 1000}\u00A0kW";
                default: return $"Huit accélérateurs, {product.Gigabytes}\u00A0Go, {watts}";
            }
        }
    }
}
