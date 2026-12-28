using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Fond d'un menu : ce que voit le joueur, flou et assombri. L'image est rendue à l'ouverture et libérée à la fermeture.</summary>
    internal sealed class MenuBackdrop
    {
        private readonly VisualElement _image;
        private RenderTexture _view;

        public MenuBackdrop(VisualElement panel)
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore }.With("flou__teinte");
            _image = new VisualElement { pickingMode = PickingMode.Ignore }.With("flou");
            panel.Insert(0, shade);
            panel.Insert(0, _image);
        }

        public void SetOpen(bool open)
        {
            if (_view != null)
            {
                _image.style.backgroundImage = StyleKeyword.Null;
                _view.Release();
                Object.Destroy(_view);
                _view = null;
            }
            if (open) _view = BlurredView.Take();
            if (_view != null) _image.style.backgroundImage = Background.FromRenderTexture(_view);
        }
    }
}
