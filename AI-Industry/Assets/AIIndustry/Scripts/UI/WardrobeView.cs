using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Essayage du magasin Fil Rouge. Ce que l'on possède se porte d'un clic ; le reste s'essaie dans le miroir,
    /// puis s'achète en une fois.
    /// </summary>
    internal sealed class WardrobeView
    {
        private static readonly (AvatarSlot Slot, string Title, string Icon)[] Racks =
        {
            (AvatarSlot.Skin, "Couleur", "palette"), (AvatarSlot.Hair, "Cheveux", "scissors"), (AvatarSlot.Face, "Visage", "smile"), (AvatarSlot.Top, "Hauts", "shirt"), (AvatarSlot.Bottom, "Bas", "pantalon"),
            (AvatarSlot.Shoes, "Pieds", "footprints"), (AvatarSlot.Hat, "Chapeaux", "crown"), (AvatarSlot.Glasses, "Lunettes", "glasses"), (AvatarSlot.Back, "Dos", "backpack")
        };

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly VisualElement _panel;
        private readonly VisualElement _mirror;
        private readonly VisualElement _tabs;
        private readonly VisualElement _items;
        private readonly VisualElement _foot;
        private readonly Label _money;
        private readonly Dictionary<AvatarSlot, AvatarItem> _tried = new Dictionary<AvatarSlot, AvatarItem>();
        private AvatarSlot _rack = AvatarSlot.Top;
        private Button _buy;
        private float _grab;

        public WardrobeView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _game = game;
            _profile = profile;
            _art = art;
            _panel = root.Q("essayage");
            VisualElement sheet = _panel.Box("essayage__feuille");
            _mirror = sheet.Box("essayage__miroir").Named("essayage-miroir");
            _mirror.Text("Glissez pour tourner", "essayage__indication");
            _mirror.RegisterCallback<PointerDownEvent>(evt =>
            {
                _grab = evt.position.x;
                _mirror.CapturePointer(evt.pointerId);
            });
            _mirror.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_mirror.HasPointerCapture(evt.pointerId)) return;
                _game.Shop.Turn((_grab - evt.position.x) * 0.6f);
                _grab = evt.position.x;
            });
            _mirror.RegisterCallback<PointerUpEvent>(evt => _mirror.ReleasePointer(evt.pointerId));

            VisualElement side = sheet.Box("essayage__cote");
            VisualElement header = side.Box("essayage__entete");
            header.Text("Fil Rouge", "essayage__titre");
            _money = header.Text("", "essayage__argent");
            header.IconButton("x", null, "essayage__fermer", close).Named("essayage-fermer");
            _tabs = side.Box("essayage__rayons");
            _items = side.Scroll("essayage__liste").contentContainer.With("essayage__grille");
            _foot = side.Box("essayage__pied");
            game.Gateway.LookChanged += OnLookChanged;
            game.Gateway.MoneyChanged += OnMoneyChanged;
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _game.Gateway.LookChanged -= OnLookChanged;
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            _panel.EnableInClassList("voile--visible", open);
            _tried.Clear();
            if (open)
            {
                Aim();
                Refresh();
                return;
            }
            _game.Shop.Try(null);
            _game.Shop.Hide();
        }

        private void OnLookChanged(LookChanged change)
        {
            if (IsOpen && change.Owner == _game.Gateway.LocalPlayer && change.Part == LookPart.Avatar) Refresh();
        }

        private void OnMoneyChanged(MoneyChanged change)
        {
            if (!IsOpen || change.Player != _game.Gateway.LocalPlayer) return;
            _money.text = _profile.Wallet.Balance.ToString();
            _buy?.SetEnabled(CanBuyAll());
        }

        private AvatarItem Shown(AvatarSlot slot) => _tried.TryGetValue(slot, out AvatarItem item) ? item : _profile.Avatar.Current(slot);

        private void Aim() => _mirror.style.backgroundImage = Background.FromRenderTexture(_game.Shop.Show(_rack));

        private void Refresh()
        {
            foreach (AvatarSlot slot in _tried.Keys.ToArray())
                if (_profile.Avatar.Owns(_tried[slot])) _tried.Remove(slot);
            _game.Shop.Try(Shown);
            _money.text = _profile.Wallet.Balance.ToString();
            _tabs.Clear();
            foreach ((AvatarSlot slot, string title, string icon) in Racks)
            {
                Button tab = _tabs.IconButton(icon, title, "essayage__rayon", () =>
                {
                    _rack = slot;
                    Aim();
                    Refresh();
                }).Named("rayon-" + slot);
                tab.EnableInClassList("essayage__rayon--actif", slot == _rack);
            }
            _items.Clear();
            bool isHairy = _rack == AvatarSlot.Hair || _rack == AvatarSlot.Face && (Shown(AvatarSlot.Face).Id == "visage-barbe" || Shown(AvatarSlot.Face).Id == "visage-moustache");
            if (isHairy || _rack == AvatarSlot.Top && !Shown(AvatarSlot.Top).HasOwnColour && Shown(AvatarSlot.Top) != AvatarCatalog.Default(AvatarSlot.Top))
            {
                VisualElement colours = _items.Box("essayage__couleurs");
                foreach (AvatarItem item in AvatarCatalog.All.Where(item => item.Slot == (isHairy ? AvatarSlot.HairColor : AvatarSlot.TopColor))) ShowColour(colours, item, "essayage__teinte");
            }
            foreach (AvatarItem item in AvatarCatalog.All.Where(item => item.Slot == _rack))
                if (_rack == AvatarSlot.Skin) ShowColour(_items, item, "essayage__peau");
                else ShowItem(item);
            ShowFoot();
        }

        private string State(AvatarItem item) => item == _profile.Avatar.Current(item.Slot) ? "Porté" : _profile.Avatar.Owns(item) ? "À vous"
            : item.RequiredLevel > _profile.Progress.Level ? $"Niveau {item.RequiredLevel}" : item.Price.ToString();

        private void ShowColour(VisualElement parent, AvatarItem item, string classes)
        {
            Button choice = parent.Button("", "teinte " + classes, () => Choose(item)).Named("tenue-" + item.Id);
            choice.EnableInClassList("teinte--choisie", item == Shown(item.Slot));
            VisualElement drop = choice.Box("teinte__couleur");
            drop.pickingMode = PickingMode.Ignore;
            drop.style.backgroundColor = Colour(item);
            choice.Text(item.Name, "teinte__nom");
            choice.Text(State(item), "teinte__etat");
        }

        private Color Colour(AvatarItem item) => _art.Clothes.Find(item.Id).material.GetColor("_BaseColor");

        private void ShowItem(AvatarItem item)
        {
            Button card = _items.Button("", "habit", () => Choose(item)).Named("tenue-" + item.Id);
            card.EnableInClassList("habit--choisi", item == Shown(item.Slot));
            VisualElement photo = card.Box("habit__photo photo");
            photo.pickingMode = PickingMode.Ignore;
            Texture2D image = _art.Clothing(item.Id);
            if (image == null) photo.Icon("x", "habit__rien");
            else
            {
                photo.style.backgroundImage = image;
                if (item.Slot == AvatarSlot.Hair || item.Id == "visage-barbe" || item.Id == "visage-moustache") photo.style.unityBackgroundImageTintColor = Colour(Shown(AvatarSlot.HairColor));
                if (item.Slot == AvatarSlot.Top && !item.HasOwnColour) photo.style.unityBackgroundImageTintColor = Colour(Shown(AvatarSlot.TopColor));
            }
            card.Text(item.Name, "habit__nom");
            card.Text(State(item), "habit__etat");
        }

        private void Choose(AvatarItem item)
        {
            if (_profile.Avatar.Owns(item))
            {
                _tried.Remove(item.Slot);
                if (item != _profile.Avatar.Current(item.Slot)) _game.Gateway.Send(new WearCommand(item.Id));
            }
            else _tried[item.Slot] = item;
            Refresh();
        }

        private Money Total => _tried.Values.Aggregate(Money.Zero, (sum, item) => sum + item.Price);
        private bool CanBuyAll() => _tried.Count > 0 && _tried.Values.All(item => item.RequiredLevel <= _profile.Progress.Level) && _profile.Wallet.Balance >= Total;

        private void ShowFoot()
        {
            _foot.Clear();
            _buy = null;
            if (_tried.Count == 0)
            {
                _foot.Text("Cliquez sur un article pour l'essayer. Ceux que vous avez déjà se portent tout de suite.", "essayage__note");
                return;
            }
            AvatarItem[] items = _tried.Values.ToArray();
            int level = items.Max(item => item.RequiredLevel);
            _foot.Text(level > _profile.Progress.Level ? $"Vous pouvez l'essayer, mais il faut le niveau {level} pour l'acheter." : $"À l'essai : {string.Join(", ", items.Select(item => item.Name.ToLowerInvariant()))}.", "essayage__note");
            _foot.Button("Enlever", "bouton bouton--grand bouton--discret essayage__second", () =>
            {
                _tried.Clear();
                Refresh();
            }).Named("essayage-annuler");
            _foot.Text(Total.ToString(), "essayage__prix");
            _buy = _foot.Button("Acheter", "bouton bouton--grand essayage__acheter", () =>
            {
                foreach (AvatarItem item in items) _game.Gateway.Send(new WearCommand(item.Id));
            }).Named("essayage-acheter");
            _buy.SetEnabled(CanBuyAll());
        }
    }
}
