using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Mezzanine d'un local, posée à l'origine de son intérieur. Elle dit à la partie où l'on peut poser quelque chose à l'étage.</summary>
    public sealed class UpperFloorView : MonoBehaviour
    {
        [Tooltip("Hauteur de son sol.")]
        [SerializeField] private float height = 3.3f;
        [Tooltip("Z du bord : le plancher va de là au mur du fond.")]
        [SerializeField] private float edge = -1f;
        [Tooltip("L'escalier est à l'ouest de ce X.")]
        [SerializeField] private float stairsX = -4.5f;
        [Tooltip("Z de sa première marche.")]
        [SerializeField] private float stairsStart = -3.2f;
        [Tooltip("Z de sa dernière marche, en haut.")]
        [SerializeField] private float stairsEnd = 1.2f;

        [Tooltip("À l'est de ce X, le plancher va jusqu'à la façade : la chambre. Très grand s'il n'y en a pas.")]
        [SerializeField] private float roomX = 1000f;

        public UpperFloor CreateDefinition() => new UpperFloor(height, edge, stairsX, stairsStart, stairsEnd, roomX);
    }
}
