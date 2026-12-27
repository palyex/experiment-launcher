using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Camionnette de livraison : elle arrive avec le prochain colis.</summary>
    public sealed class DeliveryVan : ServiceVan
    {
        protected override string Message => "Le livreur dépose vos colis sur le parking, dans la zone marquée au sol.";

        protected override float SecondsToArrival
        {
            get
            {
                float next = float.MaxValue;
                foreach (IReadOnlyHardwareItem item in Hardware.Items)
                    if (item.Place == ItemPlace.InTransit) next = Mathf.Min(next, (float)item.SecondsLeft);
                return next;
            }
        }
    }
}
