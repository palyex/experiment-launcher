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
        Courier,
        /// <summary>Trouve des commandes et les vend plus cher.</summary>
        Seller,
        /// <summary>Améliore l'IA : elle rapporte davantage.</summary>
        Engineer
    }

    /// <summary>Personne que l'on peut recruter.</summary>
    public sealed class EmployeeDefinition
    {
        internal EmployeeDefinition(string id, string name, StaffRole role, string motto, double speed, int share, long hireEuros, bool isCompany = false)
        {
            Id = id;
            Name = name;
            Role = role;
            Motto = motto;
            Speed = speed;
            Share = share;
            HirePrice = Money.FromEuros(hireEuros);
            IsCompany = isCompany;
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

        /// <summary>Vrai s'il se recrute au Japon, où l'on dirige une entreprise ; faux s'il travaille dans les ateliers des autres régions.</summary>
        public bool IsCompany { get; }

        /// <summary>Ce qu'un commercial ajoute au prix des ventes, ou un ingénieur à ce que rapporte l'IA, en pour cent. Zéro pour les autres.</summary>
        public int Boost => Role == StaffRole.Seller ? (int)Math.Round(Speed * 5) : Role == StaffRole.Engineer ? (int)Math.Round(Speed * 6) : 0;
    }

    /// <summary>Candidats et rythme de l'atelier. Tout l'équilibrage est ici.</summary>
    public static class StaffCatalog
    {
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
            new EmployeeDefinition("frida", "Frida", StaffRole.Courier, "La neige ? Je suis née dedans.", 2.2, 8, 4500000),

            Hire("haruto", "Haruto", StaffRole.Builder, "Premier jour, premier PC. Je suis prêt.", 1, 5, 12), Hire("yui", "Yui", StaffRole.Builder, "Une vis mal serrée, et je n'en dors pas.", 1.3, 6, 25),
            Hire("kenji", "Kenji", StaffRole.Builder, "Mon grand-père forgeait des sabres. Moi, des tours.", 1.6, 7, 50), Hire("sakura", "Sakura", StaffRole.Builder, "Je range les câbles comme un jardin.", 1.8, 7, 80),
            Hire("daichi", "Daichi", StaffRole.Builder, "Deux PC avant le déjeuner. Sans courir.", 2, 8, 120), Hire("hana", "Hana", StaffRole.Builder, "Je monte les yeux fermés. Presque.", 2.3, 8, 200),
            Hire("ren", "Ren", StaffRole.Builder, "Champion de Tokyo de montage rapide.", 2.6, 9, 340), Hire("aiko", "Aiko", StaffRole.Builder, "Chaque geste compte. Aucun n'est perdu.", 3, 10, 600),
            Hire("sota", "Sota", StaffRole.Courier, "Le vélo d'abord. Puis le camion.", 1, 3, 10), Hire("mei", "Mei", StaffRole.Courier, "Toujours à l'heure, à la seconde près.", 1.4, 4, 30),
            Hire("takumi", "Takumi", StaffRole.Courier, "Je connais toutes les ruelles.", 1.7, 5, 70), Hire("rin", "Rin", StaffRole.Courier, "Fragile ? Je conduis comme sur des œufs.", 2, 5, 130),
            Hire("kaito", "Kaito", StaffRole.Courier, "Le train passe, moi aussi.", 2.4, 6, 260), Hire("nanami", "Nanami", StaffRole.Courier, "Déjà livré.", 2.9, 7, 500),
            Hire("riku", "Riku", StaffRole.Seller, "Un bon thé, et le client signe.", 1, 2, 60), Hire("emi", "Emi", StaffRole.Seller, "Je n'ai jamais entendu « non » deux fois.", 1.6, 3, 220), Hire("shin", "Shin", StaffRole.Seller, "J'ai vendu un ventilateur au pôle Nord.", 2.4, 4, 700),
            Hire("asahi", "Asahi", StaffRole.Engineer, "Votre IA parle bien. Elle peut parler mieux.", 1, 0, 90), Hire("mio", "Mio", StaffRole.Engineer, "Je lis ses erreurs comme un roman.", 1.5, 0, 260),
            Hire("yuto", "Yuto", StaffRole.Engineer, "Moins de calculs, plus d'idées.", 2, 0, 650), Hire("kiyomi", "Kiyomi", StaffRole.Engineer, "J'ai appris à une IA à faire une blague. Elle était bonne.", 3, 0, 1600)
        };

        /// <summary>Candidat japonais. Son prix est en millions d'euros.</summary>
        private static EmployeeDefinition Hire(string id, string name, StaffRole role, string motto, double speed, int share, long millions) => new EmployeeDefinition(id, name, role, motto, speed, share, millions * 1000000, true);

        /// <summary>Personnes que l'on peut recruter dans ce local.</summary>
        public static IEnumerable<EmployeeDefinition> For(PremisesDefinition premises) => All.Where(item => item.IsCompany == RegionCatalog.Get(premises.Region).IsCompany);

        public static EmployeeDefinition Find(string id) => All.FirstOrDefault(item => item.Id == id);

        /// <summary>Postes de ce métier dans un local.</summary>
        public static int Max(StaffRole role, PremisesDefinition premises) =>
            role == StaffRole.Builder ? premises.Builders : role == StaffRole.Courier ? premises.Couriers : role == StaffRole.Seller ? premises.Sellers : premises.Engineers;

        /// <summary>Prix des pièces d'une commande : l'atelier les achète au moment de la monter.</summary>
        public static Money PartsPrice(Money reward) => Money.FromCents((long)Math.Ceiling(reward.Cents / OrderCatalog.Margin));
    }
}
