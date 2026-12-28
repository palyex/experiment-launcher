using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Personnaliser : on essaie un style sur son vrai local, filmé en direct, puis on l'achète.</summary>
    internal sealed class StyleApp : DesktopApp
    {
        private sealed class Section
        {
            public string Title;
            public StyleTarget? Target;
            public string Icon;
            public string Group;
            public bool IsTheme;
        }

        private static readonly Section[] Sections =
        {
            new Section { Title = "Ordinateur", Target = StyleTarget.Computer, Icon = "monitor", Group = "Votre bureau" },
            new Section { Title = "Lumière du bureau", Target = StyleTarget.DeskLight, Icon = "lightbulb" },
            new Section { Title = "Chaise", Target = StyleTarget.Chair, Icon = "armchair" },
            new Section { Title = "Fond d'écran", Icon = "image" },
            new Section { Title = "Thème du PC", Icon = "moon", IsTheme = true },
            new Section { Title = "Murs", Target = StyleTarget.Walls, Icon = "paint-roller", Group = "Intérieur" },
            new Section { Title = "Sol", Target = StyleTarget.Floor, Icon = "grid-2x2" },
            new Section { Title = "Façade", Target = StyleTarget.Facade, Icon = "brick-wall", Group = "Extérieur" },
            new Section { Title = "Porte et volets", Target = StyleTarget.Door, Icon = "door-closed" },
            new Section { Title = "Guirlande", Target = StyleTarget.FacadeLights, Icon = "party-popper" }
        };

        private readonly List<Button> _tabs = new List<Button>();
        private Section _section = Sections[0];
        private StyleDefinition _chosen;
        private VisualElement _screen;
        private VisualElement _choices;
        private VisualElement _foot;
        private VisualElement _page;
        private Label _hint;

        public override string Id => "style";
        public override string Title => "Personnaliser";
        public override Vector2 Size => new Vector2(1240f, 860f);

        private PlayerSpaceView Space => Context.Game.Space;

        protected override void Build(VisualElement body)
        {
            _tabs.Clear();
            _section = Sections[0];
            body.AddToClassList("perso");
            VisualElement menu = body.Box("perso__menu");
            foreach (Section section in Sections)
            {
                if (section.Group != null) menu.Text(section.Group, "perso__groupe");
                Button tab = menu.IconButton(section.Icon, section.Title, "rayon perso__rayon", () => Open(section)).Named($"perso-{(section.Target.HasValue ? section.Target.ToString() : section.IsTheme ? "Theme" : "Wallpaper")}");
                _tabs.Add(tab);
            }
            _page = body.Box("perso__page");
            _screen = _page.Box("perso__apercu");
            _hint = _screen.Text("", "perso__indication");
            _choices = _page.Box("perso__choix");
            _foot = _page.Box("perso__pied");
            _chosen = Current;
        }

        private StyleDefinition Current => _section.Target is StyleTarget target ? Profile.Style.Current(target) : null;

        private void Open(Section section)
        {
            Space.Style.StopTrying();
            _section = section;
            _chosen = Current;
            Refresh();
        }

        public override void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].EnableInClassList("rayon--actif", Sections[i] == _section);
            _choices.Clear();
            if (_section.Target is StyleTarget target)
            {
                _screen.style.backgroundImage = Background.FromRenderTexture(Space.Preview.Show(target));
                _hint.text = target == StyleTarget.Computer || target == StyleTarget.DeskLight || target == StyleTarget.Chair || target == StyleTarget.Walls || target == StyleTarget.Floor ? $"{Space.DisplayName}, en direct" : "Votre façade, en direct";
                ShowChoice(target, null);
                foreach (StyleDefinition style in StyleCatalog.All.Where(style => style.Target == target)) ShowChoice(target, style);
            }
            else if (_section.IsTheme) ShowThemes();
            else ShowWallpapers();
            ShowFoot();
        }

        public override void RefreshMoney() => ShowFoot();

        public override void Tick()
        {
            if (_section.Target is StyleTarget target) Space.Preview.Show(target); // la caméra s'éteint quand la fenêtre est cachée
        }

        /// <summary>Le joueur ne regarde plus : l'aspect vraiment posé revient et la caméra s'éteint.</summary>
        public override void Hide()
        {
            Space.Style.StopTrying();
            Space.Preview.Hide();
            _chosen = Current;
        }

        private void ShowChoice(StyleTarget target, StyleDefinition style)
        {
            Button choice = _choices.Button("", "style", () =>
            {
                _chosen = style;
                Space.Style.Try(target, style);
                Refresh();
            }).Named(style != null ? $"style-{style.Id}" : "style-origine");
            choice.EnableInClassList("style--choisi", style == _chosen);
            VisualElement swatch = choice.Box("style__echantillon");
            swatch.pickingMode = PickingMode.Ignore;
            if (style == null) swatch.Icon("rotate-ccw", "style__origine");
            else
            {
                StyleLibrary.Look look = Context.Art.Styles.Find(style.Id);
                if (look.texture != null)
                {
                    swatch.style.backgroundImage = look.texture;
                    swatch.style.unityBackgroundImageTintColor = look.color;
                }
                else swatch.style.backgroundColor = look.color;
            }
            choice.Text(style?.Name ?? "D'origine", "style__nom");
            bool isPlaced = Profile.Style.Current(target) == style;
            choice.Text(isPlaced ? "Posé" : style == null || Profile.Style.Owns(style) ? "À vous" : style.RequiredLevel > Profile.Progress.Level ? $"Niveau {style.RequiredLevel}" : Profile.Progress.Local(style.Price).ToString(),
                isPlaced ? "style__etat style__etat--pose" : "style__etat");
        }

        private void ShowWallpapers()
        {
            Space.Preview.Hide();
            LocalPreferences preferences = Context.Game.Preferences;
            int current = Mathf.Clamp(preferences.Wallpaper, 0, Context.Art.WallpaperCount - 1);
            _screen.style.backgroundImage = Context.Art.Wallpaper(current);
            _hint.text = "Le fond de votre bureau, gratuit";
            for (int i = 0; i < Context.Art.WallpaperCount; i++)
            {
                int index = i;
                Button choice = _choices.Button("", "fond", () =>
                {
                    preferences.Wallpaper = index;
                    Context.ShowWallpaper();
                    Refresh();
                }).Named($"fond-{i}");
                choice.style.backgroundImage = Context.Art.Wallpaper(i);
                choice.EnableInClassList("fond--choisi", i == current);
            }
        }

        /// <summary>Chaque thème se montre par une petite fenêtre à ses couleurs.</summary>
        private void ShowThemes()
        {
            Space.Preview.Hide();
            LocalPreferences preferences = Context.Game.Preferences;
            _screen.style.backgroundImage = Context.Art.Wallpaper(preferences.Wallpaper);
            _hint.text = "Les couleurs de vos applications, gratuites";
            for (int i = 0; i < DesktopThemes.Count; i++)
            {
                var theme = (DesktopTheme)i;
                Button choice = _choices.Button("", "style", () =>
                {
                    preferences.Theme = theme;
                    Refresh();
                }).Named($"theme-{i}");
                choice.EnableInClassList("style--choisi", theme == preferences.Theme);
                VisualElement window = choice.Box("style__echantillon apercu-theme");
                window.pickingMode = PickingMode.Ignore;
                DesktopThemes.Dress(window, theme);
                window.Box("apercu-theme__barre");
                VisualElement page = window.Box("apercu-theme__page");
                page.Box("apercu-theme__menu");
                VisualElement lines = page.Box("apercu-theme__lignes");
                lines.Box("apercu-theme__titre");
                lines.Box("apercu-theme__carte");
                choice.Text(DesktopThemes.Name(theme), "style__nom");
                choice.Text(theme == preferences.Theme ? "Choisi" : "À vous", theme == preferences.Theme ? "style__etat style__etat--pose" : "style__etat");
            }
        }

        private void ShowFoot()
        {
            _foot.Clear();
            if (!(_section.Target is StyleTarget target))
            {
                _foot.Text("Il s'applique tout de suite, sur l'ordinateur et la tablette.", "perso__note");
                return;
            }
            if (_chosen == Current)
            {
                _foot.Text(_chosen == null ? "C'est l'aspect d'origine. Choisissez un style pour l'essayer." : $"{_chosen.Name} : déjà posé chez vous.", "perso__note");
                return;
            }
            if (_chosen == null || Profile.Style.Owns(_chosen))
            {
                _foot.Text("Vous l'avez déjà : le poser ne coûte rien.", "perso__note");
                string id = _chosen?.Id;
                _foot.Button("Poser", "bouton bouton--principal bouton--grand", () => Context.Send(new ApplyStyleCommand(target, id))).Named("style-poser");
                return;
            }
            CommandResult result = Profile.Style.CanBuy(_chosen);
            _foot.Text(result.IsAccepted ? "Vous le regardez à l'essai. Une fois acheté, il est à vous pour toujours, même après un déménagement."
                : result.Reason == RejectionReason.NotEnoughMoney ? $"Il vous manque {Profile.Progress.Local(_chosen.Price) - Profile.Wallet.Balance}." : $"Il faut le niveau {_chosen.RequiredLevel}.", "perso__note");
            _foot.Text(Profile.Progress.Local(_chosen.Price).ToString(), "perso__prix");
            string chosen = _chosen.Id;
            _foot.Button("Acheter et poser", "bouton bouton--principal bouton--grand", () => Context.Send(new BuyStyleCommand(chosen))).Named("style-acheter").SetEnabled(result.IsAccepted);
        }
    }
}
