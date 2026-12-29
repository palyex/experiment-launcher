using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;

namespace AIIndustry.UI
{
    /// <summary>Images choisies en cours de partie : photos des produits et fonds d'écran. Les icônes sont dans Icones.uss.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Images de l'interface", fileName = "ImagesInterface")]
    public sealed class InterfaceArt : ScriptableObject
    {
        [Tooltip("Le nom de chaque image est l'identifiant du produit.")]
        [SerializeField] private Texture2D[] products = Array.Empty<Texture2D>();
        [SerializeField] private Texture2D[] wallpapers = Array.Empty<Texture2D>();

        [Tooltip("Une vue de chaque local, dans l'ordre où l'on déménage.")]
        [SerializeField] private Texture2D[] premises = Array.Empty<Texture2D>();

        [Tooltip("La carte de chaque région vue du ciel, dans l'ordre des régions.")]
        [SerializeField] private Texture2D[] maps = Array.Empty<Texture2D>();

        [Tooltip("Une photo de chaque région, dans l'ordre des régions.")]
        [SerializeField] private Texture2D[] landscapes = System.Array.Empty<Texture2D>();

        [Tooltip("Le nom de chaque image est l'identifiant du vêtement.")]
        [SerializeField] private Texture2D[] clothing = Array.Empty<Texture2D>();

        [SerializeField] private StyleLibrary styles;
        [SerializeField] private VehicleLibrary vehicles;
        [SerializeField] private AvatarLibrary clothes;

        public StyleLibrary Styles => styles;
        public VehicleLibrary Vehicles => vehicles;
        public AvatarLibrary Clothes => clothes;
        public Texture2D Clothing(string id) => Array.Find(clothing, image => image.name == id);
        public int WallpaperCount => wallpapers.Length;

        public Texture2D Product(string id) => Array.Find(products, image => image.name == id);
        public Texture2D Premises(Premises place) => premises[(int)place];
        public Texture2D Map(Region region) => maps[(int)region];
        /// <summary>Photo d'une région.</summary>
        public Texture2D Landscape(Region region) => landscapes[(int)region];
        public Texture2D Wallpaper(int index) => wallpapers[Mathf.Clamp(index, 0, wallpapers.Length - 1)];
    }
}
