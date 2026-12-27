using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Camionnette de l'électricien : elle arrive quelques secondes avant la fin des travaux.</summary>
    public sealed class ElectricianVan : ServiceVan
    {
        [Tooltip("Durée des travaux une fois sur place.")]
        [SerializeField, Min(0f)] private float workSeconds = 5f;

        protected override string Message => "L'électricien travaille chez vous. Ses travaux se commandent dans l'application Énergie.";

        protected override float SecondsToArrival => Context.Profile.Energy.Job == ElectricianJob.None ? float.MaxValue : Mathf.Max(0f, (float)Context.Profile.Energy.JobSecondsLeft - workSeconds);
    }
}
