using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Rapproche un peu la vue quand le joueur vise son PC en plein montage : on voit les pièces et les vis se mettre en place.</summary>
    public sealed class FocusZoom : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerInteractor interactor;
        [Tooltip("Mains du joueur : reculées pendant le zoom, pour que la pièce tenue reste à la même place à l'écran.")]
        [SerializeField] private Transform hands;
        [Tooltip("Champ de vision pendant le montage, en degrés.")]
        [SerializeField] private float closeFieldOfView = 38f;
        [SerializeField] private float smoothTime = 0.18f;

        private LocalPreferences _preferences;
        private float _designed;
        private float _speed;
        private float _handsDistance;

        private void Awake()
        {
            _designed = viewCamera.fieldOfView;
            _handsDistance = hands.localPosition.z;
        }

        public void Initialize(LocalPreferences preferences) => _preferences = preferences;

        private void LateUpdate()
        {
            if (_preferences == null) return;
            bool isBuilding = interactor.Target is MachineView machine && (!machine.IsClosed || machine.IsMoving);
            viewCamera.fieldOfView = Mathf.SmoothDamp(viewCamera.fieldOfView, isBuilding ? closeFieldOfView : _preferences.FieldOfView, ref _speed, smoothTime);
            Vector3 place = hands.localPosition;
            place.z = _handsDistance * HalfTan(_designed) / HalfTan(viewCamera.fieldOfView);
            hands.localPosition = place;
        }

        private static float HalfTan(float degrees) => Mathf.Tan(degrees * 0.5f * Mathf.Deg2Rad);
    }
}
