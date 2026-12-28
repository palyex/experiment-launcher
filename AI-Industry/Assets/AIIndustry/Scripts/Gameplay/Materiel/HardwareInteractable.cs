using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Base des objets liés au matériel du joueur : armoire, livraisons, PC, prises, écrans.</summary>
    public abstract class HardwareInteractable : Interactable
    {
        protected SpaceContext Context { get; private set; }
        protected IReadOnlyPlayerHardware Hardware => Context?.Hardware;

        /// <summary>Vrai si un ami autorisé peut s'en servir.</summary>
        public virtual bool IsForFriends => true;

        public void Bind(SpaceContext context)
        {
            Context = context;
            Refresh();
        }

        /// <summary>Met l'objet à jour : appelé au départ, puis à chaque changement du matériel.</summary>
        public virtual void Refresh() { }
    }
}
