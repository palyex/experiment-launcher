using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    public enum CartonState
    {
        Closed = 0,
        Open,
        /// <summary>Vidé et plié, prêt à jeter.</summary>
        Flat
    }

    /// <summary>Un carton de livraison : sa taille dépend de ce qu'il contient, et la photo du produit est imprimée dessus.</summary>
    public sealed class CartonView : MonoBehaviour
    {
        private const float PhotoRatio = 600f / 468f, FlatHeight = 0.016f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        [SerializeField] private ProductModelLibrary models;
        [Tooltip("Formes d'un mètre de côté, mises à la bonne taille : fermé, ouvert, plié.")]
        [SerializeField] private Transform[] shapes = System.Array.Empty<Transform>();
        [SerializeField] private Renderer photo;

        private MaterialPropertyBlock _print;

        /// <summary>Taille d'un carton : largeur, hauteur, profondeur.</summary>
        /// <param name="isLarge">Vrai pour une pièce de serveur.</param>
        public static Vector3 SizeOf(ComponentCategory content, bool isLarge, CartonState state = CartonState.Closed)
        {
            Vector3 size = isLarge ? LargeSizeOf(content) : SizeOf(content);
            return state == CartonState.Flat ? new Vector3(size.x, FlatHeight, Mathf.Min(0.42f, size.z + size.y * 0.5f)) : size;
        }

        /// <param name="product">Produit à montrer en photo, ou null pour un carton vide.</param>
        public Vector3 Show(ComponentCategory content, bool isLarge, CartonState state, ProductDefinition product)
        {
            Vector3 size = SizeOf(content, isLarge, state);
            for (int i = 0; i < shapes.Length; i++)
            {
                shapes[i].gameObject.SetActive(i == (int)state);
                shapes[i].localScale = size;
            }
            photo.gameObject.SetActive(product != null);
            if (product == null) return size;
            Texture2D image = models.Photo(product);
            if (image != null)
            {
                _print ??= new MaterialPropertyBlock();
                _print.SetTexture(BaseMap, image);
                photo.SetPropertyBlock(_print);
            }
            float height = Mathf.Min(size.y * 0.78f, size.x * 0.82f / PhotoRatio);
            photo.transform.localScale = new Vector3(height * PhotoRatio, height, 1f);
            photo.transform.localPosition = new Vector3(0f, size.y * 0.47f, -size.z / 2f - 0.0015f);
            return size;
        }

        private static Vector3 LargeSizeOf(ComponentCategory content)
        {
            switch (content)
            {
                case ComponentCategory.PowerSupply: return new Vector3(0.54f, 0.34f, 0.5f);
                case ComponentCategory.Motherboard: return new Vector3(0.54f, 1.1f, 0.2f); // debout, comme un grand écran
                case ComponentCategory.GraphicsCard: return new Vector3(0.54f, 0.6f, 0.5f);
                case ComponentCategory.Storage: return new Vector3(0.54f, 0.2f, 0.34f);
                case ComponentCategory.Cooler: return new Vector3(0.36f, 0.22f, 0.28f);
                case ComponentCategory.Memory: return new Vector3(0.3f, 0.12f, 0.26f);
                default: return new Vector3(0.28f, 0.14f, 0.22f);
            }
        }

        private static Vector3 SizeOf(ComponentCategory content)
        {
            switch (content)
            {
                case ComponentCategory.Case: return new Vector3(0.52f, 0.5f, 0.32f);
                case ComponentCategory.Motherboard: return new Vector3(0.32f, 0.09f, 0.34f);
                case ComponentCategory.PowerSupply: return new Vector3(0.26f, 0.14f, 0.22f);
                case ComponentCategory.GraphicsCard: return new Vector3(0.4f, 0.12f, 0.24f);
                case ComponentCategory.Cooler: return new Vector3(0.2f, 0.18f, 0.18f);
                case ComponentCategory.Processor: return new Vector3(0.14f, 0.12f, 0.12f);
                case ComponentCategory.Memory: return new Vector3(0.2f, 0.07f, 0.13f);
                case ComponentCategory.PowerStrip: return new Vector3(0.56f, 0.09f, 0.14f);
                case ComponentCategory.Storage: return new Vector3(0.15f, 0.07f, 0.12f);
                case ComponentCategory.Charm: return new Vector3(0.13f, 0.1f, 0.09f);
                default: return new Vector3(0.22f, 0.1f, 0.18f);
            }
        }
    }
}
