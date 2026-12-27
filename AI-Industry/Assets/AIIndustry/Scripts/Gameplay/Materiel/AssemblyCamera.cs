using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Vue de dessus de l'établi pendant le montage. Elle part des yeux du joueur et y revient :
    /// il ne perd jamais le fil de l'endroit où il est.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class AssemblyCamera : MonoBehaviour
    {
        [Tooltip("Position et direction de la vue de montage.")]
        [SerializeField] private Transform viewPoint;
        [SerializeField, Min(0.05f)] private float seconds = 0.55f;
        [SerializeField] private float fieldOfView = 42f;

        [Tooltip("Éclaire l'établi pendant le montage.")]
        [SerializeField] private Light lamp;

        private float _lampIntensity;
        private Camera _camera;
        private Camera _player;
        private bool _open;
        private float _progress;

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

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _lampIntensity = lamp.intensity;
            gameObject.SetActive(_player != null);
        }

        private void LateUpdate()
        {
            _progress = Mathf.MoveTowards(_progress, _open ? 1f : 0f, Time.deltaTime / seconds);
            Place();
            if (_open || _progress > 0f) return;
            _player.enabled = true;
            gameObject.SetActive(false);
        }

        private void Place()
        {
            float t = _progress * _progress * (3f - 2f * _progress);
            Transform eyes = _player.transform;
            transform.SetPositionAndRotation(Vector3.Lerp(eyes.position, viewPoint.position, t), Quaternion.Slerp(eyes.rotation, viewPoint.rotation, t));
            lamp.intensity = _lampIntensity * t;
            _camera.fieldOfView = Mathf.Lerp(_player.fieldOfView, fieldOfView, t);
        }
    }
}
