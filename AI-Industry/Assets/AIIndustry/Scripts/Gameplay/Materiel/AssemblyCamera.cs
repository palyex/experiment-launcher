using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Vue rapprochée du PC quand sa fiche est ouverte. Elle part des yeux du joueur et y revient :
    /// il ne perd jamais le fil de l'endroit où il est.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class AssemblyCamera : MonoBehaviour
    {
        private const float PunchSeconds = 0.22f, LeanShare = 0.3f, LeanZoom = 4f, MaxLean = 7f;

        [Tooltip("Position et direction de la vue rapprochée.")]
        [SerializeField] private Transform viewPoint;
        [SerializeField, Min(0.05f)] private float seconds = 0.55f;
        [SerializeField] private float fieldOfView = 42f;

        [Tooltip("Resserrement de la vue quand une pièce s'enclenche, en degrés.")]
        [SerializeField] private float punch = 2.6f;

        [Tooltip("Éclaire le PC tant que la vue est ouverte.")]
        [SerializeField] private Light lamp;

        private float _lampIntensity;
        private Camera _camera;
        private Camera _player;
        private bool _open;
        private float _progress;
        private float _punch;
        private float _punchForce;
        private Transform _focus;
        private Vector2 _lean;

        public bool IsOpen => _open;

        public void Open(Camera player)
        {
            _player = player;
            _open = true;
            gameObject.SetActive(true);
            _player.enabled = false;
            Place();
        }

        public void Close() => _open = false;

        /// <summary>Une pièce touche : la vue encaisse le coup avec elle.</summary>
        public void Punch(float strength)
        {
            _punch = 1f;
            _punchForce = strength;
        }

        /// <summary>Ce que l'on monte en ce moment, ou rien : la vue s'en rapproche un peu.</summary>
        public void Follow(Transform focus) => _focus = focus;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _lampIntensity = lamp.intensity;
            gameObject.SetActive(_player != null);
        }

        private void LateUpdate()
        {
            _progress = Mathf.MoveTowards(_progress, _open ? 1f : 0f, Time.deltaTime / seconds);
            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime / PunchSeconds);
            _lean = Vector2.Lerp(_lean, Aim(), 1f - Mathf.Exp(-6f * Time.deltaTime));
            Place();
            if (_open || _progress > 0f) return;
            gameObject.SetActive(false); // rend la vue au joueur
        }

        /// <summary>Le PC disparaît pendant qu'on le regarde : la vue revient tout de suite au joueur.</summary>
        private void OnDisable()
        {
            _open = false;
            _progress = 0f;
            if (_player != null) _player.enabled = true;
        }

        /// <summary>Angles vers la pièce suivie, dans le repère de la vue : une partie seulement, pour garder tout le PC à l'écran.</summary>
        private Vector2 Aim()
        {
            if (_focus == null) return Vector2.zero;
            Vector3 to = Quaternion.Inverse(viewPoint.rotation) * (_focus.position - viewPoint.position);
            return Vector2.ClampMagnitude(new Vector2(-Mathf.Atan2(to.y, to.z), Mathf.Atan2(to.x, to.z)) * (Mathf.Rad2Deg * LeanShare), MaxLean);
        }

        private void Place()
        {
            float t = _progress * _progress * (3f - 2f * _progress);
            Transform eyes = _player.transform;
            transform.SetPositionAndRotation(Vector3.Lerp(eyes.position, viewPoint.position, t), Quaternion.Slerp(eyes.rotation, viewPoint.rotation * Quaternion.Euler(_lean.x, _lean.y, 0f), t));
            lamp.intensity = _lampIntensity * t;
            _camera.fieldOfView = Mathf.Lerp(_player.fieldOfView, fieldOfView - LeanZoom * _lean.magnitude / MaxLean - punch * _punchForce * Mathf.Sin(_punch * Mathf.PI), t);
        }
    }
}
