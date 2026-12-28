using System;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Prefab de chaque véhicule, et couleur de chaque peinture, jante et néon de VehicleCatalog.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Véhicules", fileName = "Vehicules")]
    public sealed class VehicleLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            public Color color = Color.white;
            [Range(0f, 1f)] public float metallic;
            [Range(0f, 1f)] public float smoothness = 0.8f;
        }

        [SerializeField] private VehicleView[] vehicles = Array.Empty<VehicleView>();
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public VehicleView Vehicle(string id) => Array.Find(vehicles, vehicle => vehicle.VehicleId == id);
        public Entry Find(string id) => Array.Find(entries, entry => entry.id == id);

        public void Define(Entry[] value) => entries = value;
    }
}
