using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Indique le bruit de pas d'un sol. À poser sur l'objet qui porte le Collider.</summary>
    public sealed class GroundSurface : MonoBehaviour
    {
        [SerializeField] private SoundId footstep = SoundId.PasDur;

        public SoundId Footstep => footstep;
    }
}
