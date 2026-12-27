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

        public ProductModel Create(ProductDefinition product, Transform parent)
        {
            ProductModel prefab = Array.Find(models, model => model != null && model.ProductId == product.Id);
            if (prefab != null) return Instantiate(prefab, parent, false);
            Debug.LogError($"Aucun modèle 3D pour « {product.Id} ».", this);
            return null;
        }
    }
}
