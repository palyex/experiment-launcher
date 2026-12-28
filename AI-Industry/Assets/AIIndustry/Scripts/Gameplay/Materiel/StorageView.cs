using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>L'armoire : on y range la pièce tenue en main ; les mains vides, on l'ouvre pour prendre une pièce.</summary>
    public sealed class StorageView : HardwareInteractable
    {
        private bool IsStoring => Hardware.Hands == HandsContent.Part;

        public override bool IsAvailable => IsStoring || !Context.IsGuest && Hardware.Hands == HandsContent.Empty; // un ami range, mais ne fouille pas
        public override string ActionText => IsStoring ? "Ranger" : "Ouvrir";
        public override string DisplayName => IsStoring ? HardwareTexts.WithArticle(Hardware.Held.Product.Category) : "l'armoire";

        public override void Interact(IGameGateway gateway)
        {
            if (IsStoring) gateway.Send(new StoreHeldCommand());
            else Context.Screens.Open(GameScreen.Storage);
        }
    }
}
