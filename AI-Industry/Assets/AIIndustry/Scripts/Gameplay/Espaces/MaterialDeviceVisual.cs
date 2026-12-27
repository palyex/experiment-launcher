using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Change le matériau d'une surface selon l'état : ampoule, voyant, écran.</summary>
    public sealed class MaterialDeviceVisual : DeviceVisual
    {
        [SerializeField] private Renderer target;
        [SerializeField] private Material runningMaterial;
        [SerializeField] private Material stoppedMaterial;

        protected override void Apply(DeviceState state, bool instant)
        {
            target.sharedMaterial = state.IsRunning ? runningMaterial : stoppedMaterial;
        }
    }
}
