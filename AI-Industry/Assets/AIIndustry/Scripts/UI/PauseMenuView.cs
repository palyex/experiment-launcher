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
    /// Menu Échap, sur la vue floue du joueur : le menu à gauche, et à droite le point sur la partie, les paramètres ou les commandes.
    /// Il libère la souris mais n'arrête pas le temps : en multijoueur, on ne peut pas figer la partie des autres.
    /// </summary>
    internal sealed class PauseMenuView
    {
        private enum Page { Summary, Settings, Keys }

        private const long RefreshMs = 500;

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly VisualElement _panel, _menu;
        private readonly MenuBackdrop _backdrop;
        private readonly Label _title, _resume;
        private readonly List<VisualElement> _onlyInGame = new List<VisualElement>();
        private readonly Dictionary<Page, (Button Entry, VisualElement Content)> _pages = new Dictionary<Page, (Button, VisualElement)>();
        private readonly SettingsView _settings;

        // Point sur la partie
        private VisualElement _photo, _experience, _goal;
        private Label _place, _level, _goalTitle, _goalDetail;
        private readonly List<(Label Value, Func<string> Read)> _figures = new List<(Label, Func<string>)>();

        public PauseMenuView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action resume, Action openFriends, Action returnToTitle)
        {
            _game = game;
            _profile = profile;
            _art = art;
            _panel = root.Q("pause");
            _panel.Clear();
            _backdrop = new MenuBackdrop(_panel);

            _menu = _panel.Box("pause__menu");
            _title = _menu.Text("Pause", "pause__titre");
            _title.name = "pause-titre";
            _resume = Entry("play", "Reprendre", "pause-reprendre", resume).Q<Label>();
            _pages[Page.Summary] = (Entry("layers", "Ma partie", "pause-partie", () => Show(Page.Summary)), null);
            _onlyInGame.Add(_pages[Page.Summary].Entry);
            _pages[Page.Settings] = (Entry("settings", "Réglages", "pause-parametres", () => Show(Page.Settings)), null);
            _pages[Page.Keys] = (Entry("keyboard", "Commandes", "pause-commandes", () => Show(Page.Keys)), null);
            _onlyInGame.Add(Entry("users", "Jouer en ligne", "pause-amis", openFriends));
            _onlyInGame.Add(Entry("map-pin", "Je suis coincé", "pause-secours", () =>
            {
                resume();
                game.Rescue.GoHome();
            }));
            VisualElement leave = _menu.Box("pause__sortie");
            _onlyInGame.Add(leave);
            leave.IconButton("house", "Menu principal", "pause__petit", returnToTitle).Named("pause-menu");
            leave.IconButton("log-out", "Quitter le jeu", "pause__petit", GameExit.Quit).Named("pause-quitter");

            VisualElement sheet = _panel.Box("pause__feuille");
            VisualElement summary = sheet.Box("pause__page"), settings = sheet.Box("pause__page"), keys = sheet.Box("pause__page");
            BuildSummary(summary);
            _settings = new SettingsView(settings, game.Preferences, "");
            BuildKeys(keys);
            _pages[Page.Summary] = (_pages[Page.Summary].Entry, summary);
            _pages[Page.Settings] = (_pages[Page.Settings].Entry, settings);
            _pages[Page.Keys] = (_pages[Page.Keys].Entry, keys);
            Show(Page.Summary);
            _panel.schedule.Execute(() =>
            {
                if (IsOpen) RefreshSummary();
            }).Every(RefreshMs);
        }

        public bool IsOpen { get; private set; }

        public void Dispose() => _backdrop.SetOpen(false);

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            _title.text = _game.IsAtTitle ? "Réglages" : "Pause";
            _resume.text = _game.IsAtTitle ? "Retour" : "Reprendre";
            _pages[Page.Settings].Entry.Q<Label>().text = _game.IsAtTitle ? "Préférences" : "Réglages"; // le titre dit déjà « Réglages »
            foreach (VisualElement item in _onlyInGame) item.Show(!_game.IsAtTitle);
            _panel.EnableInClassList("voile--visible", open);
            _backdrop.SetOpen(open);
            if (!open)
            {
                _panel.RemoveFromClassList("pause--ouverte");
                PlayerPrefs.Save();
                return;
            }
            _settings.Refresh();
            RefreshSummary();
            Show(_game.IsAtTitle ? Page.Settings : Page.Summary);
            _panel.schedule.Execute(() => _panel.EnableInClassList("pause--ouverte", IsOpen)).ExecuteLater(20);
        }

        private Button Entry(string icon, string text, string name, Action action) => _menu.IconButton(icon, text, "pause__choix", action).Named(name);

        private void Show(Page page)
        {
            foreach (KeyValuePair<Page, (Button Entry, VisualElement Content)> item in _pages)
            {
                item.Value.Content.Show(item.Key == page);
                item.Value.Entry.EnableInClassList("pause__choix--actif", item.Key == page);
            }
        }

        private void BuildSummary(VisualElement page)
        {
            _photo = page.Box("partie-photo");
            VisualElement caption = _photo.Box("partie-photo__bas");
            _place = caption.Text("", "partie-photo__lieu");
            VisualElement progress = caption.Box("partie-photo__niveau");
            _level = progress.Text("", "partie-photo__texte");
            _experience = progress.Gauge("partie-photo__jauge");

            VisualElement figures = page.Box("bilan");
            Figure(figures, "Argent", () => _profile.Wallet.Balance.ToString());
            Figure(figures, "Gains", () => $"{_profile.Lab.IncomePerMinute} par min");
            Figure(figures, "Votre IA", () => _profile.Lab.Model == null ? "Pas encore" : $"{_profile.Lab.Model.Name}, v{_profile.Lab.Model.Version}");
            Figure(figures, "Puissance", () => $"{_profile.Compute} TOPS");
            Figure(figures, "Machines", () =>
            {
                int count = _profile.Hardware.Computers.Count, running = _profile.Hardware.Computers.Count(computer => computer.Build.IsRunning);
                return count == 0 ? "Aucune" : $"{count}, dont {running} en marche";
            });

            _goal = page.Box("prochain");
            _goal.Icon("flag", "prochain__ico");
            VisualElement words = _goal.Box("prochain__mots");
            _goalTitle = words.Text("", "prochain__titre");
            _goalDetail = words.Text("", "prochain__detail");
        }

        private void Figure(VisualElement parent, string name, Func<string> read)
        {
            VisualElement box = parent.Box("bilan__case");
            box.Text(name, "bilan__nom");
            _figures.Add((box.Text("", "bilan__valeur"), read));
        }

        private void RefreshSummary()
        {
            _photo.style.backgroundImage = _art.Premises(_profile.Progress.Premises);
            _place.text = _game.Space.DisplayName;
            IReadOnlyPlayerProgress progress = _profile.Progress;
            _level.text = $"Niveau {progress.Level}";
            _experience.Fill((progress.Experience - progress.ExperienceForLevel) / (double)(progress.ExperienceForNextLevel - progress.ExperienceForLevel));
            foreach ((Label value, Func<string> read) in _figures) value.text = read();
            Objective next = Objectives.For(_profile).FirstOrDefault(objective => !objective.IsDone);
            _goal.Show(next.Title != null);
            _goalTitle.text = next.Title;
            _goalDetail.text = next.Detail;
        }

        private void BuildKeys(VisualElement page)
        {
            PlayerInputReader input = _game.Player.Input;
            VisualElement columns = page.Box("commandes");
            Keys(columns, "À pied", (input.MoveKeyNames, "Se déplacer"), ("Maj", "Courir"), ("Espace", "Sauter"), ("Souris", "Regarder autour de soi"));
            Keys(columns, "Construire", (input.InteractKeyName, "Utiliser, prendre, poser"), (input.SecondaryKeyName, "Seconde action, examiner"), (input.TurnKeyName, "Déplacer un PC, tourner l'objet tenu"), ("Molette", "Tourner l'objet tenu"));
            Keys(columns, "Au volant", (input.MoveKeyNames, "Conduire"), ("Espace", "Frein à main"), (input.SecondaryKeyName, "Klaxon"), (input.ViewKeyName, "Vue du conducteur"), (input.InteractKeyName, "Descendre"));
            Keys(columns, "Menus", (input.TabletKeyName, "Ouvrir la tablette"), (input.FriendsKeyName, "Jouer en ligne, tchat"), ("Échap", "Fermer un menu, mettre en pause"));
        }

        private static void Keys(VisualElement parent, string title, params (string Key, string Action)[] keys)
        {
            VisualElement group = parent.Box("commandes__groupe");
            group.Text(title, "commandes__titre");
            foreach ((string key, string action) in keys)
            {
                VisualElement line = group.Box("commandes__ligne");
                line.Text(key, "touche");
                line.Text(action, "commandes__action");
            }
        }
    }
}
