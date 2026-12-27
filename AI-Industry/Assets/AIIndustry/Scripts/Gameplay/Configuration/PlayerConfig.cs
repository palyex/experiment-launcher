using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Réglages du personnage : vitesses, saut, regard et portée des interactions.</summary>
    [CreateAssetMenu(menuName = "AI Industry/Réglages du joueur", fileName = "ReglagesJoueur")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Déplacement (mètres et secondes)")]
        [SerializeField, Min(0f)] private float walkSpeed = 2.4f;
        [SerializeField, Min(0f)] private float sprintSpeed = 4.2f;
        [SerializeField, Min(0.1f)] private float groundAcceleration = 22f;
        [SerializeField, Min(0.1f)] private float airAcceleration = 6f;
        [SerializeField, Min(0f)] private float jumpHeight = 0.55f;
        [SerializeField, Min(0.1f)] private float gravity = 16f;

        [Header("Regard")]
        [Tooltip("Degrés de rotation par pixel de souris, avant la sensibilité choisie par le joueur.")]
        [SerializeField, Min(0.001f)] private float degreesPerPixel = 0.09f;
        [SerializeField, Range(45f, 90f)] private float maxPitch = 86f;

        [Header("Interaction")]
        [Tooltip("Distance maximale entre les yeux et l'objet, en mètres.")]
        [SerializeField, Min(0.1f)] private float interactionDistance = 2.2f;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float GroundAcceleration => groundAcceleration;
        public float AirAcceleration => airAcceleration;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float DegreesPerPixel => degreesPerPixel;
        public float MaxPitch => maxPitch;
        public float InteractionDistance => interactionDistance;
    }
}
