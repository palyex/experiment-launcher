using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ambiance extérieure : pleine dehors, étouffée derrière les murs.</summary>
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public sealed class OutdoorAmbience : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float outdoorVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float indoorVolume = 0.1f;

        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private LocalGame _game;
        private float _outside;

        public void Initialize(LocalGame game)
        {
            _source = GetComponent<AudioSource>();
            _filter = GetComponent<AudioLowPassFilter>();
            _game = game;
            _source.Play();
        }

        private void Update()
        {
            if (_game == null) return;
            bool outside = !_game.Space.Contains(_game.Player.transform.position);
            _outside = Mathf.MoveTowards(_outside, outside ? 1f : 0f, Time.deltaTime / 0.6f);
            _source.volume = Mathf.Lerp(indoorVolume, outdoorVolume, _outside);
            _filter.cutoffFrequency = Mathf.Lerp(900f, 20000f, _outside * _outside);
        }
    }
}
