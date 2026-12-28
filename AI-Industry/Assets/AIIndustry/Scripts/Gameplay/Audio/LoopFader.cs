using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Son continu qui monte et descend en douceur : ventilateur, moteur.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class LoopFader : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.3f;
        [SerializeField, Min(0.01f)] private float seconds = 1.5f;
        [Tooltip("Hauteur du son au démarrage : un ventilateur prend de la vitesse.")]
        [SerializeField, Range(0.3f, 1f)] private float startPitch = 0.55f;

        private AudioSource _source;
        private float _level;
        private float _share = 1f;
        private bool _active;

        public bool IsActive => _active;

        /// <summary>Part du volume prévu, de 0 à 1.</summary>
        public float Level
        {
            get => _share;
            set
            {
                if (Mathf.Approximately(_share, value)) return;
                _share = value;
                enabled = true;
            }
        }

        public void SetActive(bool active)
        {
            _active = active;
            enabled = true;
        }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            Apply();
        }

        private void Update()
        {
            _level = Mathf.MoveTowards(_level, _active ? 1f : 0f, Time.deltaTime / seconds);
            Apply();
            if (_level == 0f && !_active) enabled = false; // en marche, il suit le réglage du volume
        }

        private void Apply()
        {
            _source.volume = volume * _level * _share * LocalPreferences.MachinesLevel;
            _source.pitch = Mathf.Lerp(startPitch, 1f, _level);
            if (_level > 0f && !_source.isPlaying) _source.Play();
            else if (_level <= 0f && _source.isPlaying) _source.Stop();
        }
    }
}
