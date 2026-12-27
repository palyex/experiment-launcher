using System;
using System.Globalization;
using AIIndustry.Core;

namespace AIIndustry.UI
{
    /// <summary>Textes et mesures de l'électricité, communs à l'écran de jeu et à l'ordinateur.</summary>
    internal static class EnergyTexts
    {
        // Séparateur fixé : la langue de l'ordinateur ne change pas l'affichage.
        private static readonly NumberFormatInfo Thousands = new NumberFormatInfo { NumberGroupSeparator = "\u00A0" };

        public static string Watts(int watts) => watts.ToString("#,0", Thousands) + "\u00A0W";
        public static string Degrees(double temperature) => $"{Math.Round(temperature)}\u00A0°C";
        public static string Name(Equipment equipment)
        {
            switch (equipment)
            {
                case Equipment.Fan: return "Ventilateur";
                case Equipment.SecondAirConditioner: return "Deuxième climatiseur";
                case Equipment.ThirdAirConditioner: return "Troisième climatiseur";
                default: return "Climatiseur";
            }
        }

        public static string Pitch(Equipment equipment) => equipment == Equipment.Fan ? "Fait baisser la température. Se pose où vous voulez." : "Rejette la chaleur dehors. De quoi calmer les plus gros PC.";

        /// <summary>Ce que le joueur doit savoir de la situation, en une phrase.</summary>
        public static string Advice(IReadOnlyPlayerProfile profile, out bool isAlert)
        {
            IReadOnlyPlayerEnergy energy = profile.Energy;
            isAlert = true;
            if (!energy.HasPower) return "Le courant est coupé. Remettez-le au tableau électrique, près de la porte.";
            if (energy.IsOverloaded) return "Trop d'appareils en marche. Éteignez-en un, sinon le courant va sauter.";
            if (energy.ComputerSpeed < 1) return $"Un PC a trop chaud et tourne à {Math.Round(energy.ComputerSpeed * 100)} % de sa vitesse. Rafraîchissez la pièce.";
            if (!profile.Lab.IsTraining && energy.WattsWhileTraining > energy.Capacity)
                return $"Pendant un entraînement il faudra {Watts(energy.WattsWhileTraining)}. C'est plus que votre installation.";
            isAlert = false;
            return "Tout va bien.";
        }
    }
}
