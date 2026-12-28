using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Studio photo caché sous la rue : il filme un véhicule sur un plateau tournant pour l'application « Véhicules ».</summary>
    public sealed class VehicleStudio : MonoBehaviour
    {
        public const int Width = 1240, Height = 620;

        [SerializeField] private VehicleLibrary library;
        [SerializeField] private Camera view;
        [SerializeField] private Transform turntable;
        [SerializeField] private float degreesPerSecond = 9f;

        private VehicleView _vehicle;
        private RenderTexture _image;
        private float _pause;

        /// <summary>Allume la caméra et renvoie son image.</summary>
        public RenderTexture Show(VehicleDefinition definition, Func<VehicleSlot, VehicleOption> current)
        {
            if (_image == null) view.targetTexture = _image = new RenderTexture(Width, Height, 24, RenderTextureFormat.Default) { name = "Apercu_Vehicule", antiAliasing = 4 };
            if (_vehicle == null || _vehicle.VehicleId != definition.Id)
            {
                if (_vehicle != null)
                {
                    _vehicle.gameObject.SetActive(false);
                    Destroy(_vehicle.gameObject);
                }
                _vehicle = Instantiate(library.Vehicle(definition.Id), turntable);
                _vehicle.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _vehicle.enabled = false; // rien ne roule ici
                _vehicle.Box.enabled = false;
                Vector3 size = _vehicle.Box.size;
                float far = Mathf.Max(size.z * 1.5f, size.y * 3.1f) + 2f, aside = far * 0.13f; // le véhicule se tient à droite, la fiche à gauche
                view.transform.localPosition = new Vector3(-aside, size.y * 0.55f + 0.85f, -far);
                view.transform.LookAt(transform.TransformPoint(new Vector3(-aside, size.y * 0.58f, 0f)));
            }
            _vehicle.Dress(library, current);
            view.enabled = true;
            return _image;
        }

        /// <summary>Tourne le plateau à la main ; il repart tout seul un peu après.</summary>
        public void Turn(float degrees)
        {
            turntable.Rotate(0f, degrees, 0f);
            _pause = 2.5f;
        }

        public void Hide() => view.enabled = false;

        private void Update()
        {
            if (!view.enabled) return;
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
