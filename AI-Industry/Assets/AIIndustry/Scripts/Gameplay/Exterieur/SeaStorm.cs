using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// L'orage des îles : une trombe d'eau se forme au large, tourne autour de l'île, puis lance une grande vague qui recouvre la plage.
    /// Elle ne casse rien : elle déporte seulement les bateaux et les nageurs trop curieux, et l'eau n'atteint jamais les maisons.
    /// Son chemin ne dépend que de l'heure de la partie : à plusieurs, tout le monde voit la même.
    /// </summary>
    public sealed class SeaStorm : MonoBehaviour
    {
        /// <summary>Hauteur de la trombe, de la mer aux nuages.</summary>
        public const float Height = 120f;

        private const float FormSeconds = 14f, FadeSeconds = 16f, Turn = 0.9f, Offshore = 58f, Wander = 16f, WaveAfter = 62f, WaveSpeed = 12.5f, WaveFrom = -330f, WaveTo = 260f, WaveHeight = 1.7f,
            Reach = 48f, Core = 7f, Swirl = 4.6f, Suck = 2.2f;

        private static readonly int Strength = Shader.PropertyToID("_Force");
        private static SeaStorm s_current;

        [Tooltip("Entonnoir et voile d'embruns : leur matière suit la force de la trombe.")]
        [SerializeField] private Renderer[] funnel = System.Array.Empty<Renderer>();
        [SerializeField] private Transform spout;
        [Tooltip("Embruns arrachés à la mer.")]
        [SerializeField] private ParticleSystem spray;
        [Tooltip("Nuage sombre où elle se perd.")]
        [SerializeField] private ParticleSystem cloud;
        [SerializeField] private LoopFader howl;
        [Tooltip("Grondement de la grande vague.")]
        [SerializeField] private LoopFader roar;

        private LocalGame _game;
        private MaterialPropertyBlock _look;
        private float _age, _force, _start, _wave = -1f;
        private bool _wasStormy, _hasWaved;
        private Vector2 _waveWay;

        /// <summary>De 0 (pas de trombe) à 1.</summary>
        public float Force => _force;
        public Vector3 Place => spout.position;

        /// <summary>La grande vague est en route.</summary>
        public bool IsWaving => _wave >= 0f;

        internal void Initialize(LocalGame game, SkyView sky)
        {
            _game = game;
            _look = new MaterialPropertyBlock();
            Show(0f);
        }

        private void OnEnable() => s_current = this;

        private void OnDisable()
        {
            if (s_current == this) s_current = null;
        }

        /// <summary>Courant qui entraîne ce qui flotte près de la trombe ou sur la grande vague, en mètres par seconde.</summary>
        public static bool TryPull(Vector3 at, out Vector3 pull)
        {
            pull = Vector3.zero;
            if (s_current == null) return false;
            if (s_current._force > 0.05f)
            {
                Vector3 towards = s_current.spout.position - at;
                towards.y = 0f;
                float away = towards.magnitude;
                if (away < Reach && away > 0.1f)
                {
                    towards /= away;
                    float near = 1f - away / Reach;
                    // Au cœur, elle rejette vers l'extérieur : on n'y reste jamais coincé.
                    pull = (Vector3.Cross(Vector3.up, towards) * (Swirl * Mathf.Sqrt(near)) + towards * (away < Core ? -Suck * 2f : Suck * near)) * s_current._force;
                }
            }
            if (s_current._wave >= 0f)
            {
                float lift = Mathf.Max(0f, SeaView.SurgeAt(new Vector2(at.x, at.z)));
                pull += new Vector3(s_current._waveWay.x, 0f, s_current._waveWay.y) * (lift * 1.5f);
            }
            return pull.sqrMagnitude > 0.0001f;
        }

        private void Update()
        {
            if (_game == null) return;
            IReadOnlyWorld world = _game.Gateway.World;
            bool isStormy = world.Weather == Weather.Storm && !_game.IsAtTitle;
            if (isStormy && !_wasStormy)
            {
                // Un départ différent à chaque orage, le même sur toutes les machines.
                int seed = world.Day * 7 + Mathf.RoundToInt((float)world.Hour / 3f);
                _start = Mathf.Repeat(seed * 137.5f, 360f);
                _age = 0f;
                _hasWaved = false;
                _game.Notifications.Post("Une trombe d'eau se forme au large ! Éloignez votre bateau, elle l'entraînerait.");
            }
            _wasStormy = isStormy;
            _age += Time.deltaTime;
            Show(Mathf.MoveTowards(_force, isStormy ? 1f : 0f, Time.deltaTime / (isStormy ? FormSeconds : FadeSeconds)));
            if (_force > 0f) Move();
            if (isStormy && !_hasWaved && _age > WaveAfter) StartWave();
            if (_wave >= 0f) RunWave();
        }

        /// <summary>Elle longe l'île en zigzag, sans jamais toucher la côte.</summary>
        private void Move()
        {
            float angle = (_start + _age * Turn) * Mathf.Deg2Rad, far = Offshore + Wander * Mathf.Sin(_age * 0.11f) + 7f * Mathf.Sin(_age * 0.31f);
            var at = new Vector3(IslandsPlan.Center.x + Mathf.Cos(angle) * (IslandsPlan.Half.x + far), SeaView.Level, IslandsPlan.Center.y + Mathf.Sin(angle) * (IslandsPlan.Half.y + far));
            spout.position = at;
        }

        private void Show(float force)
        {
            _force = force;
            bool isThere = force > 0.001f;
            if (spout.gameObject.activeSelf != isThere) spout.gameObject.SetActive(isThere);
            if (howl.IsActive != isThere) howl.SetActive(isThere);
            howl.Level = force;
            if (!isThere) return;
            foreach (Renderer part in funnel)
            {
                part.GetPropertyBlock(_look);
                _look.SetFloat(Strength, force);
                part.SetPropertyBlock(_look);
            }
            Emit(spray, 90f * Mathf.InverseLerp(0.25f, 1f, force));
            Emit(cloud, 7f * Mathf.InverseLerp(0f, 0.4f, force));
        }

        private static void Emit(ParticleSystem system, float rate)
        {
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            if (rate > 0f && !system.isPlaying) system.Play();
        }

        private void StartWave()
        {
            _hasWaved = true;
            Vector3 from = spout.position;
            _waveWay = (IslandsPlan.Center - new Vector2(from.x, from.z)).normalized;
            _wave = 0f;
            _game.Notifications.Post("La mer se retire… une grande vague arrive ! Les maisons ne craignent rien.");
        }

        private void RunWave()
        {
            _wave += Time.deltaTime;
            float front = WaveFrom + _wave * WaveSpeed;
            if (front > WaveTo)
            {
                _wave = -1f;
                SeaView.SetSurge(Vector2.up, 0f, 0f);
                roar.SetActive(false);
                return;
            }
            SeaView.SetSurge(_waveWay, front, WaveHeight * Mathf.SmoothStep(0f, 1f, Mathf.Min((front - WaveFrom) / 90f, (WaveTo - front) / 130f)));
            // Le grondement vient du point de la crête le plus proche de soi.
            Vector3 player = _game.Player.transform.position;
            Vector2 near = new Vector2(player.x, player.z) - IslandsPlan.Center;
            near += _waveWay * (front - Vector2.Dot(near, _waveWay)) + IslandsPlan.Center;
            roar.transform.position = new Vector3(near.x, SeaView.Level, near.y);
            if (!roar.IsActive) roar.SetActive(true);
        }
    }
}
