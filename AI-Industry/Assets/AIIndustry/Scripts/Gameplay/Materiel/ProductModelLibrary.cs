using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Associe chaque produit du catalogue à son modèle 3D.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Modèles des produits", fileName = "ModelesProduits")]
    public sealed class ProductModelLibrary : ScriptableObject
    {
        [SerializeField] private ProductModel[] models = Array.Empty<ProductModel>();

        [Tooltip("Photos collées sur les cartons. Le nom de chaque image est l'identifiant du produit.")]
        [SerializeField] private Texture2D[] photos = Array.Empty<Texture2D>();

        public Texture2D Photo(ProductDefinition product) => Array.Find(photos, image => image != null && image.name == product.Id);

        public ProductModel Create(ProductDefinition product, Transform parent)
        {
            ProductModel prefab = Array.Find(models, model => model != null && model.ProductId == product.Id);
            if (prefab != null) return Instantiate(prefab, parent, false);
            Debug.LogError($"Aucun modèle 3D pour « {product.Id} ».", this);
            return null;
        }
    }
}
