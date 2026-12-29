using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Ambiance extérieure : oiseaux le jour, grillons la nuit, pluie, vent et tonnerre.
    /// Pleine dehors, étouffée derrière les murs.
    /// </summary>
    [RequireComponent(typeof(AudioLowPassFilter))]
    public sealed class OutdoorAmbience : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float outdoorVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float indoorVolume = 0.1f;
        [Tooltip("On entend mieux la pluie sur le toit que les oiseaux.")]
        [SerializeField, Range(0f, 1f)] private float indoorRainVolume = 0.24f;
        [SerializeField] private AudioSource birds;
        [SerializeField] private AudioSource crickets;
        [SerializeField] private AudioSource rain;
        [SerializeField] private AudioSource wind;
        [SerializeField] private AudioSource thunder;
        [SerializeField] private AudioSource waves;
        [SerializeField] private AudioSource gulls;

        private AudioLowPassFilter _filter;
        private SkyView _sky;

        public AudioSource Birds => birds;
        public AudioSource Crickets => crickets;
        public AudioSource Rain => rain;

        public void Initialize(LocalGame game, SkyView sky)
        {
            _filter = GetComponent<AudioLowPassFilter>();
            _sky = sky;
            _sky.Thunder += OnThunder;
        }

        private void OnDestroy()
        {
            if (_sky != null) _sky.Thunder -= OnThunder;
        }

        private void Update()
        {
            if (_sky == null) return;
            float outside = _sky.Outside, volume = Mathf.Lerp(indoorVolume, outdoorVolume, outside), dry = 1f - Mathf.Clamp01(_sky.Rain * 1.8f), mild = _sky.IsCold ? 0f : 1f;
            Play(birds, volume * Mathf.InverseLerp(0.3f, 0.8f, _sky.Daylight) * dry * (_sky.IsCold ? 0.18f : _sky.IsTropical ? 0.5f : 1f));
            Play(crickets, volume * 0.6f * Mathf.InverseLerp(0.35f, 0.05f, _sky.Daylight) * dry * mild);
            Play(rain, Mathf.Lerp(indoorRainVolume, outdoorVolume, outside) * _sky.Rain);
            // Là-haut, le vent ne tombe jamais tout à fait.
            Play(wind, volume * 0.7f * (_sky.IsCold ? Mathf.Lerp(0.28f, 1f, Mathf.InverseLerp(0.1f, 1.4f, _sky.Wind)) : Mathf.InverseLerp(0.3f, 1.4f, _sky.Wind)));
            // La mer s'entend partout, plus fort quand le vent la pousse ; les mouettes se couchent avec le soleil.
            Play(waves, _sky.IsTropical ? volume * Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(0.2f, 1.3f, _sky.Wind)) : 0f);
            Play(gulls, _sky.IsTropical ? volume * 0.5f * Mathf.InverseLerp(0.3f, 0.8f, _sky.Daylight) * dry : 0f);
            _filter.cutoffFrequency = Mathf.Lerp(900f, 20000f, outside * outside);
        }

        private static void Play(AudioSource source, float volume)
        {
            source.volume = volume * LocalPreferences.AmbienceLevel;
            if (volume > 0.001f && !source.isPlaying) source.Play();
            else if (volume <= 0.001f && source.isPlaying) source.Stop();
        }

        private void OnThunder(float near)
        {
            thunder.pitch = Random.Range(0.85f, 1.05f);
            thunder.volume = Mathf.Lerp(0.35f, 0.85f, near) * Mathf.Lerp(0.6f, 1f, _sky.Outside) * LocalPreferences.AmbienceLevel;
            thunder.Play();
        }
    }
}
