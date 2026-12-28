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

        /// <summary>Faux si l'objet ne sert à rien en ce moment, par exemple une armoire quand on porte des cartons.</summary>
        public virtual bool IsAvailable => true;

        /// <summary>Verbe de la seconde touche, ou null s'il n'y a pas de seconde action.</summary>
        public virtual string SecondaryText => null;

        /// <summary>Verbe de la troisième touche, « Déplacer » par exemple, ou null.</summary>
        public virtual string TertiaryText => null;

        /// <summary>Ce qui est vraiment visé, quand un objet en contient d'autres. Null : rien d'utilisable à cet endroit.</summary>
        public virtual Interactable Resolve(Ray ray, Vector3 hit) => this;

        public abstract void Interact(IGameGateway gateway);

        public virtual void InteractSecondary(IGameGateway gateway) { }

        public virtual void InteractTertiary(IGameGateway gateway) { }
    }
}
