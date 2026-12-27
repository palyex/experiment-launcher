using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>L'armoire : on y range le contenu des cartons portés ; les mains vides, on l'ouvre pour voir ses pièces.</summary>
    public sealed class StorageView : HardwareInteractable
    {
        public override string ActionText => Hardware.CarriedCount > 0 ? "Déballer" : "Ouvrir";
        public override string DisplayName => Hardware.CarriedCount > 0 ? "les colis dans l'armoire" : "l'armoire";

        public override void Interact(IGameGateway gateway)
        {
            if (Hardware.CarriedCount > 0) gateway.Send(new UnpackCarriedCommand());
            // Pleine, elle s'ouvre quand même : on peut revendre une pièce pour faire de la place.
            if (Hardware.CarriedCount == 0 || Hardware.IsStorageFull()) Context.Screens.Open(GameScreen.Storage);
        }
    }
}
