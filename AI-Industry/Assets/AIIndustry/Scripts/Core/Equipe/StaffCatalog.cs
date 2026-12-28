using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum StaffRole
    {
        /// <summary>Monte les PC à l'atelier.</summary>
        Builder = 0,
        /// <summary>Les porte chez les clients.</summary>
        Courier
    }

    /// <summary>Personne que l'on peut recruter.</summary>
    public sealed class EmployeeDefinition
    {
        internal EmployeeDefinition(string id, string name, StaffRole role, string motto, double speed, int share, long hireEuros)
        {
            Id = id;
            Name = name;
            Role = role;
            Motto = motto;
            Speed = speed;
            Share = share;
            HirePrice = Money.FromEuros(hireEuros);
        }

        public string Id { get; }
        public string Name { get; }
        public StaffRole Role { get; }

        /// <summary>Sa façon de se présenter.</summary>
        public string Motto { get; }

        /// <summary>1 pour un débutant ; 2 travaille deux fois plus vite.</summary>
        public double Speed { get; }

        /// <summary>Part de chaque vente qui lui revient, en pour cent. Pas de vente, pas de salaire.</summary>
        public int Share { get; }
        public Money HirePrice { get; }
    }

    /// <summary>Candidats et rythme de l'atelier. Tout l'équilibrage est ici.</summary>
    public static class StaffCatalog
    {
        /// <summary>Un établi par monteur, un crochet de clés par livreur.</summary>
        public const int MaxBuilders = 3, MaxCouriers = 2;

        /// <summary>Temps d'un débutant, en secondes de jeu.</summary>
        public const double BuildSeconds = 240, DeliverySeconds = 180;

        public static IReadOnlyList<EmployeeDefinition> All { get; } = new[]
        {
            new EmployeeDefinition("nils", "Nils", StaffRole.Builder, "J'apprends vite. Et je range mes vis.", 1, 6, 400000),
            new EmployeeDefinition("awa", "Awa", StaffRole.Builder, "Mes câbles passent tous derrière.", 1.4, 8, 1200000),
            new EmployeeDefinition("lucien", "Lucien", StaffRole.Builder, "Quarante ans d'horlogerie, puis les PC.", 1.8, 10, 3000000),
            new EmployeeDefinition("mika", "Mika", StaffRole.Builder, "Je monte un PC le temps d'un café.", 2.4, 13, 7500000),
            new EmployeeDefinition("tess", "Tess", StaffRole.Courier, "Je connais chaque virage de la vallée.", 1, 4, 300000),
            new EmployeeDefinition("omar", "Omar", StaffRole.Courier, "Jamais un carton cabossé.", 1.5, 6, 1500000),
            new EmployeeDefinition("frida", "Frida", StaffRole.Courier, "La neige ? Je suis née dedans.", 2.2, 8, 4500000)
        };

        public static EmployeeDefinition Find(string id) => All.FirstOrDefault(item => item.Id == id);
        public static int Max(StaffRole role) => role == StaffRole.Builder ? MaxBuilders : MaxCouriers;

        /// <summary>Prix des pièces d'une commande : l'atelier les achète au moment de la monter.</summary>
        public static Money PartsPrice(Money reward) => Money.FromCents((long)Math.Ceiling(reward.Cents / OrderCatalog.Margin));
    }
}
