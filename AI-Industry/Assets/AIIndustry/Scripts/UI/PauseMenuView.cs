using System.Globalization;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Menu Échap. Il libère la souris mais n'arrête pas le temps : en multijoueur,
    /// on ne peut pas figer la partie des autres.
    /// </summary>
    internal sealed class PauseMenuView
    {
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        private readonly VisualElement _panel;
        private readonly Label _sensitivityValue;
        private readonly LocalGame _game;
        private readonly Label _title;
        private readonly Button _resume;
        private readonly VisualElement[] _onlyInGame;

        public PauseMenuView(VisualElement root, LocalGame game, System.Action resume, System.Action openFriends, System.Action returnToTitle)
        {
            _game = game;
            _panel = root.Q("pause");
            _title = root.Q<Label>("pause-titre");
            _resume = root.Q<Button>("pause-reprendre");
            _resume.clicked += resume;
            root.Q<Button>("pause-menu").clicked += returnToTitle;
            _onlyInGame = new[] { root.Q("pause-amis"), root.Q("pause-menu"), root.Q("pause-quitter") };
            root.Q<Button>("pause-quitter").clicked += GameExit.Quit;
            root.Q<Button>("pause-amis").clicked += openFriends;
            root.Q<Label>("touche-interagir").text = game.Player.Input.InteractKeyName;
            root.Q<Label>("touche-seconde").text = game.Player.Input.SecondaryKeyName;
            root.Q<Label>("touche-tourner").text = game.Player.Input.TurnKeyName;
            root.Q<Label>("touche-tablette").text = game.Player.Input.TabletKeyName;
            root.Q<Label>("touche-amis").text = game.Player.Input.FriendsKeyName;
            root.Q<Label>("touches-deplacer").text = game.Player.Input.MoveKeyNames;

            _sensitivityValue = root.Q<Label>("sensibilite-valeur");
            var slider = root.Q<Slider>("sensibilite");
            slider.lowValue = LocalPreferences.MinSensitivity;
            slider.highValue = LocalPreferences.MaxSensitivity;
            slider.SetValueWithoutNotify(game.Preferences.MouseSensitivity);
            slider.RegisterValueChangedCallback(change =>
            {
                game.Preferences.MouseSensitivity = change.newValue;
                ShowSensitivity(game.Preferences.MouseSensitivity);
            });
            ShowSensitivity(game.Preferences.MouseSensitivity);

            var volumeValue = root.Q<Label>("volume-valeur");
            var volume = root.Q<Slider>("volume");
            void ShowVolume() => volumeValue.text = $"{Mathf.RoundToInt(game.Preferences.Volume * 100f)} %";
            volume.lowValue = 0f;
            volume.highValue = 1f;
            volume.SetValueWithoutNotify(game.Preferences.Volume);
            volume.RegisterValueChangedCallback(change =>
            {
                game.Preferences.Volume = change.newValue;
                ShowVolume();
            });
            ShowVolume();
        }

        public bool IsOpen { get; private set; }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            _title.text = _game.IsAtTitle ? "Réglages" : "Pause";
            _resume.text = _game.IsAtTitle ? "Retour" : "Reprendre";
            foreach (VisualElement item in _onlyInGame) item.Show(!_game.IsAtTitle);
            _panel.EnableInClassList("voile--visible", open);
        }

        private void ShowSensitivity(float value) => _sensitivityValue.text = value.ToString("0.0", French);
    }
}
