using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Joue les sons courts. Un petit nombre de sources est réutilisé : rien n'est créé en cours de partie.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int SourceCount = 16;

        [SerializeField] private SoundLibrary library;

        private readonly AudioSource[] _sources = new AudioSource[SourceCount];
        private int _next;

        /// <summary>Dernier son joué, pour les tests automatiques.</summary>
        public SoundId? LastPlayed { get; private set; }

        /// <summary>Son sans position : interface, objet que l'on tient.</summary>
        public void Play(SoundId id) => Play(id, transform.position, 0f, 1f, 0f);

        /// <summary>Son qui vient d'un point du décor.</summary>
        /// <param name="pitch">Hauteur exacte, ou 0 pour une petite variation naturelle.</param>
        public void PlayAt(SoundId id, Vector3 position, float volume = 1f, float pitch = 0f) => Play(id, position, 1f, volume, pitch);

        private void Awake()
        {
            for (int i = 0; i < SourceCount; i++)
            {
                AudioSource source = new GameObject("Source_" + (i + 1)).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.minDistance = 1.2f;
                source.maxDistance = 25f;
                _sources[i] = source;
            }
        }

        private void Play(SoundId id, Vector3 position, float spatial, float volume, float pitch)
        {
            SoundLibrary.Entry entry = library.Find(id);
            if (entry == null || entry.clips.Length == 0) return;
            AudioSource source = _sources[_next];
            _next = (_next + 1) % SourceCount;
            source.transform.position = position;
            source.spatialBlend = spatial;
            source.pitch = pitch > 0f ? pitch : Random.Range(0.96f, 1.04f);
            source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            source.volume = entry.volume * volume * LocalPreferences.EffectsLevel;
            source.Play();
            LastPlayed = id;
        }
    }
}
