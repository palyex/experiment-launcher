using System;
using System.Collections.Generic;

namespace AIIndustry.Core
{
    /// <summary>Appareil qui rafraîchit le local, acheté dans l'application Énergie et installé aussitôt.</summary>
    public enum Equipment
    {
        Fan = 0,
        AirConditioner,
        SecondAirConditioner,
        ThirdAirConditioner
    }

    /// <summary>Ce que l'électricien vient faire.</summary>
    public enum ElectricianJob
    {
        None = 0,
        /// <summary>Installation plus puissante.</summary>
        Power,
        /// <summary>Une prise de plus.</summary>
        Socket
    }

    /// <summary>Chiffres de l'électricité et de la chaleur communs à tous les locaux. Le reste est dans PremisesCatalog.</summary>
    public static class EnergyCatalog
    {
        /// <summary>Appareils du local que les règles connaissent par leur nom.</summary>
        public const string BreakerId = "disjoncteur", DoorId = "porte", GateId = "portail", BayId = "baie", UpperBayId = "baie-etage", TopBayId = "baie-second";

        /// <summary>Vrai pour ce qui s'ouvre et se ferme : les visiteurs peuvent s'en servir.</summary>
        public static bool IsDoor(string deviceId) => deviceId == DoorId || deviceId == GateId || deviceId == BayId || deviceId == UpperBayId || deviceId == TopBayId;

        /// <summary>Le disjoncteur tolère une surcharge quelques secondes : le temps d'éteindre quelque chose.</summary>
        public const double OverloadSeconds = 6;
        public const double BillSeconds = 180;

        /// <summary>Temps que met l'électricien à venir et à faire les travaux. Le courant n'est jamais coupé pendant ce temps.</summary>
        public const double ElectricianSeconds = 92;

        /// <summary>Temps restant quand sa camionnette se gare, puis quand il commence au tableau.</summary>
        public const double ElectricianVisitSeconds = 77, ElectricianWorkSeconds = 68;

        /// <summary>Prix de l'électricité, en centimes par watt et par minute de jeu.</summary>
        public const double CentsPerWattMinute = 0.8;

        /// <summary>Part de sa puissance maximale qu'un PC consomme quand il ne calcule pas.</summary>
        public const double IdleLoad = 0.35;

        public const double OutsideTemperature = 21, ColdTemperature = 6;
        public const double DoorFactor = 0.75, FanFactor = 0.65;
        public const double RoomSeconds = 45, ComputerSeconds = 10;

        /// <summary>Au-delà, le PC ralentit ; à la seconde limite, il s'arrête pour se protéger.</summary>
        public const double SlowTemperature = 85, StopTemperature = 100, SlowestSpeed = 0.5;

        /// <summary>Degrés que prend une multiprise pleine pendant un entraînement, et part qui remonte dans les PC branchés dessus.</summary>
        public const double FullStripHeat = 52, StripShare = 0.25;

        /// <summary>À partir d'ici, une multiprise est brûlante. Elle ne casse jamais, mais ses PC chauffent davantage.</summary>
        public const double HotStrip = 60;

        public static readonly IReadOnlyList<Equipment> AllEquipment = new[] { Equipment.Fan, Equipment.AirConditioner, Equipment.SecondAirConditioner, Equipment.ThirdAirConditioner };

        /// <summary>Vitesse d'un PC à cette température, de SlowestSpeed à 1.</summary>
        public static double SpeedAt(double temperature)
        {
            double excess = (temperature - SlowTemperature) / (StopTemperature - SlowTemperature);
            return 1 - (1 - SlowestSpeed) * Math.Max(0, Math.Min(1, excess));
        }

        public static string DeviceId(Equipment equipment)
        {
            switch (equipment)
            {
                case Equipment.Fan: return "ventilateur";
                case Equipment.AirConditioner: return "climatiseur";
                case Equipment.SecondAirConditioner: return "climatiseur-2";
                default: return "climatiseur-3";
            }
        }

        /// <summary>Vrai si le joueur peut porter cet appareil et le poser ailleurs.</summary>
        public static bool IsMovable(string deviceId) => deviceId == DeviceId(Equipment.Fan);

        /// <summary>Vrai si ce local a la place pour cet appareil.</summary>
        public static bool IsAvailable(Premises premises, Equipment equipment) =>
            Enum.IsDefined(typeof(Equipment), equipment) && (int)equipment <= PremisesCatalog.Get(premises).AirConditioners;

        public static int Watts(Premises premises, Equipment equipment) =>
            equipment == Equipment.Fan ? PremisesCatalog.Get(premises).FanWatts : PremisesCatalog.Get(premises).AirConditionerWatts;

        public static Money Price(Premises premises, Equipment equipment) =>
            equipment == Equipment.Fan ? PremisesCatalog.Get(premises).FanPrice : PremisesCatalog.Get(premises).AirConditionerPrice;

        internal static double Clamp(double value, double min, double max) => double.IsNaN(value) ? min : Math.Max(min, Math.Min(max, value));
    }
}
