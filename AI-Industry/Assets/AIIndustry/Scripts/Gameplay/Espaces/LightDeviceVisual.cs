using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Active des lumières quand l'appareil fonctionne.</summary>
    public sealed class LightDeviceVisual : DeviceVisual
    {
        [SerializeField] private Light[] lights = Array.Empty<Light>();

        protected override void Apply(DeviceState state, bool instant)
        {
            foreach (Light item in lights) item.enabled = state.IsRunning;
        }
    }
}
