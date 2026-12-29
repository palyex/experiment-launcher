using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Baie vitrée : ses vantaux coulissent l'un derrière l'autre. Leurs collisions les suivent.</summary>
    public sealed class SlidingDeviceVisual : DeviceVisual
    {
        [SerializeField] private Transform[] leaves = System.Array.Empty<Transform>();
        [Tooltip("Place de chaque vantail, baie fermée.")]
        [SerializeField] private Vector3[] closedAt = System.Array.Empty<Vector3>();
        [Tooltip("Place de chaque vantail, baie ouverte.")]
        [SerializeField] private Vector3[] openAt = System.Array.Empty<Vector3>();
        [SerializeField, Min(0.1f)] private float seconds = 1.1f;

        private float _open, _target;

        protected override void Apply(DeviceState state, bool instant)
        {
            _target = state.IsOn ? 1f : 0f;
            if (instant) _open = _target;
            Place();
            enabled = !instant;
        }

        private void Update()
        {
            _open = Mathf.MoveTowards(_open, _target, Time.deltaTime / seconds);
            Place();
            if (Mathf.Approximately(_open, _target)) enabled = false;
        }

        private void Place()
        {
            float t = Mathf.SmoothStep(0f, 1f, _open);
            for (int i = 0; i < leaves.Length; i++) leaves[i].localPosition = Vector3.Lerp(closedAt[i], openAt[i], t);
        }
    }
}
