using System;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Neige sur les routes de la montagne. Une tempête les recouvre ; ce qui roule y laisse ses traces et les déneigeuses les dégagent.
    /// L'épaisseur vient d'un seul nombre, la neige tombée, et d'une carte des routes qui retient ce qu'il en était au dernier passage :
    /// épaisseur = neige tombée - valeur retenue. La neige qui tombe ne demande donc aucun calcul par case.
    /// Comme les voitures, c'est un décor calculé par chaque ordinateur.
    /// </summary>
    public sealed class SnowyRoads : MonoBehaviour
    {
        /// <summary>Taille d'une case de la carte, en mètres, et épaisseur de neige la plus grande.</summary>
        public const float Cell = 0.3f, Deepest = 0.17f;

        private const float StormFall = 1f / 65f, SnowFall = 1f / 420f, MeltSeconds = 100f, CalmSeconds = 25f, SendSeconds = 0.1f, CountSeconds = 1f, CountStep = 6f;
        private const float CloseAt = 0.42f, OpenAt = 0.12f, CallAt = 0.25f;

        private static readonly int Mask = Shader.PropertyToID("_NeigeCarte"), Zone = Shader.PropertyToID("_NeigeZone"), State = Shader.PropertyToID("_NeigeEtat");

        [Tooltip("Zone couverte par la carte, en x et z.")]
        [SerializeField] private Rect area;
        [Tooltip("Couche de neige posée sur les routes.")]
        [SerializeField] private Renderer[] covers = Array.Empty<Renderer>();

        private SkyView _sky;
        private NotificationChannel _notifications;
        private Vector2[] _lanes;
        private float[] _cleared;
        private ushort[] _pixels;
        private Texture2D _map;
        private int _columns, _rows;
        private float _fallen, _kept = 1f, _send, _count, _calm;
        private bool _isDirty;

        /// <summary>Neige moyenne sur les voies, de 0 à 1.</summary>
        public float Average { get; private set; }

        /// <summary>Vrai tant que la route est trop enneigée pour les habitants.</summary>
        public bool IsClosed { get; private set; }

        /// <summary>Vrai quand les déneigeuses doivent sortir.</summary>
        public bool NeedsPloughs { get; private set; }

        /// <summary>Allure des voitures : elles ralentissent sur la neige.</summary>
        public float Pace => Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(Mathf.Max(Average * 2f, _sky != null && _sky.Snow > 0.9f ? 0.7f : 0f)));

        internal void Initialize(SkyView sky, NotificationChannel notifications, TrafficPlan plan)
        {
            _sky = sky;
            _notifications = notifications;
            _lanes = plan.Routes.SelectMany(route => Enumerable.Range(0, (int)(route.Length / CountStep)).Select(i => route.At(i * CountStep))).Where(at => area.Contains(at)).ToArray();
            _columns = Mathf.CeilToInt(area.width / Cell);
            _rows = Mathf.CeilToInt(area.height / Cell);
            _cleared = new float[_columns * _rows];
            _pixels = new ushort[_cleared.Length];
            _map = new Texture2D(_columns, _rows, TextureFormat.RHalf, false, true) { name = "Neige_Routes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Send();
            Show();
        }

        private void OnDestroy()
        {
            if (_map != null) Destroy(_map);
        }

        /// <summary>Épaisseur à cet endroit, de 0 (dégagé) à 1.</summary>
        public float DepthAt(Vector3 place)
        {
            if (_cleared == null || !TryCell(place.x, place.z, out int cell)) return 0f;
            return Mathf.Clamp01(_fallen - _cleared[cell]) * _kept;
        }

        private bool TryCell(float x, float z, out int cell)
        {
            int column = Mathf.FloorToInt((x - area.xMin) / Cell), row = Mathf.FloorToInt((z - area.yMin) / Cell);
            cell = row * _columns + column;
            return column >= 0 && row >= 0 && column < _columns && row < _rows;
        }

        /// <summary>Dégage un rectangle, et n'y laisse que « left » d'épaisseur.</summary>
        public void Clear(Vector3 middle, Vector3 forward, float halfWidth, float halfLength, float left)
        {
            if (_cleared == null || _fallen <= 0f) return;
            var ahead = new Vector2(forward.x, forward.z);
            ahead.Normalize();
            var side = new Vector2(ahead.y, -ahead.x);
            float level = _fallen - left;
            for (float w = -halfWidth; w <= halfWidth + 0.01f; w += Cell * 0.7f)
                for (float l = -halfLength; l <= halfLength + 0.01f; l += Cell * 0.7f)
                {
                    Vector2 at = side * w + ahead * l;
                    if (!TryCell(middle.x + at.x, middle.z + at.y, out int cell) || _cleared[cell] >= level) continue;
                    _cleared[cell] = level;
                    _pixels[cell] = Mathf.FloatToHalf(level);
                    _isDirty = true;
                }
        }

        /// <summary>Traces des deux files de roues.</summary>
        public void Track(Transform vehicle, float halfWidth, float halfLength)
        {
            if (_fallen <= 0f) return;
            foreach (float side in new[] { -halfWidth, halfWidth })
            {
                Vector3 wheel = vehicle.position + vehicle.right * side;
                float depth = DepthAt(wheel);
                if (depth > 0.06f) Clear(wheel, vehicle.forward, 0.14f, halfLength, Mathf.Min(depth, 0.3f));
            }
        }

        /// <summary>Outil de test : une épaisseur de neige d'un coup.</summary>
        public void Cover(float depth)
        {
            _fallen += depth;
            _kept = 1f;
            Count();
            Show();
        }

        private void Update()
        {
            if (_sky == null) return;
            float seconds = Time.deltaTime, snow = _sky.Snow;
            bool isStorm = snow > 0.9f;
            if (_kept >= 1f) _fallen += seconds * (isStorm ? StormFall : snow > 0.5f && _fallen > 0f ? SnowFall : 0f);
            if (isStorm && _fallen <= 0f) _fallen = 0.001f;
            _calm = snow > 0.5f || Average > OpenAt ? 0f : _calm + seconds;
            if (_kept < 1f || _fallen > 0f && _calm > CalmSeconds) Melt(seconds);

            if ((_count -= seconds) <= 0f)
            {
                _count = CountSeconds;
                Count();
            }
            _send -= seconds;
            if (_isDirty && _send <= 0f) Send();
            Show();
        }

        /// <summary>Le sel et les roues font disparaître ce qui reste, puis tout repart de zéro.</summary>
        private void Melt(float seconds)
        {
            _kept = Mathf.MoveTowards(Mathf.Min(_kept, 0.999f), 0f, seconds / MeltSeconds);
            if (_kept > 0f) return;
            _kept = 1f;
            _fallen = 0f;
            Array.Clear(_cleared, 0, _cleared.Length);
            Array.Clear(_pixels, 0, _pixels.Length);
            Send();
        }

        private void Count()
        {
            float sum = 0f;
            foreach (Vector2 at in _lanes) sum += DepthAt(new Vector3(at.x, 0f, at.y));
            Average = sum / Mathf.Max(1, _lanes.Length);
            NeedsPloughs = Average > (NeedsPloughs ? 0.05f : CallAt);
            bool isClosed = Average > (IsClosed ? OpenAt : CloseAt);
            if (isClosed == IsClosed) return;
            IsClosed = isClosed;
            _notifications.Post(isClosed ? "La tempête recouvre la route : la circulation s'arrête, les déneigeuses sont en chemin." : "Les déneigeuses ont dégagé la route : la circulation reprend.");
        }

        private void Send()
        {
            _map.SetPixelData(_pixels, 0);
            _map.Apply(false);
            _isDirty = false;
            _send = SendSeconds;
        }

        private void Show()
        {
            Shader.SetGlobalTexture(Mask, _map);
            Shader.SetGlobalVector(Zone, new Vector4(area.xMin, area.yMin, 1f / (_columns * Cell), 1f / (_rows * Cell)));
            Shader.SetGlobalVector(State, new Vector4(_fallen, _kept, Deepest, Cell));
            bool isVisible = _fallen > 0.02f;
            foreach (Renderer cover in covers)
                if (cover.enabled != isVisible) cover.enabled = isVisible;
        }
    }
}
