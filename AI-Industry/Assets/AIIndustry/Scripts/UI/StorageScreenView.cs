using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Contenu de l'armoire : toutes les pièces rangées, à reprendre en main ou à renvoyer à la boutique.</summary>
    internal sealed class StorageScreenView
    {
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly VisualElement _panel;
        private readonly MenuBackdrop _backdrop;
        private readonly VisualElement _items;
        private readonly Label _count;
        private readonly System.Action _close;

        public StorageScreenView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, System.Action close)
        {
            _gateway = game.Gateway;
            _profile = profile;
            _art = art;
            _close = close;
            _panel = root.Q("rangement");
            VisualElement window = _panel.Box("feuille");
            VisualElement header = window.Box("feuille__entete");
            header.Text("Armoire", "feuille__titre");
            _count = header.Text("", "feuille__info").Named("rangement-nombre");
            header.IconButton("x", null, "feuille__fermer", close).Named("rangement-fermer");
            _items = window.Scroll("feuille__corps").contentContainer.With("grille");
            _backdrop = new MenuBackdrop(_panel);
            _gateway.HardwareChanged += OnHardwareChanged;
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _backdrop.SetOpen(false);
            _gateway.HardwareChanged -= OnHardwareChanged;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            _backdrop.SetOpen(open);
            _panel.EnableInClassList("voile--visible", open);
            if (open) ShowItems();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (!IsOpen || change.Owner != _gateway.LocalPlayer) return;
            if (change.Change == HardwareChange.Taken) _close(); // la pièce est dans la main
            else ShowItems();
        }

        private void ShowItems()
        {
            IReadOnlyHardwareItem[] stored = _profile.Hardware.Items.Where(item => item.Place == ItemPlace.Stored)
                .OrderBy(item => item.Product.Category).ThenBy(item => item.Product.Price).ToArray();
            _count.text = $"{stored.Length} sur {PlayerHardware.StorageSlots}";
            _items.Clear();
            if (stored.Length == 0) _items.Text("L'armoire est vide. Tenez une pièce et visez l'armoire pour l'y ranger.", "vide");
            foreach (IReadOnlyHardwareItem item in stored)
            {
                VisualElement card = _items.Box("piece");
                card.Photo(_art, item.Product, "piece__photo");
                card.Text(item.Product.Name, "piece__nom");
                card.Text(HardwareTexts.Name(item.Product.Category, item.Product.IsServer), "piece__detail");
                int id = item.Id;
                card.IconButton("hand", "Prendre", "bouton bouton--principal piece__action", () => _gateway.Send(new TakeItemCommand(id))).Named($"prendre-{id}");
                card.Button($"Renvoyer, +{_profile.Progress.Local(item.Product.Price)}", "bouton bouton--sombre piece__action", () => _gateway.Send(new ReturnProductCommand(id))).Named($"renvoyer-{id}");
            }
        }
    }
}
