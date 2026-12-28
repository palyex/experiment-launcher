using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Modèle de chaque animal.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Animaux")]
    public sealed class PetLibrary : ScriptableObject
    {
        [SerializeField] private PetView[] pets = Array.Empty<PetView>();

        public PetView Find(string id) => Array.Find(pets, pet => pet.PetId == id);
    }
}
