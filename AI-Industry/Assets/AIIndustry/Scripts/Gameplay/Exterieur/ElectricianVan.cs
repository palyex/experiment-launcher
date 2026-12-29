using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Camionnette de l'électricien : elle reste garée pendant tous les travaux.</summary>
    public sealed class ElectricianVan : ServiceVan
    {
        protected override string Message => "Samir est à votre tableau électrique. Ses travaux se commandent dans l'application Énergie.";

        protected override float SecondsToArrival => Context.Profile.Energy.Job == ElectricianJob.None ? float.MaxValue : Mathf.Max(0f, (float)(Context.Profile.Energy.JobSecondsLeft - EnergyCatalog.ElectricianVisitSeconds));
    }
}
