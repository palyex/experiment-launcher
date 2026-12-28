using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Paramètres du jeu, rangés par onglets. Le menu Échap et l'application Réglages montrent la même page, chacun à ses couleurs.</summary>
    internal sealed class SettingsView
    {
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
        private static readonly int[] FrameLimits = { 30, 60, 90, 120, 144, 240, 0 }, Scales = { 80, 90, 100, 110, 120 };
        private static readonly string[] Qualities = { "Légère", "Moyenne", "Haute", "Ultra" };

        private readonly LocalPreferences _preferences;
        private readonly string _prefix;
        private readonly VisualElement _tabs, _pages;
        private readonly List<(Button Tab, VisualElement Page)> _sections = new List<(Button, VisualElement)>();
        private readonly List<Action> _refresh = new List<Action>();

        /// <param name="prefix">Début du nom de chaque réglage, pour que deux pages ne se confondent pas.</param>
        public SettingsView(VisualElement parent, LocalPreferences preferences, string prefix)
        {
            _preferences = preferences;
            _prefix = prefix;
            VisualElement root = parent.Box("parametres");
            _tabs = root.Box("parametres__onglets");
            _pages = root.Box("parametres__pages");
            BuildImage(Section("monitor-cog", "Image"));
            BuildSound(Section("volume-2", "Son"));
            BuildMouse(Section("mouse", "Souris"));
            BuildInterface(Section("layers", "Interface"));
            Show(0);
        }

        /// <summary>Relit ce qui a pu changer ailleurs : une autre page de réglages, ou la fenêtre du jeu.</summary>
        public void Refresh()
        {
            foreach (Action refresh in _refresh) refresh();
        }

        private void BuildImage(VisualElement page)
        {
            Choice(page, "qualite", "Qualité", "Baissez-la d'un cran si le jeu manque de fluidité.", Qualities.Length, () => (int)_preferences.Quality, index => _preferences.Quality = (ImageQuality)index, index => Qualities[index]);
            Switch(page, "lumiere", "Lumière volumétrique", "Rayons du soleil et halos des lampes.", () => _preferences.HasVolumetricLight, value => _preferences.HasVolumetricLight = value);
            Slide(page, "champ", "Champ de vision", "Plus il est large, plus on voit sur les côtés.", LocalPreferences.MinFieldOfView, LocalPreferences.MaxFieldOfView,
                () => _preferences.FieldOfView, value => _preferences.FieldOfView = Mathf.Round(value), value => $"{Mathf.RoundToInt(value)}°");
            Switch(page, "plein-ecran", "Plein écran", null, () => DisplaySettings.IsFullScreen, value => DisplaySettings.IsFullScreen = value);
            IReadOnlyList<Vector2Int> sizes = DisplaySettings.Sizes();
            Choice(page, "definition", "Définition", null, sizes.Count, () => Mathf.Max(0, sizes.ToList().IndexOf(new Vector2Int(Screen.width, Screen.height))),
                index => DisplaySettings.Resize(sizes[index]), index => $"{sizes[index].x} × {sizes[index].y}");
            Switch(page, "synchro", "Synchronisation verticale", "Supprime les images coupées en deux.", () => _preferences.HasVerticalSync, value => _preferences.HasVerticalSync = value);
            VisualElement limit = Choice(page, "images", "Images par seconde", "Au plus, sans la synchronisation verticale.", FrameLimits.Length, () => Mathf.Max(0, Array.IndexOf(FrameLimits, _preferences.FrameLimit)),
                index => _preferences.FrameLimit = FrameLimits[index], index => FrameLimits[index] == 0 ? "Sans limite" : FrameLimits[index].ToString());
            void Lock() => limit.SetEnabled(!_preferences.HasVerticalSync);
            _refresh.Add(Lock);
            Lock();
        }

        private void BuildSound(VisualElement page)
        {
            Volume(page, "volume", "Volume général", null, () => _preferences.Volume, value => _preferences.Volume = value);
            Volume(page, "effets", "Effets", "Vis, clips, cartons, pas et boutons.", () => _preferences.Effects, value => _preferences.Effects = value);
            Volume(page, "machines", "PC et moteurs", "Souffle des ventilateurs, serveurs et véhicules.", () => _preferences.Machines, value => _preferences.Machines = value);
            Volume(page, "ambiance", "Ambiance", "Oiseaux, vent, pluie et orage.", () => _preferences.Ambience, value => _preferences.Ambience = value);
        }

        private void BuildMouse(VisualElement page)
        {
            Slide(page, "sensibilite", "Sensibilité", "Vitesse du regard, à pied comme au volant.", LocalPreferences.MinSensitivity, LocalPreferences.MaxSensitivity,
                () => _preferences.MouseSensitivity, value => _preferences.MouseSensitivity = value, value => value.ToString("0.0", French));
            Switch(page, "inverser", "Inverser haut et bas", "Pousser la souris en avant fait regarder en bas.", () => _preferences.IsMouseInverted, value => _preferences.IsMouseInverted = value);
        }

        private void BuildInterface(VisualElement page)
        {
            Choice(page, "theme", "Couleurs du PC du jeu", "Trois thèmes sombres et un clair.", DesktopThemes.Count, () => (int)_preferences.Theme, index => _preferences.Theme = (DesktopTheme)index, index => DesktopThemes.Name((DesktopTheme)index));
            Choice(page, "taille", "Taille de l'interface", "Textes, boutons et fenêtres.", Scales.Length, () => Mathf.Max(0, Array.IndexOf(Scales, _preferences.InterfaceScale)),
                index => _preferences.InterfaceScale = Scales[index], index => $"{Scales[index]} %");
            Switch(page, "voir-objectif", "Afficher l'objectif", "Le prochain pas à faire, en bas à gauche.", () => _preferences.ShowsObjective, value => _preferences.ShowsObjective = value);
            Switch(page, "voir-touches", "Afficher les touches", "Tablette, amis et menu, en bas à droite.", () => _preferences.ShowsKeys, value => _preferences.ShowsKeys = value);
        }

        private VisualElement Section(string icon, string title)
        {
            int index = _sections.Count;
            Button tab = _tabs.IconButton(icon, title, "parametres__onglet", () => Show(index)).Named($"{_prefix}onglet-{index}");
            VisualElement page = _pages.Box("parametres__page");
            _sections.Add((tab, page));
            return page;
        }

        private void Show(int index)
        {
            for (int i = 0; i < _sections.Count; i++)
            {
                _sections[i].Page.Show(i == index);
                _sections[i].Tab.EnableInClassList("parametres__onglet--actif", i == index);
            }
        }

        private static VisualElement Line(VisualElement page, string title, string help)
        {
            VisualElement line = page.Box("option"), words = line.Box("option__mots");
            words.Text(title, "option__nom");
            if (help != null) words.Text(help, "option__aide");
            return line;
        }

        private void Slide(VisualElement page, string name, string title, string help, float low, float high, Func<float> read, Action<float> write, Func<float, string> say)
        {
            VisualElement line = Line(page, title, help);
            var slider = new Slider(low, high) { name = _prefix + name };
            slider.AddToClassList("glissiere");
            line.Add(slider);
            VisualElement full = new VisualElement { pickingMode = PickingMode.Ignore }.With("glissiere__plein");
            slider.Q(className: "unity-base-slider__tracker").Add(full);
            Label value = line.Text("", "option__valeur");
            value.name = $"{_prefix}{name}-valeur";
            void Show()
            {
                slider.SetValueWithoutNotify(read());
                full.Fill(Mathf.InverseLerp(low, high, read()));
                value.text = say(read());
            }
            slider.RegisterValueChangedCallback(change =>
            {
                write(change.newValue);
                Show();
            });
            _refresh.Add(Show);
            Show();
        }

        private void Volume(VisualElement page, string name, string title, string help, Func<float> read, Action<float> write) =>
            Slide(page, name, title, help, 0f, 1f, read, write, value => $"{Mathf.RoundToInt(value * 100f)} %");

        private void Switch(VisualElement page, string name, string title, string help, Func<bool> read, Action<bool> write)
        {
            VisualElement line = Line(page, title, help);
            Button toggle = null;
            void Show() => toggle.EnableInClassList("bascule--allumee", read());
            toggle = line.Button("", "bascule", () =>
            {
                write(!read());
                Refresh();
            }).Named(_prefix + name);
            toggle.Box("bascule__bouton").pickingMode = PickingMode.Ignore;
            _refresh.Add(Show);
            Show();
        }

        private VisualElement Choice(VisualElement page, string name, string title, string help, int count, Func<int> read, Action<int> write, Func<int, string> say)
        {
            VisualElement line = Line(page, title, help), choice = line.Box("selecteur").Named(_prefix + name);
            Button before = null, after = null;
            Label value = null;
            void Show()
            {
                int index = Mathf.Clamp(read(), 0, count - 1);
                value.text = say(index);
                before.SetEnabled(index > 0);
                after.SetEnabled(index < count - 1);
            }
            void Step(int by)
            {
                int index = Mathf.Clamp(read() + by, 0, count - 1);
                write(index);
                Refresh();
                // La fenêtre ne change de taille qu'à l'image suivante : on montre déjà le choix.
                value.text = say(index);
                line.schedule.Execute(Show).ExecuteLater(250);
            }
            before = choice.IconButton("chevron-left", "", "selecteur__fleche", () => Step(-1)).Named($"{_prefix}{name}-moins");
            value = choice.Text("", "selecteur__valeur");
            after = choice.IconButton("chevron-right", "", "selecteur__fleche", () => Step(1)).Named($"{_prefix}{name}-plus");
            _refresh.Add(Show);
            Show();
            return line;
        }
    }
}
