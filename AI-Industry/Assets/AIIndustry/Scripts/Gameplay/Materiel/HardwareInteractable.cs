using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>Base des objets liés au matériel du joueur : armoire, livraisons, établi, écran de l'ordinateur.</summary>
    public abstract class HardwareInteractable : Interactable
    {
        protected SpaceContext Context { get; private set; }
        protected IReadOnlyPlayerHardware Hardware => Context?.Profile.Hardware;
        protected IReadOnlyHardwareItem Carried => Hardware?.Carried;

        public void Bind(SpaceContext context)
        {
            Context = context;
            Refresh();
        }

        /// <summary>Met l'objet à jour : appelé au départ, puis à chaque changement du matériel.</summary>
        public virtual void Refresh() { }
    }
}
