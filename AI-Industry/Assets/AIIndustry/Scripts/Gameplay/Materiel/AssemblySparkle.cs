using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Petits éclats et lueur à chaque pièce qui s'enclenche, et bouquet final quand le PC est complet.</summary>
    public sealed class AssemblySparkle : MonoBehaviour
    {
        private const float FadeSeconds = 0.4f;

        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light glow;
        [SerializeField] private float glowIntensity = 0.45f;

        private float _left;
        private float _strength;

        /// <param name="strength">De 0 à 1 ; au-delà, c'est le bouquet final.</param>
        public void Burst(Vector3 position, Vector3 up, float strength)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(up));
            sparks.Emit(Mathf.RoundToInt(5f + 16f * strength));
            glow.enabled = true;
            _strength = strength;
            _left = 1f;
        }

        private void Awake() => glow.enabled = false;

        private void Update()
        {
            if (_left <= 0f) return;
            _left -= Time.deltaTime / FadeSeconds;
            glow.intensity = glowIntensity * _strength * Mathf.Max(0f, _left) * _left;
            if (_left <= 0f) glow.enabled = false;
        }
    }
}
