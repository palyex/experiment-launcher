using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Modèle 3D d'un produit. Son origine est son point de fixation : le même prefab sert
    /// dans les mains du joueur et dans la machine.
    /// </summary>
    public sealed class ProductModel : MonoBehaviour
    {
        [Tooltip("Identifiant du produit dans le catalogue.")]
        [SerializeField] private string productId = "";
        [Tooltip("Boîtier uniquement : emplacement du bouton de démarrage.")]
        [SerializeField] private Transform powerButtonPoint;

        public string ProductId => productId;
        public Transform PowerButtonPoint => powerButtonPoint;
    }
}
