using System;
using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Scène de la boutique : le modèle 3D tourne sur un fond de la couleur de la page. On le tourne à la souris,
    /// on s'en approche avec la molette ou les boutons.
    /// </summary>
    internal sealed class ShopStage : VisualElement
    {
        private const float DegreesPerPixel = 0.42f, WheelStep = 1.12f, ButtonStep = 1.45f;
        private const int LargestSide = 1600;

        private readonly DesktopContext _context;
        private Func<Vector2Int, Color, RenderTexture> _show;
        private Vector2 _grab;

        public ShopStage(DesktopContext context, string classes, bool hasTools)
        {
            _context = context;
            this.With("scene " + classes).Named("boutique-scene");
            RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                _grab = evt.position;
                this.CapturePointer(evt.pointerId);
            });
            RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!this.HasPointerCapture(evt.pointerId)) return;
                Vector2 moved = (Vector2)evt.position - _grab;
                Studio.Turn(new Vector2(-moved.x, moved.y) * DegreesPerPixel);
                _grab = evt.position;
            });
            RegisterCallback<PointerUpEvent>(evt => this.ReleasePointer(evt.pointerId));
            RegisterCallback<GeometryChangedEvent>(_ => Show());
            RegisterCallback<CustomStyleResolvedEvent>(_ => schedule.Execute(Show)); // le thème du bureau vient de changer
            if (!hasTools) return;
            RegisterCallback<WheelEvent>(evt =>
            {
                Studio.ZoomBy(evt.delta.y > 0f ? WheelStep : 1f / WheelStep);
                evt.StopPropagation(); // la page ne défile pas pendant qu'on s'approche
            });
            this.Text("Glissez pour tourner, molette pour s'approcher", "scene__aide");
            VisualElement tools = this.Box("scene__outils");
            tools.IconButton("plus", null, "scene__outil", () => Studio.ZoomBy(1f / ButtonStep)).Named("scene-pres");
            tools.IconButton("minus", null, "scene__outil", () => Studio.ZoomBy(ButtonStep)).Named("scene-loin");
            tools.IconButton("rotate-ccw", null, "scene__outil", () => Studio.Center()).Named("scene-centre");
        }

        private ShopStudio Studio => _context.Game.ShopStudio;

        public void Show(ProductDefinition product, IReadOnlyPlayerProfile buyer)
        {
            _show = (size, back) => Studio.ShowPart(product, size, back, buyer.Hardware.CurrentFor(false), buyer, _context.Game.Gateway.World);
            Show();
        }

        /// <summary>Montre un PC monté, avec toutes ses pièces.</summary>
        public void Show(string id, IEnumerable<ProductDefinition> parts)
        {
            _show = (size, back) => Studio.ShowMachine(id, parts, size, back);
            Show();
        }

        /// <summary>Redemande l'image : à appeler quand la fenêtre revient.</summary>
        public void Show()
        {
            if (_show == null || panel == null || Studio.ShelfId != null || float.IsNaN(layout.width) || layout.width < 16f || layout.height < 16f) return;
            float scale = Mathf.Min(1.25f, LargestSide / Mathf.Max(layout.width, layout.height));
            var size = new Vector2Int(Mathf.RoundToInt(layout.width * scale), Mathf.RoundToInt(layout.height * scale));
            style.backgroundImage = Background.FromRenderTexture(_show(size, resolvedStyle.backgroundColor));
        }
    }
}
