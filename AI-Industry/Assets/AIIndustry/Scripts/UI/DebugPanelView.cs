using System;
using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Panneau F1 : argent, niveau, heure et météo. Il appartient aux joueurs admin ; les versions d'essai l'ouvrent à tous.
    /// La partie revérifie ce droit à chaque commande.
    /// </summary>
    internal sealed class DebugPanelView
    {
        private static readonly (string Name, double Hour)[] Moments = { ("Matin", 8), ("Midi", 12.5), ("Soir", 18.5), ("Nuit", 23) };

        private readonly VisualElement _panel;
        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly Label _balance, _level, _hour, _weather;
        private readonly Dictionary<Weather, Button> _skies = new Dictionary<Weather, Button>();

        public DebugPanelView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, Action restart, Action close)
        {
            _panel = root.Q("test");
            _panel.Clear();
            _game = game;
            _profile = profile;
            VisualElement header = _panel.Box("admin__entete");
            header.Text("Panneau admin", "admin__titre");
            header.IconButton("x", null, "admin__fermer", close).Named("admin-fermer");

            VisualElement money = Group("Argent", out _balance);
            Give(money, "+100 000", 100_000);
            Give(money, "+10 M", 10_000_000);
            Give(money, "+1 Md", 1_000_000_000);

            VisualElement level = Group("Niveau", out _level);
            level.Button("+1", "admin__geste", () => LevelUp(1)).Named("test-niveau");
            level.Button("+5", "admin__geste", () => LevelUp(5)).Named("admin-niveau-5");
            level.Button("+20", "admin__geste", () => LevelUp(20)).Named("admin-niveau-20");

            VisualElement hour = Group("Heure", out _hour);
            foreach ((string name, double target) in Moments) hour.Button(name, "admin__geste", () => GoTo(target)).Named("admin-" + name.ToLowerInvariant());

            VisualElement sky = Group("Météo", out _weather);
            bool isCold = IsCold;
            foreach (Weather weather in (Weather[])Enum.GetValues(typeof(Weather)))
                _skies.Add(weather, sky.IconButton(WorldTexts.Icon(weather, false, isCold), null, "admin__geste", () => Send(new DebugWeatherCommand(weather))).Named("admin-meteo-" + weather));

            if (!game.Gateway.AllowDebugCommands) return;
            VisualElement tests = Group("Version d'essai", out _);
            Give(tests, "+100 €", 100).Named("test-gagner");
            Give(tests, "-150 €", -150).Named("test-depenser");
            tests.Button("Recommencer", "admin__geste", restart).Named("test-recommencer");
        }

        public bool IsOpen { get; private set; }

        /// <summary>Peut changer en cours de partie : le code admin se saisit dans l'application Bonus.</summary>
        public bool IsAvailable => _profile.IsAdmin || _game.Gateway.AllowDebugCommands;

        private bool IsCold => WorldTexts.IsCold(_profile);

        public void SetOpen(bool open)
        {
            IsOpen = open && IsAvailable;
            _panel.EnableInClassList("admin--visible", IsOpen);
        }

        public void Refresh()
        {
            if (!IsOpen) return;
            IReadOnlyWorld world = _game.Gateway.World;
            _balance.text = _profile.Wallet.Balance.ToString();
            _level.text = _profile.Progress.Level.ToString();
            _hour.text = WorldTexts.Hour(world);
            _weather.text = WorldTexts.Name(world.Weather, IsCold, WorldTexts.HasSea(_profile));
            foreach (KeyValuePair<Weather, Button> entry in _skies) entry.Value.EnableInClassList("admin__geste--actif", entry.Key == world.Weather);
        }

        private VisualElement Group(string name, out Label value)
        {
            VisualElement group = _panel.Box("admin__groupe");
            VisualElement line = group.Box("admin__legende");
            line.Text(name, "admin__nom");
            value = line.Text("", "admin__valeur");
            return group.Box("admin__rang");
        }

        private Button Give(VisualElement parent, string text, long euros) =>
            parent.Button(text, "admin__geste", () => Send(new DebugAdjustMoneyCommand(Money.FromEuros(euros)))).Named("admin-argent-" + euros);

        private void LevelUp(int times)
        {
            for (int i = 0; i < times; i++) Send(new DebugLevelUpCommand());
        }

        /// <summary>L'horloge ne recule pas : on avance jusqu'à la prochaine fois qu'il sera cette heure-là.</summary>
        private void GoTo(double target)
        {
            double wait = (target - _game.Gateway.World.Hour + 24) % 24;
            Send(new DebugSkipHoursCommand(wait > 0 ? wait : 24));
        }

        private void Send(IGameCommand command) => _game.Gateway.Send(command);
    }
}
