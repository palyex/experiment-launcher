using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Feu de moteur : flammes, fumée noire et lueur sur le capot d'une voiture, puis vapeur quand l'eau arrive dessus.</summary>
    public sealed class CarFire : MonoBehaviour
    {
        [Tooltip("Flammes, de la plus basse à la plus haute.")]
        [SerializeField] private Transform[] flames = Array.Empty<Transform>();
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private ParticleSystem embers;
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private Light glow;
        [SerializeField] private LoopFader crackle;

        private Transform _car;
        private Vector3 _place;
        private Vector3[] _sizes;
        private float _shown, _seed;

        /// <summary>Force du feu, de 0 (éteint) à 1.</summary>
        public float Strength { get; private set; }
        public bool IsBurning => Strength > 0f;

        /// <summary>Eau qui tombe sur le feu, de 0 à 1.</summary>
        public float Water { get; set; }

        private void Awake()
        {
            _sizes = Array.ConvertAll(flames, flame => flame.localScale);
            _seed = UnityEngine.Random.value * 50f;
            Draw(0f);
        }

        /// <param name="place">Point qui brûle, dans le repère de la voiture.</param>
        internal void Light(Transform car, Vector3 place)
        {
            (_car, _place) = (car, place);
            transform.position = car.TransformPoint(place);
            Strength = 0.02f;
            _shown = 0f;
        }

        internal void Set(float strength) => Strength = Mathf.Clamp01(strength);

        internal void Clear()
        {
            Strength = Water = 0f;
            _car = null;
        }

        private void LateUpdate()
        {
            if (_car != null) transform.position = _car.TransformPoint(_place);
            transform.rotation = Quaternion.identity; // une flamme monte toujours droit
            _shown = Mathf.MoveTowards(_shown, Strength, Time.deltaTime * 0.7f);
            Draw(_shown);
        }

        private void Draw(float strength)
        {
            float time = Time.time;
            bool isLit = strength > 0.005f;
            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i].gameObject.activeSelf != isLit) flames[i].gameObject.SetActive(isLit);
                float dance = 0.82f + 0.36f * Mathf.PerlinNoise(_seed + time * 3.1f, i * 7.3f), size = Mathf.Lerp(0.25f, 1f, strength);
                flames[i].localScale = Vector3.Scale(_sizes[i], new Vector3(size, size * dance, size));
            }
            glow.enabled = isLit;
            glow.intensity = strength * (16f + 9f * Mathf.PerlinNoise(_seed, time * 6f));
            Emit(smoke, Strength > 0f ? 5f + 24f * strength : _car != null ? 4f : 0f);
            Emit(embers, strength * 16f * (1f - Water));
            Emit(steam, Water * (6f + 46f * strength));
            crackle.Level = Mathf.Clamp01(strength * 1.3f);
            if (crackle.IsActive != isLit) crackle.SetActive(isLit);
        }

        private static void Emit(ParticleSystem system, float rate)
        {
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            if (rate > 0f && !system.isPlaying) system.Play();
        }
    }
}
