using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Réglages généraux d'une partie, modifiables dans l'Inspector sans toucher au code.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Réglages de partie", fileName = "ReglagesPartie")]
    public sealed class GameConfig : ScriptableObject
    {
        [Tooltip("Capital de départ de chaque joueur, en euros.")]
        [SerializeField, Min(0)] private int startingMoneyEuros = 500;

        public Money StartingMoney => Money.FromEuros(startingMoneyEuros);
    }
}
