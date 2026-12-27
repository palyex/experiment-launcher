using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Incline un bouton selon la position de l'interrupteur, même sans courant.</summary>
    public sealed class RockerDeviceVisual : DeviceVisual
    {
        [SerializeField] private Transform rocker;
        [SerializeField] private Vector3 onAngles = new Vector3(6f, 0f, 0f);
        [SerializeField] private Vector3 offAngles = new Vector3(-6f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float duration = 0.07f;

        private Quaternion _target;
        private float _degreesPerSecond;

        protected override void Awake()
        {
            base.Awake();
            _target = rocker.localRotation;
            _degreesPerSecond = Quaternion.Angle(Quaternion.Euler(onAngles), Quaternion.Euler(offAngles)) / duration;
            enabled = false;
        }

        protected override void Apply(DeviceState state, bool instant)
        {
            _target = Quaternion.Euler(state.IsOn ? onAngles : offAngles);
            if (instant) rocker.localRotation = _target;
            enabled = !instant; // Update ne tourne que pendant le mouvement
        }

        private void Update()
        {
            rocker.localRotation = Quaternion.RotateTowards(rocker.localRotation, _target, _degreesPerSecond * Time.deltaTime);
            if (rocker.localRotation == _target) enabled = false;
        }
    }
}
