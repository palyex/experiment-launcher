using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Lumière d'un feu de cheminée : elle vacille sans jamais s'éteindre.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class FireLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float flicker = 0.35f;

        private Light _light;
        private float _full;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _full = _light.intensity;
        }

        private void Update() => _light.intensity = _full * (1f - flicker * Mathf.PerlinNoise(Time.time * 4.2f, 0.5f) - flicker * 0.5f * Mathf.PerlinNoise(Time.time * 11f, 7.5f));
    }
}
