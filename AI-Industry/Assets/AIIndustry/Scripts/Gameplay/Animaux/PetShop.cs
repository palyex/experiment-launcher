using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>L'animalerie : des animaux dans leurs enclos, et un socle où celui que l'on regarde se présente.</summary>
    public sealed class PetShop : MonoBehaviour
    {
        [SerializeField] private PetLibrary library;
        [Tooltip("Animaux des enclos. Ils vivent leur vie.")]
        [SerializeField] private PetView[] residents = Array.Empty<PetView>();
        [SerializeField] private Transform podium;
        [SerializeField] private Camera view;
        [SerializeField] private ReflectionProbe reflections;
        [SerializeField] private Bounds inside;

        private RenderTexture _image;
        private PetView _shown;
        private Transform _player;
        private float _turn;

        public Bounds Inside => inside;

        public PetShop Define(Bounds bounds)
        {
            inside = bounds;
            return this;
        }

        public void Initialize(Transform player, ScreenChannel screens)
        {
            _player = player;
            reflections.RenderProbe();
            foreach (ScreenInteractable item in GetComponentsInChildren<ScreenInteractable>(true)) item.Initialize(screens);
        }

        /// <summary>Présente un animal sur le socle et renvoie son image.</summary>
        public RenderTexture Show(string petId)
        {
            if (_image == null) view.targetTexture = _image = new RenderTexture(ClothesShop.Width, ClothesShop.Height, 24, RenderTextureFormat.Default) { name = "Apercu_Animal", antiAliasing = 4 };
            view.enabled = true;
            if (_shown != null && _shown.PetId == petId) return _image;
            Clear();
            _shown = Instantiate(library.Find(petId), podium);
            _shown.Settle();
            _shown.Cheer();
            _turn = 24f;
            return _image;
        }

        public void Turn(float degrees) => _turn += degrees;

        /// <summary>Il vient d'être adopté : il saute de joie.</summary>
        public void Cheer()
        {
            if (_shown != null) _shown.Cheer();
        }

        public void Hide()
        {
            view.enabled = false;
            Clear();
        }

        private void Clear()
        {
            if (_shown == null) return;
            _shown.gameObject.SetActive(false); // Destroy n'agit qu'à la fin de l'image
            Destroy(_shown.gameObject);
            _shown = null;
        }

        private void Update()
        {
            if (_player == null || Time.deltaTime <= 0f) return;
            podium.localRotation = Quaternion.Slerp(podium.localRotation, Quaternion.Euler(0f, _turn, 0f), 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
            if (_shown != null) _shown.Animate(0f, Time.deltaTime);
            if ((_player.position - transform.position).sqrMagnitude > 45f * 45f) return; // trop loin pour les voir
            foreach (PetView pet in residents) pet.Animate(0f, Time.deltaTime);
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
