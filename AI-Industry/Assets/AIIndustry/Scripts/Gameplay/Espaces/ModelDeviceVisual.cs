using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Fait tourner les hélices et allume les voyants d'un modèle quand l'appareil fonctionne.</summary>
    public sealed class ModelDeviceVisual : DeviceVisual
    {
        [SerializeField] private ProductModel model;

        protected override void Apply(DeviceState state, bool instant) => model.SetRunning(state.IsRunning);
    }
}
