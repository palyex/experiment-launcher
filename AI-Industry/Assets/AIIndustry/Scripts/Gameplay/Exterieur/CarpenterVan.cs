using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Camionnette du menuisier : elle arrive quand il se met au travail, et l'attend.</summary>
    public sealed class CarpenterVan : ServiceVan
    {
        protected override string Message => "Le menuisier pose votre vitrine. On le fait venir depuis l'application Menuisier.";

        protected override float SecondsToArrival => Context.Profile.Showcases.Job == null ? float.MaxValue : Mathf.Max(0f, (float)(Context.Profile.Showcases.JobSecondsLeft - ShowcaseCatalog.WorkSeconds));
    }
}
