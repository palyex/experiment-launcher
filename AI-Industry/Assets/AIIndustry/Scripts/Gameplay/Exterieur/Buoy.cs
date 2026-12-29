using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Ce qui flotte sans bouger de place : les balises montent et penchent avec les vagues.</summary>
    public sealed class Buoy : MonoBehaviour
    {
        private Quaternion _straight;

        private void Awake() => _straight = transform.rotation;

        private void Update()
        {
            Vector3 place = transform.position;
            place.y = SeaView.HeightAt(place);
            float east = SeaView.HeightAt(place + Vector3.right) - place.y, north = SeaView.HeightAt(place + Vector3.forward) - place.y;
            transform.SetPositionAndRotation(place, Quaternion.FromToRotation(Vector3.up, new Vector3(-east * 2.5f, 1f, -north * 2.5f)) * _straight);
        }
    }
}
