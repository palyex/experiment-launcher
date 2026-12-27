using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Apparence de chaque style du catalogue.</summary>
    public sealed class StyleLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Look
        {
            [Tooltip("Identifiant du style dans le catalogue.")]
            public string id;
            [Tooltip("Une guirlande peut en avoir plusieurs, posés à tour de rôle.")]
            public Material[] materials;
            [Tooltip("Même aspect pour les murs faits dans Blender, dont la texture n'a pas la même échelle.")]
            public Material modelMaterial;
            [Tooltip("Échantillon montré par l'application, et couleur d'une lumière.")]
            public Color color;
            public Texture2D texture;
        }

        [SerializeField] private Look[] looks = Array.Empty<Look>();
        [Tooltip("Lumière éteinte.")]
        [SerializeField] private Material lightOff;

        public Material LightOff => lightOff;
        public Look Find(string id) => Array.Find(looks, look => look.id == id);

        public void Define(Look[] all, Material off)
        {
            looks = all;
            lightOff = off;
        }
    }
}
