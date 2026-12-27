using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Montre l'objet tenu devant le personnage.</summary>
    public sealed class HeldItemView : MonoBehaviour
    {
        [SerializeField] private ProductModelLibrary models;
        [Tooltip("Point, enfant de la caméra, au centre duquel l'objet apparaît.")]
        [SerializeField] private Transform hand;
        [Tooltip("Taille maximale à l'écran : les gros objets sont réduits pour ne pas cacher la vue.")]
        [SerializeField, Min(0.05f)] private float maxSize = 0.24f;

        private IGameGateway _gateway;
        private PlayerId _player;
        private IReadOnlyHardwareItem _shown;
        private ProductModel _model;

        public void Initialize(PlayerId player, IGameGateway gateway)
        {
            _player = player;
            _gateway = gateway;
            _gateway.HardwareChanged += OnHardwareChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.HardwareChanged -= OnHardwareChanged;
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner == _player) Refresh();
        }

        private void Refresh()
        {
            if (!_gateway.TryGetProfile(_player, out IReadOnlyPlayerProfile profile) || profile.Hardware.Carried == _shown) return;
            _shown = profile.Hardware.Carried;
            if (_model != null) Destroy(_model.gameObject);
            _model = _shown != null ? models.Create(_shown.Product, hand) : null;
            if (_model != null) FitInHand();
        }

        private void FitInHand()
        {
            foreach (Collider item in _model.GetComponentsInChildren<Collider>()) item.enabled = false;
            var bounds = new Bounds();
            bool first = true;
            foreach (MeshFilter part in _model.GetComponentsInChildren<MeshFilter>())
            {
                part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Matrix4x4 toModel = _model.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Bounds local = part.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
                    Vector3 point = toModel.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, sign));
                    if (first) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    first = false;
                }
            }
            float scale = Mathf.Min(1f, maxSize / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
            _model.transform.localScale = Vector3.one * scale;
            _model.transform.localPosition = -bounds.center * scale;
        }
    }
}
