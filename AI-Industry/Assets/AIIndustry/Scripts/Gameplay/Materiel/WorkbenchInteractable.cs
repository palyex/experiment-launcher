using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Base de ce qu'on vise sur l'établi. Un objet dans les mains, viser n'importe où le monte :
    /// le joueur n'a pas à chercher l'emplacement exact.
    /// </summary>
    public abstract class WorkbenchInteractable : HardwareInteractable
    {
        protected IReadOnlyComputerBuild Computer => Hardware.Computer;

        public sealed override string ActionText => Carried != null ? "Monter" : EmptyHandsAction;
        public sealed override string DisplayName => Carried != null ? Carried.Product.Name : EmptyHandsName;

        public sealed override void Interact(IGameGateway gateway)
        {
            if (Carried != null) gateway.Send(new InstallCarriedCommand());
            else InteractEmptyHands(gateway);
        }

        protected abstract string EmptyHandsAction { get; }
        protected virtual string EmptyHandsName => base.DisplayName;
        protected abstract void InteractEmptyHands(IGameGateway gateway);
    }
}
