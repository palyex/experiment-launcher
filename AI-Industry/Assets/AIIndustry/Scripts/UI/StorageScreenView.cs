using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Contenu de l'armoire : prendre un objet en main, ou le renvoyer à la boutique.</summary>
    internal sealed class StorageScreenView
    {
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly System.Action _close;
        private readonly VisualElement _panel;
        private readonly ScrollView _items;
        private readonly Label _count;

        public StorageScreenView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, System.Action close)
        {
            _gateway = game.Gateway;
            _profile = profile;
            _close = close;
            _panel = root.Q("rangement");
            _items = root.Q<ScrollView>("rangement-objets");
            _count = root.Q<Label>("rangement-nombre");
            root.Q<Button>("rangement-fermer").clicked += close;
            _gateway.HardwareChanged += OnHardwareChanged;
        }

        public bool IsOpen { get; private set; }

        public void Dispose() => _gateway.HardwareChanged -= OnHardwareChanged;

        public void SetOpen(bool open)
        {
            IsOpen = open;
            _panel.EnableInClassList("fenetre--visible", open);
            if (open) ShowItems();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (!IsOpen || change.Owner != _gateway.LocalPlayer) return;
            if (change.Change == HardwareChange.Taken) _close();
            else ShowItems();
        }

        private void ShowItems()
        {
            IReadOnlyHardwareItem[] stored = _profile.Hardware.Items.Where(item => item.Place == ItemPlace.Stored)
                .OrderBy(item => item.Product.Category).ThenBy(item => item.Product.Price).ToArray();
            _count.text = $"{stored.Length} sur {PlayerHardware.StorageSlots}";
            _items.Clear();
            if (stored.Length == 0)
            {
                var empty = new Label("L'armoire est vide. Un objet en main, visez-la pour le ranger.");
                empty.AddToClassList("article__vide");
                _items.Add(empty);
            }
            foreach (IReadOnlyHardwareItem item in stored) _items.Add(CreateRow(item));
        }

        private VisualElement CreateRow(IReadOnlyHardwareItem item)
        {
            string specs = $"{HardwareTexts.Name(item.Product.Category)}. {HardwareTexts.Specs(item.Product)}";
            VisualElement row = ItemRow.Create(item.Product.Name, specs, out _, out VisualElement actions);
            int id = item.Id;
            var refund = new Button(() => _gateway.Send(new ReturnProductCommand(id))) { name = $"renvoyer-{id}", text = $"Renvoyer (+{item.Product.Price})" };
            refund.AddToClassList("bouton");
            var take = new Button(() => _gateway.Send(new TakeStoredCommand(id))) { name = $"prendre-{id}", text = "Prendre" };
            take.AddToClassList("bouton");
            take.AddToClassList("bouton--principal");
            actions.Add(refund);
            actions.Add(take);
            return row;
        }
    }
}
