using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le livreur : il arrive avec le prochain colis. Chaque société a son véhicule, et ce n'est jamais deux fois de suite la même.</summary>
    public sealed class DeliveryVan : ServiceVan
    {
        protected override string Message => $"{Current.company} dépose vos colis sur le parking, dans la zone marquée au sol.";

        protected override int Choose(int count, int last) => (last + UnityEngine.Random.Range(1, count)) % count;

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
