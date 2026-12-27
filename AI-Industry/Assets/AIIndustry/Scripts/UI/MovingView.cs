using System;
using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Écran montré pendant que le décor change : déménagement, visite chez un ami, entrée dans une partie.</summary>
    internal sealed class MovingView
    {
        private readonly GameBootstrap _bootstrap;
        private readonly LocalGame _game;
        private readonly InterfaceArt _art;
        private readonly Action _open;
        private readonly VisualElement _panel;

        public MovingView(VisualElement root, GameBootstrap bootstrap, InterfaceArt art, Action open)
        {
            _bootstrap = bootstrap;
            _game = bootstrap.Game;
            _art = art;
            _open = open;
            _panel = root.Q("demenagement");
            bootstrap.Traveling += OnTraveling;
        }

        public void Dispose() => _bootstrap.Traveling -= OnTraveling;

        private void OnTraveling(Travel travel, PlayerId who)
        {
            Multiplayer shared = Multiplayer.Current;
            string friend = shared != null ? shared.Game.NameOf(who) : "";
            switch (travel)
            {
                case Travel.Moved when who != _game.Gateway.LocalPlayer: Show(who, HardwareTexts.Name(PremisesOf(who)), $"{friend} déménage.", GameBootstrap.MovingSeconds); break;
                case Travel.Moved: Show(who, HardwareTexts.Name(PremisesOf(who)), "Les déménageurs installent vos PC.", GameBootstrap.MovingSeconds); break;
                case Travel.Visit: Show(who, $"Chez {friend}", HardwareTexts.Name(PremisesOf(who)), GameBootstrap.TravelSeconds); break;
                case Travel.Home: Show(who, "Retour chez vous", HardwareTexts.Name(PremisesOf(who)), GameBootstrap.TravelSeconds); break;
                case Travel.GameOpened: Show(who, "Votre partie est ouverte", $"Vos amis entrent avec le code {shared.Code}.", GameBootstrap.TravelSeconds); break;
                case Travel.GameJoined: Show(null, $"Partie de {shared.Game.NameOf(HostServer.HostId)}", "Votre local, votre argent et votre IA vous suivent.", GameBootstrap.TravelSeconds); break;
                case Travel.Title: Show(null, "À bientôt", "Votre partie est enregistrée.", GameBootstrap.TravelSeconds); break;
                case Travel.GameLeft: Show(null, "Retour en solo", "Vous gardez tout ce que vous avez gagné.", GameBootstrap.TravelSeconds); break;
            }
        }

        private Premises PremisesOf(PlayerId id) => _game.Gateway.TryGetProfile(id, out IReadOnlyPlayerProfile profile) ? profile.Progress.Premises : Premises.Bedroom;

        private void Show(PlayerId? place, string title, string detail, float seconds)
        {
            _panel.Clear();
            VisualElement photo = _panel.Box("demenagement__photo");
            if (place.HasValue) photo.style.backgroundImage = _art.Premises(PremisesOf(place.Value));
            VisualElement foot = _panel.Box("demenagement__bas");
            foot.Text(title, "demenagement__titre");
            foot.Text(detail, "demenagement__detail");
            VisualElement gauge = foot.Gauge("demenagement__jauge");
            gauge.style.transitionDuration = new List<TimeValue> { new TimeValue(seconds * 0.94f) };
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
