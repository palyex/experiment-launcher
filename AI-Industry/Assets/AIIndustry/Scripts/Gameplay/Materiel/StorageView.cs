using System.Linq;
using AIIndustry.Core;

namespace AIIndustry.Gameplay
{
    /// <summary>L'armoire : on y range l'objet tenu ; les mains vides, on l'ouvre pour voir son contenu.</summary>
    public sealed class StorageView : HardwareInteractable
    {
        // Pleine, elle s'ouvre même les mains prises : on peut alors renvoyer un objet pour faire de la place.
        private bool CanStore => Carried != null && Hardware.Items.Count(item => item.Place == ItemPlace.Stored) < PlayerHardware.StorageSlots;

        public override string ActionText => CanStore ? "Ranger" : "Ouvrir";
        public override string DisplayName => CanStore ? $"{Carried.Product.Name} dans l'armoire" : base.DisplayName;

        public override void Interact(IGameGateway gateway)
        {
            if (CanStore) gateway.Send(new StoreCarriedCommand());
            else Context.Screens.Open(GameScreen.Storage);
        }
    }
}
