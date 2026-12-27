using System;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Base de tout objet que le joueur peut viser et utiliser.
    /// L'objet (ou l'un de ses enfants) doit avoir un Collider pour être visé.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Nom affiché au joueur, par exemple « Lampe de bureau ».")]
        [SerializeField] private string displayName = "Objet";

        [Tooltip("Renderers éclaircis quand le joueur vise l'objet. Vide = tous ceux de l'objet.")]
        [SerializeField] private Renderer[] highlightRenderers = Array.Empty<Renderer>();

        public virtual string DisplayName => displayName;

        /// <summary>Verbe affiché à côté de la touche : « Allumer », « Ouvrir »...</summary>
        public abstract string ActionText { get; }

        public Renderer[] HighlightRenderers
        {
            get
            {
                if (highlightRenderers.Length == 0) highlightRenderers = GetComponentsInChildren<Renderer>();
                return highlightRenderers;
            }
        }

        /// <summary>À appeler quand le modèle 3D de l'objet est remplacé.</summary>
        protected void SetHighlightRenderers(Renderer[] renderers) => highlightRenderers = renderers;

        public abstract void Interact(IGameGateway gateway);
    }
}
