using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Fait entendre un son continu tant que l'appareil fonctionne.</summary>
    public sealed class LoopDeviceVisual : DeviceVisual
    {
        [SerializeField] private LoopFader loop;

        protected override void Apply(DeviceState state, bool instant) => loop.SetActive(state.IsRunning);
    }
}
