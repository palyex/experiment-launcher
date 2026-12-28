using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Modèle ou couleur de chaque élément d'AvatarCatalog. Rempli par le menu « AI Industry ».</summary>
    [CreateAssetMenu(menuName = "AI Industry/Vêtements", fileName = "Vetements")]
    public sealed class AvatarLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            [Tooltip("Vêtement à porter, ou vide pour une simple couleur.")]
            public ProductModel model;
            [Tooltip("Matière qui remplace celle du corps, du haut ou du pantalon.")]
            public Material material;
        }

        [Tooltip("Matières des modèles, remplacées par celles que le joueur choisit.")]
        [SerializeField] private Material skin;
        [SerializeField] private Material top;
        [SerializeField] private Material bottom;
        [SerializeField] private Material hair;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Material Skin => skin;
        public Material Top => top;
        public Material Bottom => bottom;
        public Material Hair => hair;

        public Entry Find(string id) => Array.Find(entries, entry => entry.id == id);

        public void Define(Entry[] value) => entries = value;
    }
}
