using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Magasin de vêtements au bout de la rue. Le joueur s'y voit sur le podium, habillé comme il l'est ou comme il s'essaie ;
    /// une caméra le filme pour l'écran d'essayage.
    /// </summary>
    public sealed class ClothesShop : MonoBehaviour
    {
        public const int Width = 820, Height = 1020;

        [SerializeField] private AvatarView mannequin;
        [SerializeField] private Transform podium;
        [SerializeField] private Camera view;
        [Tooltip("Places de la caméra : en pied, visage, chaussures.")]
        [SerializeField] private Transform[] places = Array.Empty<Transform>();
        [Tooltip("Ce que montrent les miroirs.")]
        [SerializeField] private ReflectionProbe reflections;
        [Tooltip("Intérieur du magasin, dans la scène : il n'y pleut pas.")]
        [SerializeField] private Bounds inside;

        private IGameGateway _gateway;
        private IReadOnlyPlayerProfile _profile;
        private RenderTexture _image;
        private Transform _place;
        private float _turn;

        public AvatarView Mannequin => mannequin;
        public Bounds Inside => inside;

        public ClothesShop Define(Bounds bounds)
        {
            inside = bounds;
            return this;
        }

        public void Initialize(IGameGateway gateway, IReadOnlyPlayerProfile profile, ScreenChannel screens)
        {
            _gateway = gateway;
            _profile = profile;
            foreach (ScreenInteractable item in GetComponentsInChildren<ScreenInteractable>(true)) item.Initialize(screens);
            gateway.LookChanged += OnLookChanged;
            mannequin.Dress(profile.Avatar);
            reflections.RenderProbe();
        }

        /// <summary>Habille le mannequin pour essayer, sans rien acheter. Null : comme le joueur est vraiment.</summary>
        public void Try(Func<AvatarSlot, AvatarItem> current) => mannequin.Dress(current ?? _profile.Avatar.Current);

        /// <summary>Allume la caméra sur la partie du corps que l'on change, et renvoie son image.</summary>
        public RenderTexture Show(AvatarSlot slot)
        {
            if (_image == null) view.targetTexture = _image = new RenderTexture(Width, Height, 24, RenderTextureFormat.Default) { name = "Apercu_Tenue", antiAliasing = 4 };
            Transform place = places[slot == AvatarSlot.Shoes ? 2 : slot == AvatarSlot.Hat || slot == AvatarSlot.Glasses || slot == AvatarSlot.Hair || slot == AvatarSlot.Face ? 1 : 0];
            if (!view.enabled) view.transform.SetPositionAndRotation(place.position, place.rotation);
            _place = place;
            _turn = slot == AvatarSlot.Back ? 150f : slot == AvatarSlot.Shoes ? 34f : 18f;
            view.enabled = true;
            return _image;
        }

        public void Turn(float degrees) => _turn += degrees;

        public void Hide()
        {
            view.enabled = false;
            _turn = 0f;
        }

        private void OnLookChanged(LookChanged change)
        {
            if (change.Owner == _gateway.LocalPlayer && change.Part == LookPart.Avatar) mannequin.Dress(_profile.Avatar);
        }

        private void Update()
        {
            float blend = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            podium.localRotation = Quaternion.Slerp(podium.localRotation, Quaternion.Euler(0f, _turn, 0f), blend);
            if (!view.enabled) return;
            view.transform.SetPositionAndRotation(Vector3.Lerp(view.transform.position, _place.position, blend), Quaternion.Slerp(view.transform.rotation, _place.rotation, blend));
        }

        private void OnDestroy()
        {
            if (_gateway != null) _gateway.LookChanged -= OnLookChanged;
            if (_image == null) return;
            if (view != null) view.targetTexture = null;
            _image.Release();
            Destroy(_image);
        }
    }
}
