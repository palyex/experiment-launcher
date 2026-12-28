using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Studio photo caché sous la rue : il filme une pièce qui tourne, pour la fiche du PC.</summary>
    public sealed class PartStudio : MonoBehaviour
    {
        public const int Width = 880, Height = 440;
        private const float Tilt = 14f, FirstTurn = 28f, Margin = 1.1f;

        [SerializeField] private ProductModelLibrary library;
        [SerializeField] private Camera view;
        [SerializeField] private Transform turntable;
        [SerializeField] private CoolerScreen screen;
        [SerializeField] private float degreesPerSecond = 22f;

        private ProductModel _model;
        private RenderTexture _image;
        private float _pause;

        /// <summary>Pièce filmée, ou null.</summary>
        public string ProductId => _model != null && view.enabled ? _model.ProductId : null;

        /// <summary>Allume la caméra et renvoie son image.</summary>
        /// <param name="computer">PC où la pièce est montée : l'écran d'un watercooling montre les mêmes chiffres.</param>
        public RenderTexture Show(ProductDefinition product, IReadOnlyComputer computer, IReadOnlyPlayerProfile profile, IReadOnlyWorld world)
        {
            if (_image == null) view.targetTexture = _image = new RenderTexture(Width, Height, 24, RenderTextureFormat.Default) { name = "Apercu_Piece", antiAliasing = 4 };
            view.enabled = true;
            gameObject.SetActive(true);
            if (_model != null && _model.ProductId == product.Id) return _image;
            Clear();
            _model = library.Create(product, turntable);
            _model.transform.SetLocalPositionAndRotation(-_model.Bounds.center, Quaternion.identity);
            _model.SetClosed(true, false);
            _model.SetRunning(true);
            foreach (Collider item in _model.GetComponentsInChildren<Collider>(true)) item.enabled = false;
            if (product.HasScreen) Instantiate(screen, _model.transform, false).Bind(computer, profile, world, () => true);
            turntable.localRotation = Quaternion.Euler(0f, FirstTurn, 0f);
            // La pièce tourne sur elle-même : on cadre le cylindre qu'elle balaie, en gardant sa hauteur et sa largeur à l'écran.
            Vector3 size = _model.Bounds.size;
            float reach = new Vector2(size.x, size.z).magnitude / 2f, half = size.y / 2f + reach * Mathf.Sin(Tilt * Mathf.Deg2Rad), slope = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2f);
            float far = Mathf.Max(half / slope, reach / (slope * Width / Height)) * Margin + reach;
            view.transform.localPosition = Quaternion.Euler(Tilt, 0f, 0f) * new Vector3(0f, 0f, -far);
            view.transform.localRotation = Quaternion.Euler(Tilt, 0f, 0f);
            view.nearClipPlane = Mathf.Max(0.005f, (far - reach) * 0.4f);
            view.farClipPlane = far + 6f;
            return _image;
        }

        /// <summary>Tourne la pièce à la main ; elle repart toute seule un peu après.</summary>
        public void Turn(float degrees)
        {
            turntable.Rotate(0f, degrees, 0f);
            _pause = 2.5f;
        }

        public void Hide()
        {
            view.enabled = false;
            Clear();
            gameObject.SetActive(false);
        }

        private void Clear()
        {
            if (_model == null) return;
            _model.gameObject.SetActive(false);
            Destroy(_model.gameObject);
            _model = null;
        }

        private void Update()
        {
            _pause -= Time.unscaledDeltaTime;
            if (_pause <= 0f) turntable.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f);
        }

        private void OnDestroy()
        {
            if (_image == null) return;
            if (view != null) view.targetTexture = null;
            _image.Release();
            Destroy(_image);
        }
    }
}
