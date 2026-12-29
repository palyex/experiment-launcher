using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>La caisse, en bas de la boutique : les pièces choisies défilent sur le tapis, avec le total et le bouton pour commander.</summary>
    internal sealed class ShopCart
    {
        private readonly List<ProductDefinition> _items = new List<ProductDefinition>();
        private readonly DesktopContext _context;
        private readonly Func<IReadOnlyPlayerProfile> _buyer;
        private readonly Action<ProductDefinition> _look;
        private readonly Action<IGameCommand> _send;
        private readonly Label _count;
        private readonly VisualElement _advice, _payment;
        private readonly ScrollView _belt;
        private Label _shortage;
        private Button _order;
        private ProductDefinition _added;

        /// <param name="look">Ouvre la fiche d'une pièce du tapis.</param>
        /// <param name="send">Envoie la commande, pour soi ou pour un ami.</param>
        public ShopCart(VisualElement parent, DesktopContext context, Func<IReadOnlyPlayerProfile> buyer, Action<ProductDefinition> look, Action<IGameCommand> send)
        {
            _context = context;
            _buyer = buyer;
            _look = look;
            _send = send;
            VisualElement desk = parent.Box("caisse");
            VisualElement basket = desk.Box("caisse__panier");
            basket.Icon("shopping-cart", "caisse__ico");
            _count = basket.Text("", "caisse__nombre");
            _belt = new ScrollView(ScrollViewMode.Horizontal) { mouseWheelScrollSize = 45f, verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden }.With("caisse__tapis").Named("panier");
            desk.Add(_belt);
            _advice = desk.Box("caisse__conseil").Named("caisse-conseil");
            _payment = desk.Box("caisse__paiement");
        }

        private Money Local(Money price) => _buyer().Progress.Local(price);
        private Money Total => _items.Aggregate(Money.Zero, (sum, product) => sum + Local(product.Price));

        public void Clear() => _items.Clear();

        public void Add(ProductDefinition product)
        {
            if (_items.Count >= PlayerHardware.ParcelSlots) _context.Game.Notifications.Post($"Une livraison contient {PlayerHardware.ParcelSlots} colis au plus.");
            else
            {
                _items.Add(product);
                _added = product;
            }
            Show();
        }

        /// <summary>Remplace ce qui est sur le tapis par un kit. Les câbles et les charms déjà choisis restent : un kit n'en contient pas.</summary>
        public void AddKit(ProductKit kit)
        {
            _items.RemoveAll(product => !ComputerBuild.StaysWithOwner(product.Category));
            _items.InsertRange(0, kit.Products);
            Show();
        }

        public void Show()
        {
            _count.text = _items.Count.ToString();
            _count.Show(_items.Count > 0);
            _belt.Clear();
            _advice.Clear();
            _payment.Clear();
            ProductDefinition[] cords = MissingCords();
            _advice.Show(cords.Length > 0);
            _payment.Show(_items.Count > 0);
            if (_items.Count == 0)
            {
                _belt.Text("Votre panier est vide. Le bouton + d'une étiquette y met la pièce.", "caisse__vide");
                return;
            }
            foreach (IGrouping<ProductDefinition, ProductDefinition> same in _items.GroupBy(item => item)) AddItem(same.Key, same.Count());
            _added = null;
            if (cords.Length > 0) ShowAdvice(cords);

            VisualElement sum = _payment.Box("caisse__somme");
            sum.Text(Total.ToString(), "caisse__total").Named("panier-total");
            _shortage = sum.Text("", "caisse__manque");
            _order = _payment.IconButton("truck", "Commander", "bouton bouton--boutique bouton--grand", () => _send(new OrderCommand(_items.Select(product => product.Id).ToArray()))).Named("panier-commander");
            ShowPayment();
        }

        private void AddItem(ProductDefinition product, int count)
        {
            Button item = _belt.Button("", "colis", () => _look(product)).Named($"panier-{product.Id}");
            item.tooltip = product.Name;
            item.Photo(_context.Art, product, "colis__photo");
            if (count > 1) item.Text($"×{count}", "colis__nombre");
            item.IconButton("x", null, "colis__retirer", () =>
            {
                _items.Remove(product);
                Show();
            }).Named($"panier-moins-{product.Id}");
            if (product != _added) return;
            item.AddToClassList("colis--arrive");
            item.schedule.Execute(() => item.RemoveFromClassList("colis--arrive")).ExecuteLater(30);
            _belt.schedule.Execute(() =>
            {
                if (_belt.Contains(item)) _belt.ScrollTo(item); // une autre pièce a pu être ajoutée entre-temps
            }).ExecuteLater(30);
        }

        private void ShowAdvice(ProductDefinition[] cords)
        {
            VisualElement tip = _advice.Box("caisse__rappel").Named("panier-cables");
            string machine = _items.Any(product => product.IsServer) ? "ce serveur" : "ce PC";
            tip.Text(cords.Length == 2 ? $"Il faut deux câbles pour brancher {machine} au mur : courant et internet."
                : $"Pour brancher {machine}, il faut aussi {HardwareTexts.WithArticle(cords[0].Category).Replace("le ", "un ")}.", "caisse__rappel-texte");
            tip.Button($"Ajouter, {cords.Aggregate(Money.Zero, (sum, product) => sum + Local(product.Price))}", "bouton bouton--discret", () =>
            {
                foreach (ProductDefinition cord in cords) Add(cord);
            }).Named("panier-ajouter-cables");
        }

        /// <summary>Le solde change chaque seconde : le bouton reste en place sous la souris, seul son état suit.</summary>
        public void ShowPayment()
        {
            if (_items.Count == 0) return;
            bool canPay = Total <= _buyer().Wallet.Balance;
            _shortage.text = canPay ? _items.Count == 1 ? "1 colis" : $"{_items.Count} colis" : $"Il manque {Total - _buyer().Wallet.Balance}";
            _shortage.EnableInClassList("caisse__manque--alerte", !canPay);
            _order.SetEnabled(canPay);
        }

        /// <summary>Le panier contient un boîtier : on rappelle les câbles que le joueur n'a ni commandés ni déjà chez lui.</summary>
        private ProductDefinition[] MissingCords()
        {
            if (_items.All(product => product.Category != ComponentCategory.Case)) return Array.Empty<ProductDefinition>();
            return new[] { ComponentCategory.PowerCord, ComponentCategory.NetworkCable }
                .Where(category => _items.All(product => product.Category != category) && _buyer().Hardware.Items.All(item => item.Product.Category != category))
                .Select(category => ProductCatalog.All.Where(product => product.Category == category).OrderBy(product => product.Price.Cents).Skip(1).First()).ToArray(); // la longueur du milieu convient presque partout
        }
    }
}
