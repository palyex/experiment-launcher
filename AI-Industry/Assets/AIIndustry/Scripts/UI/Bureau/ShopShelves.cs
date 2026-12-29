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
    /// Étagères du magasin : les pièces sont posées côte à côte, leur étiquette de prix est accrochée au bord de la planche.
    /// Sous la souris, la photo devient un modèle 3D qui tourne.
    /// </summary>
    internal sealed class ShopShelves
    {
        public const int PerShelf = 5;
        private const long HoverMs = 90;
        private const float Sharpness = 1.5f;

        private readonly DesktopContext _context;
        private readonly ShopAdvisor _advisor;
        private readonly Func<IReadOnlyPlayerProfile> _buyer;
        private readonly Action<ProductDefinition> _look, _add;
        private VisualElement _hovered;

        public ShopShelves(DesktopContext context, ShopAdvisor advisor, Func<IReadOnlyPlayerProfile> buyer, Action<ProductDefinition> look, Action<ProductDefinition> add)
        {
            _context = context;
            _advisor = advisor;
            _buyer = buyer;
            _look = look;
            _add = add;
        }

        private ShopStudio Studio => _context.Game.ShopStudio;

        /// <param name="hangs">Vrai pour ce qui pend à une tringle au lieu d'être posé.</param>
        public VisualElement Show(VisualElement page, IEnumerable<ProductDefinition> products, bool hangs = false)
        {
            VisualElement unit = page.Box("etagere");
            unit.EnableInClassList("etagere--tringle", hangs);
            ProductDefinition[] all = products.ToArray();
            for (int start = 0; start < all.Length; start += PerShelf)
            {
                VisualElement shelf = unit.Box("etagere__rang");
                shelf.Box("etagere__fond").pickingMode = PickingMode.Ignore;
                shelf.Box("etagere__planche").pickingMode = PickingMode.Ignore;
                for (int i = start; i < start + PerShelf; i++)
                    if (i < all.Length) Place(shelf, all[i]);
                    else shelf.Box("article article--libre").pickingMode = PickingMode.Ignore;
            }
            return unit;
        }

        private void Place(VisualElement shelf, ProductDefinition product)
        {
            Button card = shelf.Button("", "article", () => _look(product)).Named($"article-{product.Id}");
            string locked = _advisor.LockText(product);
            card.EnableInClassList("article--verrouille", locked != null);
            VisualElement frame = card.Box("article__cadre");
            frame.pickingMode = PickingMode.Ignore;
            frame.Photo(_context.Art, product, "article__photo");
            VisualElement live = frame.Box("article__modele");
            live.pickingMode = PickingMode.Ignore;
            if (locked == null && _advisor.ConflictText(product) != null) frame.Text("Incompatible", "article__alerte");
            int owned = _buyer().Hardware.Items.Count(item => item.Product == product);
            if (owned > 0) frame.Text(owned == 1 ? "Déjà chez vous" : $"{owned} chez vous", "article__possede");
            if (product.Compute > 0) frame.Text(HardwareTexts.Compute(product.Compute), "article__calcul");

            VisualElement tag = card.Box("article__etiquette");
            tag.pickingMode = PickingMode.Ignore;
            tag.Text(product.Name, "article__nom");
            tag.Text(HardwareTexts.Specs(product), "article__fiche");
            VisualElement foot = tag.Box("article__pied");
            foot.pickingMode = PickingMode.Ignore;
            foot.Text(_buyer().Progress.Local(product.Price).ToString(), "prix");
            if (locked != null) Lock(foot, locked);
            else foot.IconButton("plus", null, "rond", () => _add(product)).Named($"acheter-{product.Id}");

            card.RegisterCallback<PointerEnterEvent>(_ =>
            {
                _hovered = card;
                card.schedule.Execute(() =>
                {
                    if (_hovered == card) Turn(live, product);
                }).ExecuteLater(HoverMs);
            });
            card.RegisterCallback<PointerLeaveEvent>(_ => Leave(card, live));
        }

        private void Turn(VisualElement live, ProductDefinition product)
        {
            if (live.panel == null || live.layout.width < 16f) return;
            var size = new Vector2Int(Mathf.RoundToInt(live.layout.width * Sharpness), Mathf.RoundToInt(live.layout.height * Sharpness));
            live.style.backgroundImage = Background.FromRenderTexture(Studio.ShowOnShelf(product, size, live.resolvedStyle.backgroundColor));
            live.AddToClassList("article__modele--visible");
        }

        private void Leave(VisualElement card, VisualElement live)
        {
            if (_hovered != card) return;
            _hovered = null;
            live.style.backgroundImage = StyleKeyword.None;
            live.RemoveFromClassList("article__modele--visible");
            Studio.LeaveShelf();
        }

        /// <summary>La page change : plus rien ne tourne sous la souris.</summary>
        public void Forget()
        {
            _hovered = null;
            Studio.LeaveShelf();
        }

        public static void Lock(VisualElement parent, string text)
        {
            VisualElement chip = parent.Box("verrou");
            chip.pickingMode = PickingMode.Ignore;
            chip.Icon("lock", "verrou__ico");
            chip.Text(text, "verrou__texte");
        }
    }
}
