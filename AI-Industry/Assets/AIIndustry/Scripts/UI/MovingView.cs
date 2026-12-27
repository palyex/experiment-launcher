using System;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Écran de déménagement, montré pendant que la scène du nouveau local se prépare.</summary>
    internal sealed class MovingView
    {
        private readonly LocalGame _game;
        private readonly InterfaceArt _art;
        private readonly Action _open;
        private readonly VisualElement _panel;

        public MovingView(VisualElement root, LocalGame game, InterfaceArt art, Action open)
        {
            _game = game;
            _art = art;
            _open = open;
            _panel = root.Q("demenagement");
            game.Gateway.PremisesChanged += OnPremisesChanged;
        }

        public void Dispose() => _game.Gateway.PremisesChanged -= OnPremisesChanged;

        private void OnPremisesChanged(PremisesChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            _panel.Clear();
            _panel.Box("demenagement__photo").style.backgroundImage = _art.Premises(change.Premises);
            VisualElement foot = _panel.Box("demenagement__bas");
            foot.Text(HardwareTexts.Name(change.Premises), "demenagement__titre");
            foot.Text("Les déménageurs installent vos PC.", "demenagement__detail");
            VisualElement gauge = foot.Gauge("demenagement__jauge");
            _panel.Show(true);
            _open();
            _panel.schedule.Execute(() =>
            {
                _panel.AddToClassList("demenagement--visible");
                gauge.Fill(1);
            }).ExecuteLater(30);
        }
    }
}
