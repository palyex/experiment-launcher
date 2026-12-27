using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Camionnette qui s'arrête devant le parking. Elle ne décide de rien : elle arrive au moment prévu par la partie,
    /// attend un peu, puis repart.
    /// </summary>
    public abstract class ServiceVan : HardwareInteractable
    {
        [SerializeField] private GameObject body;
        [SerializeField] private Transform[] wheels = System.Array.Empty<Transform>();
        [SerializeField] private LoopFader engine;
        [Tooltip("Points de la route, dans le repère du parent : entrée, arrêt, sortie.")]
        [SerializeField] private Vector3 enter;
        [SerializeField] private Vector3 stop;
        [SerializeField] private Vector3 leave;
        [SerializeField, Min(0.5f)] private float approachSeconds = 5f;
        [SerializeField, Min(0.1f)] private float waitSeconds = 3f;
        [SerializeField, Min(0.5f)] private float leaveSeconds = 5f;
        [SerializeField, Min(0.01f)] private float wheelRadius = 0.33f;

        private float _wait;
        private float _read, _next; // à plusieurs, le temps avance par pas : on le lisse entre deux
        private float _leaving = 1f; // 1 = partie

        public bool IsVisible => body.activeSelf;
        public override string ActionText => "Regarder";

        /// <summary>Secondes avant l'arrivée, ou float.MaxValue si personne n'est attendu.</summary>
        protected abstract float SecondsToArrival { get; }
        protected abstract string Message { get; }

        public override void Interact(IGameGateway gateway) => Context.Notifications.Post(Message);

        private void Awake() => Show(false);

        private void Update()
        {
            if (Hardware == null) return;
            float read = SecondsToArrival;
            _next = read != _read ? read : _next - Time.deltaTime;
            _read = read;
            float next = _next;

            bool parked = _wait > 0f;
            if (parked || _leaving < 1f && _leaving > 0f)
            {
                // Déjà sur place : elle attend tant qu'un autre colis arrive dans la foulée.
                if (parked && next <= approachSeconds) _wait = waitSeconds;
                _wait = Mathf.Max(0f, _wait - Time.deltaTime);
                if (_wait <= 0f) _leaving = Mathf.Min(1f, _leaving + Time.deltaTime / leaveSeconds);
                Drive(Vector3.Lerp(stop, leave, _leaving * _leaving));
                if (_leaving >= 1f) Show(false);
                return;
            }

            if (next > approachSeconds) return;
            if (!body.activeSelf)
            {
                transform.localPosition = enter;
                Show(true);
            }
            float remaining = Mathf.Max(0f, next - 0.4f) / approachSeconds; // arrêtée juste avant la dépose
            Drive(Vector3.Lerp(stop, enter, remaining * remaining));
            if (next > 0.4f) return;
            _wait = waitSeconds;
            _leaving = 0.0001f;
        }

        private void Drive(Vector3 position)
        {
            float moved = (position - transform.localPosition).magnitude;
            transform.localPosition = position;
            foreach (Transform wheel in wheels) wheel.Rotate(moved / wheelRadius * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }

        private void Show(bool visible)
        {
            body.SetActive(visible);
            engine.SetActive(visible);
        }
    }
}
