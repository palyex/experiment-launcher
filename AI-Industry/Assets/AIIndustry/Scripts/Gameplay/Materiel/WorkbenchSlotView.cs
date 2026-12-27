using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Point de montage d'une catégorie de pièce : affiche la pièce montée et permet de la retirer.</summary>
    public sealed class WorkbenchSlotView : WorkbenchInteractable
    {
        [SerializeField] private ProductModelLibrary models;
        [SerializeField] private ComponentCategory category;

        private IReadOnlyHardwareItem _shown;

        public ComponentCategory Category => category;
        public ProductModel Model { get; private set; }

        protected override string EmptyHandsAction => "Retirer";
        protected override string EmptyHandsName => _shown != null ? _shown.Product.Name : base.EmptyHandsName;

        public override void Refresh()
        {
            IReadOnlyHardwareItem item = Computer.Installed(category);
            if (item == _shown) return;
            _shown = item;
            if (Model != null) Destroy(Model.gameObject);
            Model = item != null ? models.Create(item.Product, transform) : null;
            SetHighlightRenderers(Model != null ? Model.GetComponentsInChildren<Renderer>() : System.Array.Empty<Renderer>());
        }

        protected override void InteractEmptyHands(IGameGateway gateway) => gateway.Send(new RemoveComponentCommand(category));
    }
}
