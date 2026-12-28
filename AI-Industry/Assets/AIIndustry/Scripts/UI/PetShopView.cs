using System;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Animalerie Patte Douce : on regarde un animal de près, on l'adopte, et l'on choisit celui qui nous suit.</summary>
    internal sealed class PetShopView
    {
        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly VisualElement _panel, _stage, _items, _foot;
        private readonly Label _money, _name, _pitch, _count;
        private PetDefinition _shown = PetCatalog.All[0];
        private float _grab;

        public PetShopView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _game = game;
            _profile = profile;
            _art = art;
            _panel = root.Q("animalerie");
            VisualElement sheet = _panel.Box("essayage__feuille");
            _stage = sheet.Box("essayage__miroir animalerie__scene").Named("animalerie-scene");
            _stage.RegisterCallback<PointerDownEvent>(evt =>
            {
                _grab = evt.position.x;
                _stage.CapturePointer(evt.pointerId);
            });
            _stage.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_stage.HasPointerCapture(evt.pointerId)) return;
                _game.Pets.Turn((_grab - evt.position.x) * 0.6f);
                _grab = evt.position.x;
            });
            _stage.RegisterCallback<PointerUpEvent>(evt => _stage.ReleasePointer(evt.pointerId));
            VisualElement card = _stage.Box("animalerie__fiche");
            card.pickingMode = PickingMode.Ignore;
            _name = card.Text("", "animalerie__nom");
            _pitch = card.Text("", "animalerie__mots");

            VisualElement side = sheet.Box("essayage__cote");
            VisualElement header = side.Box("essayage__entete");
            header.Text("Patte Douce", "essayage__titre animalerie__titre");
            _money = header.Text("", "essayage__argent");
            header.IconButton("x", null, "essayage__fermer", close).Named("animalerie-fermer");
            _count = side.Text("", "animalerie__compte");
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
            if (!open)
            {
                _game.Pets.Hide();
                return;
            }
            _shown = _profile.Pets.Current ?? _shown;
            Refresh();
        }

        private void OnLookChanged(LookChanged change)
        {
            if (!IsOpen || change.Owner != _game.Gateway.LocalPlayer || change.Part != LookPart.Pet) return;
            if (_profile.Pets.Current == _shown) _game.Pets.Cheer();
            Refresh();
        }

        private void OnMoneyChanged(MoneyChanged change)
        {
            if (!IsOpen || change.Player != _game.Gateway.LocalPlayer) return;
            _money.text = _profile.Wallet.Balance.ToString();
            ShowFoot();
        }

        private void Refresh()
        {
            _stage.style.backgroundImage = Background.FromRenderTexture(_game.Pets.Show(_shown.Id));
            _name.text = _shown.Name;
            _pitch.text = _shown.Pitch;
            _money.text = _profile.Wallet.Balance.ToString();
            int owned = _profile.Pets.Owned.Count;
            _count.text = owned == 0 ? $"{PetCatalog.All.Count} animaux cherchent une maison." : owned == 1 ? $"1 animal adopté sur {PetCatalog.All.Count}." : $"{owned} animaux adoptés sur {PetCatalog.All.Count}.";
            _items.Clear();
            foreach (PetDefinition pet in PetCatalog.All) ShowPet(pet);
            ShowFoot();
        }

        private string State(PetDefinition pet) => pet == _profile.Pets.Current ? "Avec vous" : _profile.Pets.Owns(pet) ? "Adopté" : pet.RequiredLevel > _profile.Progress.Level ? $"Niveau {pet.RequiredLevel}" : pet.Price.ToString();

        private void ShowPet(PetDefinition pet)
        {
            Button card = _items.Button("", "habit animalerie__carte", () =>
            {
                _shown = pet;
                Refresh();
            }).Named("animal-" + pet.Id);
            card.EnableInClassList("animalerie__carte--choisie", pet == _shown);
            VisualElement photo = card.Box("habit__photo photo");
            photo.pickingMode = PickingMode.Ignore;
            photo.style.backgroundImage = _art.Clothing("animal-" + pet.Id);
            card.Text(pet.Name, "habit__nom");
            card.Text(State(pet), "habit__etat");
        }

        private void ShowFoot()
        {
            _foot.Clear();
            bool isWithMe = _shown == _profile.Pets.Current;
            if (_profile.Pets.Owns(_shown))
            {
                _foot.Text(isWithMe ? $"{_shown.Name} vous suit partout, sauf en voiture." : "Un seul animal vous suit à la fois. Les autres vous attendent ici.", "essayage__note");
                _foot.Button(isWithMe ? "Laisser ici" : "Emmener", "bouton bouton--grand animalerie__adopter", () => _game.Gateway.Send(new CallPetCommand(isWithMe ? "" : _shown.Id))).Named("animalerie-emmener");
                return;
            }
            bool isTooEarly = _shown.RequiredLevel > _profile.Progress.Level;
            _foot.Text(isTooEarly ? $"Il faut le niveau {_shown.RequiredLevel} pour l'adopter." : _shown.Price > _profile.Wallet.Balance ? $"Il vous manque {_shown.Price - _profile.Wallet.Balance}." : "Une fois adopté, il est à vous pour toujours.", "essayage__note");
            _foot.Text(_shown.Price.ToString(), "essayage__prix");
            _foot.Button("Adopter", "bouton bouton--grand animalerie__adopter", () => _game.Gateway.Send(new CallPetCommand(_shown.Id))).Named("animalerie-adopter").SetEnabled(_profile.Pets.CanAdopt(_shown).IsAccepted);
        }
    }
}
