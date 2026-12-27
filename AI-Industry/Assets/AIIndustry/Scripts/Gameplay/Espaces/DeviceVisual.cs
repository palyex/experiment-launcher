using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Base des effets visibles d'un appareil : lumière, voyant, bouton qui bascule.</summary>
    public abstract class DeviceVisual : MonoBehaviour
    {
        [Tooltip("Appareil dont cet effet suit l'état.")]
        [SerializeField] private DeviceView device;

        protected virtual void Awake() => device.StateChanged += Apply;

        protected virtual void OnDestroy()
        {
            if (device != null) device.StateChanged -= Apply;
        }

        protected abstract void Apply(DeviceState state, bool instant);
    }
}
