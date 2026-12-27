using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Rideau métallique : ses lames montent une à une dans leur coffre, au-dessus de l'ouverture.</summary>
    public sealed class ShutterDeviceVisual : DeviceVisual
    {
        private const float Closing = 0.02f;

        [Tooltip("Lames, de bas en haut.")]
        [SerializeField] private Transform[] slats = System.Array.Empty<Transform>();
        [SerializeField, Min(0.01f)] private float slatHeight = 0.115f;
        [Tooltip("Hauteur de l'ouverture.")]
        [SerializeField, Min(0.1f)] private float opening = 2.3f;
        [SerializeField] private BoxCollider body;
        [SerializeField, Min(0.1f)] private float seconds = 2.2f;

        private float _open, _target;

        protected override void Apply(DeviceState state, bool instant)
        {
            _target = state.IsOn ? 1f : 0f;
            if (instant)
            {
                _open = _target;
                Place();
            }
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
            float lift = _open * (opening - slatHeight * 0.5f);
            for (int i = 0; i < slats.Length; i++)
            {
                float y = slatHeight * (i + 0.5f) + lift;
                slats[i].localPosition = new Vector3(0f, y, 0f);
                slats[i].gameObject.SetActive(y < opening + slatHeight * 1.5f); // au-dessus, elles sont enroulées
            }
            float height = Mathf.Max(Closing, opening - lift);
            body.size = new Vector3(body.size.x, height, body.size.z);
            body.center = new Vector3(0f, lift + height / 2f, 0f);
        }
    }
}
