using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Boutique en ligne : une catégorie à gauche, ses produits à droite.</summary>
    internal sealed class ShopView
    {
        private const long DeliveryRefreshMs = 250;

        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly VisualElement _panel;
        private readonly ScrollView _products;
        private readonly Label _balance;
        private readonly Label _deliveries;
        private readonly Dictionary<ComponentCategory, Button> _tabs = new Dictionary<ComponentCategory, Button>();

        private ComponentCategory _category = ComponentCategory.Case;

        public ShopView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, System.Action close)
        {
            _gateway = game.Gateway;
            _profile = profile;
            _panel = root.Q("boutique");
            _products = root.Q<ScrollView>("boutique-produits");
            _balance = root.Q<Label>("boutique-solde");
            _deliveries = root.Q<Label>("boutique-livraisons");
            root.Q<Button>("boutique-fermer").clicked += close;

            VisualElement tabs = root.Q("boutique-categories");
            foreach (ComponentCategory category in ProductCatalog.All.Select(product => product.Category).Distinct())
            {
                var tab = new Button(() => Select(category)) { name = $"categorie-{category}", text = HardwareTexts.Name(category) };
                tab.AddToClassList("onglet");
                tabs.Add(tab);
                _tabs.Add(category, tab);
            }

            _gateway.MoneyChanged += OnMoneyChanged;
            _gateway.HardwareChanged += OnHardwareChanged;
            _panel.schedule.Execute(ShowDeliveries).Every(DeliveryRefreshMs);
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _gateway.MoneyChanged -= OnMoneyChanged;
            _gateway.HardwareChanged -= OnHardwareChanged;
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            _panel.EnableInClassList("fenetre--visible", open);
            if (open) Select(_category);
        }

        private void OnMoneyChanged(MoneyChanged change) => RefreshIfOpen();
        private void OnHardwareChanged(HardwareChanged change) => RefreshIfOpen();

        private void RefreshIfOpen()
        {
            if (!IsOpen) return;
            ShowBalance();
            ShowDeliveries();
        }

        private void Select(ComponentCategory category)
        {
            _category = category;
            foreach (KeyValuePair<ComponentCategory, Button> tab in _tabs) tab.Value.EnableInClassList("onglet--actif", tab.Key == category);
            _products.Clear();
            foreach (ProductDefinition product in ProductCatalog.All.Where(product => product.Category == category)) _products.Add(CreateRow(product));
            _products.scrollOffset = UnityEngine.Vector2.zero;
            ShowBalance();
            ShowDeliveries();
        }

        private VisualElement CreateRow(ProductDefinition product)
        {
            VisualElement row = ItemRow.Create(product.Name, HardwareTexts.Specs(product), out VisualElement text, out VisualElement actions);

            string conflict = ConflictWithComputer(product);
            if (conflict != null)
            {
                var warning = new Label(conflict);
                warning.AddToClassList("article__alerte");
                text.Add(warning);
            }

            var price = new Label(product.Price.ToString());
            price.AddToClassList("article__prix");
            actions.Add(price);
            var buy = new Button(() => _gateway.Send(new OrderProductCommand(product.Id))) { name = $"acheter-{product.Id}", text = "Acheter" };
            buy.AddToClassList("bouton");
            buy.AddToClassList("bouton--principal");
            actions.Add(buy);
            return row;
        }

        /// <summary>Prévient avant l'achat si la pièce ne va pas avec ce qui est déjà monté sur l'établi.</summary>
        private string ConflictWithComputer(ProductDefinition product)
        {
            RejectionReason reason = _profile.Hardware.Computer.CheckFit(product);
            return reason == RejectionReason.None ? null : "Ne va pas avec votre machine : " + RejectionTexts.Conflict(reason);
        }

        private void ShowBalance() => _balance.text = _profile.Wallet.Balance.ToString();

        private void ShowDeliveries()
        {
            if (!IsOpen) return;
            IReadOnlyHardwareItem[] coming = _profile.Hardware.Items.Where(item => item.Place == ItemPlace.InTransit).ToArray();
            int waiting = _profile.Hardware.Items.Count(item => item.Place == ItemPlace.Parcel);
            string text = "";
            if (coming.Length > 0)
                text = $"{coming.Length} colis en route, prochain dans {System.Math.Ceiling(coming.Min(item => item.SecondsLeft))} s. ";
            if (waiting > 0) text += $"{waiting} colis à déballer sur le parking.";
            _deliveries.text = text.Length > 0 ? text : "Livraison en quelques secondes, sur le parking devant la maison.";
        }
    }
}
