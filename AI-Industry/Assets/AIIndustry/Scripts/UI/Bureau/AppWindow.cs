using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Fenêtre de l'ordinateur du jeu : se déplace par sa barre de titre, s'agrandit, se réduit et se ferme.</summary>
    internal sealed class AppWindow
    {
        private readonly VisualElement _bar;
        private Rect _restored;
        private Vector2 _grab;
        private bool _isMaximized;

        public AppWindow(VisualElement desk, DesktopApp app, Rect rect, Action<AppWindow> focus, Action<AppWindow> minimize, Action<AppWindow> close)
        {
            App = app;
            Element = desk.Box("fenetre").Named($"fenetre-{app.Id}");
            Element.usageHints = UsageHints.DynamicTransform;
            Element.EnableInClassList("fenetre--sombre", app.IsDark);
            Element.Box("fenetre__ombre").pickingMode = PickingMode.Ignore;
            VisualElement frame = Element.Box("fenetre__cadre");
            _bar = frame.Box("fenetre__barre");
            _bar.Box("fenetre__ico app--" + app.Id).pickingMode = PickingMode.Ignore;
            _bar.Text(app.Title, "fenetre__titre");
            _bar.IconButton("minus", null, "fenetre__bouton", () => minimize(this)).Named($"reduire-{app.Id}");
            _bar.IconButton("square", null, "fenetre__bouton", ToggleMaximized).Named($"agrandir-{app.Id}");
            _bar.IconButton("x", null, "fenetre__bouton fenetre__bouton--fermer", () => close(this)).Named($"fermer-{app.Id}");
            Body = frame.Box("fenetre__corps");
            Place(rect);

            Element.RegisterCallback<PointerDownEvent>(_ => focus(this), TrickleDown.TrickleDown);
            _bar.RegisterCallback<PointerDownEvent>(OnGrab);
            _bar.RegisterCallback<PointerMoveEvent>(OnDrag);
            _bar.RegisterCallback<PointerUpEvent>(evt => _bar.ReleasePointer(evt.pointerId));
        }

        public DesktopApp App { get; }
        public VisualElement Element { get; }
        public VisualElement Body { get; }
        public bool IsVisible { get; private set; } = true;

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            Element.Show(visible);
        }

        public void ToggleMaximized()
        {
            _isMaximized = !_isMaximized;
            Element.EnableInClassList("fenetre--pleine", _isMaximized);
            if (_isMaximized)
            {
                Element.style.left = Element.style.top = 0f;
                Element.style.width = Element.style.height = Length.Percent(100f);
            }
            else Place(_restored);
        }

        private void Place(Rect rect)
        {
            _restored = rect;
            Element.style.left = rect.x;
            Element.style.top = rect.y;
            Element.style.width = rect.width;
            Element.style.height = rect.height;
        }

        private void OnGrab(PointerDownEvent evt)
        {
            if (evt.button != 0 || evt.target != _bar) return;
            if (evt.clickCount == 2)
            {
                ToggleMaximized();
                return;
            }
            if (_isMaximized) return;
            _grab = (Vector2)evt.position - _restored.position;
            _bar.CapturePointer(evt.pointerId);
        }

        private void OnDrag(PointerMoveEvent evt)
        {
            if (!_bar.HasPointerCapture(evt.pointerId)) return;
            // La barre de titre reste toujours attrapable.
            Rect desk = Element.parent.contentRect;
            Vector2 position = (Vector2)evt.position - _grab;
            position.x = Mathf.Clamp(position.x, 120f - _restored.width, desk.width - 120f);
            position.y = Mathf.Clamp(position.y, 0f, desk.height - 60f);
            Place(new Rect(position, _restored.size));
        }
    }
}
