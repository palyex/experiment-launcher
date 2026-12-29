using System;
using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Écran montré pendant que le décor change : déménagement, entrée dans une partie, relève.</summary>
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
            switch (travel)
            {
                case Travel.Moved:
                    bool isArriving = PremisesOf(who) == RegionCatalog.Of(PremisesOf(who)).FirstPremises;
                    Show(who, HardwareTexts.Name(PremisesOf(who)), isArriving ? RegionCatalog.Of(PremisesOf(who)).IsCompany ? "Le train ralentit. Derrière la vitre, des lanternes et des cerisiers." : RegionCatalog.Of(PremisesOf(who)).HasSea ? "Le ferry accoste. L'air sent le sel et la fleur de tiaré." : "La route monte en lacets, et la neige commence à tomber." : "Les déménageurs installent vos PC.", GameBootstrap.MovingSeconds);
                    break;
                case Travel.GameOpened: Show(who, "Votre rue est ouverte", $"Vos amis peuvent entrer avec le code {FriendTexts.Code(shared)}.", GameBootstrap.TravelSeconds); break;
                case Travel.GameJoined: Show(who, "Vous rejoignez la rue", "Votre base s'installe en face des autres, avec tout ce que vous avez.", GameBootstrap.TravelSeconds); break;
                case Travel.Relay: Show(who, "La partie change d'ordinateur", "Un joueur est parti. On vous reconnecte aux autres.", GameBootstrap.RelaySeconds); break;
                case Travel.Tunnel:
                    Region region = _bootstrap.Destination;
                    Show(null, RegionTexts.Name(region), _bootstrap.IsFlight ? "Attachez votre ceinture, on se pose bientôt." : _bootstrap.IsQuickTravel ? "Vous y êtes dans un instant." : region == Region.Japan ? "Prochain arrêt : Asagiri." : region == Region.Mountain ? "Au bout du tunnel, la neige." : region == Region.Islands ? "Le ferry vous attend au bout du tunnel." : _game.Region.Region == Region.Islands ? "Le ferry vous dépose à l'entrée du quartier." : "Au bout du tunnel, les rues du quartier.", GameBootstrap.TravelSeconds, _art.Landscape(region));
                    break;
                case Travel.Title: Show(null, "À bientôt", "Votre partie est enregistrée.", GameBootstrap.TravelSeconds); break;
                case Travel.GameLeft: Show(null, "Retour en solo", "Vous gardez tout ce que vous avez gagné.", GameBootstrap.TravelSeconds); break;
            }
        }

        private Premises PremisesOf(PlayerId id) => _game.Gateway.TryGetProfile(id, out IReadOnlyPlayerProfile profile) ? profile.Progress.Premises : Premises.Bedroom;

        private void Show(PlayerId? place, string title, string detail, float seconds, Texture2D landscape = null)
        {
            _panel.Clear();
            VisualElement photo = _panel.Box("demenagement__photo");
            if (landscape != null) photo.style.backgroundImage = landscape;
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
