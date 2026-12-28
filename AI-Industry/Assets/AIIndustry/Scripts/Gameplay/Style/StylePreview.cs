using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Seconde caméra du local : elle filme ce que le joueur personnalise, pour l'application du bureau.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StylePreview : MonoBehaviour
    {
        public const int Width = 1120, Height = 560;

        [Tooltip("Une place de caméra par élément personnalisable, dans l'ordre de StyleTarget.")]
        [SerializeField] private Transform[] places = Array.Empty<Transform>();

        private Camera _camera;
        private RenderTexture _image;

        /// <summary>D'où filmer cet élément.</summary>
        public Transform Place(StyleTarget target) => places[(int)target];

        /// <summary>Allume la caméra et renvoie son image.</summary>
        public RenderTexture Show(StyleTarget target) => Show(Place(target).position, Place(target).rotation);

        /// <summary>Filme depuis n'importe quel endroit du local.</summary>
        public RenderTexture Show(Vector3 position, Quaternion rotation)
        {
            if (_image == null)
            {
                _camera = GetComponent<Camera>();
                _camera.targetTexture = _image = new RenderTexture(Width, Height, 24, RenderTextureFormat.Default) { name = "Apercu_Style", antiAliasing = 4 };
            }
            transform.SetPositionAndRotation(position, rotation);
            _camera.enabled = true;
            return _image;
        }

        /// <summary>Éteint la caméra : elle ne coûte rien quand personne ne regarde.</summary>
        public void Hide()
        {
            if (_camera != null) _camera.enabled = false;
        }

        private void OnDestroy()
        {
            if (_image == null) return;
            _camera.targetTexture = null;
            _image.Release();
            Destroy(_image);
        }
    }
}
