namespace AIIndustry.Core
{
    /// <summary>Appareil qui rafraîchit la pièce, acheté dans l'application Énergie et installé aussitôt.</summary>
    public enum Equipment
    {
        Fan = 0,
        AirConditioner
    }

    /// <summary>Chiffres de l'électricité et de la chaleur. Tout l'équilibrage est ici.</summary>
    public static class EnergyCatalog
    {
        /// <summary>Appareils de la chambre que les règles connaissent par leur nom.</summary>
        public const string BreakerId = "disjoncteur", DoorId = "porte";

        /// <summary>Le disjoncteur tolère une surcharge quelques secondes : le temps d'éteindre quelque chose.</summary>
        public const double OverloadSeconds = 6;
        public const double BillSeconds = 180;

        /// <summary>Prix de l'électricité, en centimes par watt et par minute de jeu.</summary>
        public const double CentsPerWattMinute = 0.8;

        /// <summary>Part de sa puissance maximale qu'un PC consomme quand il ne calcule pas.</summary>
        public const double IdleLoad = 0.35;

        public const double OutsideTemperature = 21;

        /// <summary>Degrés gagnés par watt dégagé, porte fermée, une fois la température stabilisée.</summary>
        public const double DegreesPerWatt = 0.03;
        public const double DoorFactor = 0.75, FanFactor = 0.65;

        /// <summary>Chaleur que le climatiseur rejette dehors, en watts.</summary>
        public const double AirConditionerWatts = 900;
        public const double RoomSeconds = 45, ComputerSeconds = 10;

        /// <summary>Au-delà, le PC ralentit ; à la seconde limite, il s'arrête pour se protéger.</summary>
        public const double SlowTemperature = 85, StopTemperature = 100, SlowestSpeed = 0.5;

        private static readonly int[] Capacities = { 600, 1200, 2400 };
        private static readonly int[] PlanPrices = { 0, 250, 900 };

        public static int PlanCount => Capacities.Length;

        /// <summary>Puissance disponible, en watts, avant que le disjoncteur ne saute.</summary>
        public static int Capacity(int plan) => Capacities[plan];
        public static Money PlanPrice(int plan) => Money.FromEuros(PlanPrices[plan]);

        public static string DeviceId(Equipment equipment) => equipment == Equipment.Fan ? "ventilateur" : "climatiseur";
        public static int Watts(Equipment equipment) => equipment == Equipment.Fan ? 45 : 450;
        public static Money Price(Equipment equipment) => Money.FromEuros(equipment == Equipment.Fan ? 45 : 390);
    }
}
