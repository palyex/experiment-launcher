using System;
using System.Collections.Generic;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Bureau d'un ordinateur ou de la tablette, en plein écran : icônes à double-cliquer, fenêtres et barre des tâches.
    /// Les fenêtres restent ouvertes quand le joueur quitte l'écran, comme sur un vrai ordinateur.
    /// </summary>
    internal sealed class DesktopView
    {
        private const long TickMs = 250;
        private const long NoticeMs = 4000;
        private const float TaskbarHeight = 72f;

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly DesktopContext _context;
        private readonly VisualElement _panel;
        private readonly VisualElement _desk;
        private readonly VisualElement _tasks;
        private readonly Label _machine;
        private readonly Label _compute;
        private readonly Label _money;
        private readonly Button _energy;
        private readonly Label _watts;
        private readonly Action _close;
        private readonly Label _clock;
        private readonly VisualElement _weather;
        /// <summary>Applications du bureau, rangées par usage.</summary>
        private readonly (string Title, DesktopApp[] Apps)[] _groups =
        {
            ("Construire", new DesktopApp[] { new ShopApp(), new LabApp(), new ClientsApp(), new StaffApp(), new MarketApp() }),
            ("Gérer", new DesktopApp[] { new PropertyApp(), new RegionApp(), new EnergyApp(), new BankApp(), new StyleApp(), new CarpenterApp(), new GarageApp(), new AccessApp(), new BonusApp() }),
            ("Ordinateur", new DesktopApp[] { new MapApp(), new MonitorApp(), new TerminalApp(), new GuideApp(), new SettingsApp() })
        };
        private readonly List<DesktopApp> _apps = new List<DesktopApp>();
        private readonly Dictionary<string, Button> _icons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> _taskButtons = new Dictionary<string, Button>();
        private readonly List<AppWindow> _windows = new List<AppWindow>(); // la dernière est au premier plan
        private readonly DesktopWidgets _widgets;
        private readonly Label _hint;
        private readonly Label _notice;
        private readonly IVisualElementScheduledItem _hideNotice;
        private GameScreen _machineScreen;

        public DesktopView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _game = game;
            _close = close;
            _profile = profile;
            _context = new DesktopContext(game, profile, art, OpenApp, ShowWallpaper);
            _panel = root.Q("bureau");
            _desk = _panel.Box("bureau__plan");
            VisualElement icons = _desk.Box("bureau__icones");
            _desk.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (!(evt.target is Button)) SelectIcon(null);
            });

            _widgets = new DesktopWidgets(_desk, _context);
            _notice = _desk.Text("", "bureau__avis").Named("bureau-avis");
            _notice.pickingMode = PickingMode.Ignore;
            _hideNotice = _notice.schedule.Execute(() => _notice.RemoveFromClassList("bureau__avis--visible"));
            _hideNotice.Pause();

            VisualElement bar = _panel.Box("taches");
            _tasks = bar.Box("taches__apps");
            foreach ((string title, DesktopApp[] apps) in _groups)
            {
                if (_apps.Count > 0) _tasks.Box("taches__separation");
                VisualElement group = icons.Box("bureau__groupe");
                group.Text(title, "bureau__rayon");
                VisualElement row = group.Box("bureau__rangee");
                foreach (DesktopApp app in apps) AddIcons(row, app);
                _apps.AddRange(apps);
            }
            _hint = icons.Text("Boutique, Atelier IA, logements et autres applications : sur l'ordinateur de votre bureau.", "bureau__rappel").Named("tablette-rappel");
            VisualElement status = bar.Box("taches__etat");
            _machine = status.Text("", "taches__machine");
            _compute = status.Text("", "taches__puce").Named("bureau-puissance");
            _energy = status.IconButton("zap", " ", "taches__energie", () => OpenApp("energie")).Named("bureau-energie");
            _watts = _energy.Q<Label>();
            _money = status.Text("", "taches__argent").Named("bureau-argent");
            _weather = status.Box("taches__meteo");
            _clock = status.Text("", "taches__heure").Named("bureau-heure");
            bar.IconButton("log-out", "Quitter", "taches__quitter", close).Named("bureau-quitter");

            ShowWallpaper();
            ShowTheme();
            game.Preferences.Changed += ShowTheme;
            game.Gateway.MoneyChanged += OnMoneyChanged;
            game.Gateway.DeviceChanged += OnDeviceChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Gateway.LabChanged += OnLabChanged;
            game.Gateway.EnergyChanged += OnEnergyChanged;
            game.Gateway.ProgressChanged += OnProgressChanged;
            game.Gateway.ClientsChanged += OnClientsChanged;
            game.Gateway.MarketChanged += OnMarketChanged;
            game.Gateway.StaffChanged += OnStaffChanged;
            game.Gateway.ShowcaseChanged += OnShowcaseChanged;
            game.Gateway.StyleChanged += OnStyleChanged;
            game.Gateway.LookChanged += OnLookChanged;
            game.Gateway.AccessChanged += OnAccessChanged;
            _panel.schedule.Execute(Tick).Every(TickMs);
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _game.Preferences.Changed -= ShowTheme;
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
            _game.Gateway.DeviceChanged -= OnDeviceChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.LabChanged -= OnLabChanged;
            _game.Gateway.EnergyChanged -= OnEnergyChanged;
            _game.Gateway.ProgressChanged -= OnProgressChanged;
            _game.Gateway.ClientsChanged -= OnClientsChanged;
            _game.Gateway.MarketChanged -= OnMarketChanged;
            _game.Gateway.StaffChanged -= OnStaffChanged;
            _game.Gateway.ShowcaseChanged -= OnShowcaseChanged;
            _game.Gateway.StyleChanged -= OnStyleChanged;
            _game.Gateway.LookChanged -= OnLookChanged;
            _game.Gateway.AccessChanged -= OnAccessChanged;
        }

        /// <summary>Choisit l'appareil que le joueur utilise : le vieil ordinateur ou la tablette. La tablette n'a que les applications utiles en déplacement.</summary>
        public void SelectMachine(GameScreen machine)
        {
            _machineScreen = machine;
            _panel.EnableInClassList("bureau--tablette", machine == GameScreen.Tablet);
            foreach ((string _, DesktopApp[] apps) in _groups)
            {
                foreach (DesktopApp app in apps)
                {
                    _icons[app.Id].style.display = Shown(CanOpen(app));
                    _taskButtons[app.Id].style.display = Shown(CanOpen(app));
                }
                _icons[apps[0].Id].parent.parent.style.display = Shown(Array.Exists(apps, CanOpen));
            }
            _hint.style.display = Shown(machine == GameScreen.Tablet);
            _notice.RemoveFromClassList("bureau__avis--visible");
            foreach (AppWindow window in _windows.FindAll(window => window.IsVisible && !CanOpen(window.App))) Minimize(window);
        }

        public void SetOpen(bool open)
        {
            if (IsOpen && !open)
                foreach (AppWindow window in _windows) if (window.IsVisible) window.App.Hide();
            IsOpen = open;
            _panel.EnableInClassList("bureau--visible", open);
            if (open) Refresh();
        }

        public void OpenApp(string id)
        {
            DesktopApp app = _apps.Find(candidate => candidate.Id == id);
            if (app == null) return;
            if (!CanOpen(app))
            {
                Warn($"« {app.Title} » s'ouvre sur l'ordinateur de votre bureau.");
                return;
            }
            AppWindow window = _windows.Find(candidate => candidate.App == app);
            if (window == null)
            {
                window = new AppWindow(_desk, app, FirstPlace(app.Size), Focus, Minimize, Close);
                _windows.Add(window);
                app.Start(_context, window.Body);
            }
            window.SetVisible(true);
            app.Refresh();
            Focus(window);
        }

        private bool CanOpen(DesktopApp app) => _machineScreen != GameScreen.Tablet || app.IsOnTablet;

        private static DisplayStyle Shown(bool shown) => shown ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Message bref, au-dessus des fenêtres.</summary>
        private void Warn(string message)
        {
            _notice.text = message;
            _notice.BringToFront();
            _notice.AddToClassList("bureau__avis--visible");
            _hideNotice.ExecuteLater(NoticeMs);
        }

        private void AddIcons(VisualElement icons, DesktopApp app)
        {
            Button icon = icons.Button("", "icone", null).Named($"icone-{app.Id}");
            icon.Box("icone__image app--" + app.Id).pickingMode = PickingMode.Ignore;
            icon.Text(app.Title, "icone__nom");
            icon.RegisterCallback<ClickEvent>(evt =>
            {
                SelectIcon(app.Id);
                if (evt.clickCount == 2) OpenApp(app.Id);
            });
            icon.RegisterCallback<NavigationSubmitEvent>(_ => OpenApp(app.Id)); // touche Entrée
            _icons.Add(app.Id, icon);

            Button task = _tasks.Button("", "tache", () => OnTaskClicked(app.Id)).Named($"tache-{app.Id}");
            task.tooltip = app.Title;
            task.Box("tache__image app--" + app.Id).pickingMode = PickingMode.Ignore;
            task.Box("tache__trait").pickingMode = PickingMode.Ignore;
            _taskButtons.Add(app.Id, task);
        }

        private void SelectIcon(string id)
        {
            foreach (KeyValuePair<string, Button> icon in _icons) icon.Value.EnableInClassList("icone--choisie", icon.Key == id);
        }

        /// <summary>Dans la barre des tâches : ouvre, ramène devant, ou réduit si elle y est déjà.</summary>
        private void OnTaskClicked(string id)
        {
            AppWindow window = _windows.Find(candidate => candidate.App.Id == id);
            if (window != null && window.IsVisible && window == Front) Minimize(window);
            else OpenApp(id);
        }

        private bool IsMachineRunning => _machineScreen == GameScreen.Tablet || _profile.Space.TryGetDevice(PlayerProfile.PersonalComputerId, out DeviceState state) && state.IsRunning;

        private AppWindow Front => _windows.FindLast(window => window.IsVisible);

        /// <summary>Au centre, un peu décalée si d'autres fenêtres sont ouvertes.</summary>
        private Rect FirstPlace(Vector2 size)
        {
            Vector2 desk = _panel.panel.visualTree.layout.size - new Vector2(0f, TaskbarHeight);
            size = Vector2.Min(size, desk - new Vector2(40f, 30f));
            Vector2 shift = Vector2.one * (_windows.Count % 4) * 34f;
            Vector2 position = Vector2.Min((desk - size) / 2f + shift, desk - size);
            return new Rect(Mathf.Round(position.x), Mathf.Round(position.y), size.x, size.y);
        }

        private void Focus(AppWindow window)
        {
            if (Front != window || !window.Element.ClassListContains("fenetre--devant"))
            {
                _windows.Remove(window);
                _windows.Add(window);
                window.Element.BringToFront();
                window.App.Focus();
            }
            ShowTasks();
        }

        private void Minimize(AppWindow window)
        {
            window.SetVisible(false);
            window.App.Hide();
            ShowTasks();
        }

        private void Close(AppWindow window)
        {
            if (window.IsVisible) window.App.Hide();
            _windows.Remove(window);
            window.Element.RemoveFromHierarchy();
            ShowTasks();
        }

        private void ShowTasks()
        {
            AppWindow front = Front;
            foreach (AppWindow window in _windows) window.Element.EnableInClassList("fenetre--devant", window == front);
            foreach (KeyValuePair<string, Button> task in _taskButtons)
            {
                task.Value.EnableInClassList("tache--ouverte", _windows.Exists(window => window.App.Id == task.Key));
                task.Value.EnableInClassList("tache--devant", front != null && front.App.Id == task.Key);
            }
        }

        private void ShowTheme() => DesktopThemes.Dress(_panel, _game.Preferences.Theme);
        private void ShowWallpaper() => _panel.style.backgroundImage = _context.Art.Wallpaper(_game.Preferences.Wallpaper);

        // L'argent bouge chaque seconde : on ne refait que les montants, sinon un bouton changerait sous le clic.
        private void OnMoneyChanged(MoneyChanged change)
        {
            if (!IsOpen) return;
            ShowMoney();
            foreach (AppWindow window in _windows) if (window.IsVisible) window.App.RefreshMoney();
        }

        private void OnDeviceChanged(DeviceChanged change) => Refresh();
        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Change == HardwareChange.Ordered && change.By == _game.Gateway.LocalPlayer)
                foreach (AppWindow window in _windows) window.App.OnOrdered();
            Refresh();
        }

        private void OnAccessChanged(AccessChanged change) => Refresh();
        private void OnLabChanged(LabChanged change) => Refresh();
        private void OnEnergyChanged(EnergyChanged change) => Refresh();
        private void OnClientsChanged(ClientsChanged change) => Refresh();
        private void OnMarketChanged(MarketChanged change) => Refresh();
        private void OnStaffChanged(StaffChanged change) => Refresh();
        private void OnShowcaseChanged(ShowcaseChanged change) => Refresh();
        private void OnStyleChanged(StyleChanged change) => Refresh();
        private void OnLookChanged(LookChanged change) => Refresh();
        private void OnProgressChanged(ProgressChanged change)
        {
            if (change.LevelUp) Refresh();
        }

        private void ShowMoney() => _money.text = _profile.Wallet.Balance.ToString();

        private void Refresh()
        {
            if (!IsOpen) return;
            if (!IsMachineRunning) // coupure de courant ou surchauffe : l'écran s'éteint devant le joueur
            {
                _close();
                return;
            }
            _machine.text = _machineScreen == GameScreen.Tablet ? "Tablette" : "Vieil ordinateur";
            ShowMoney();
            foreach (AppWindow window in _windows.ToArray()) if (window.IsVisible) window.App.Refresh();
            Tick();
        }

        private void Tick()
        {
            if (!IsOpen) return;
            _compute.text = HardwareTexts.Compute(_profile.Compute);
            _watts.text = EnergyTexts.Watts(_profile.Energy.WattsUsed);
            _energy.EnableInClassList("taches__energie--alerte", _profile.Energy.IsOverloaded || _profile.Energy.ComputerSpeed < 1);
            _clock.text = WorldTexts.Hour(_game.Gateway.World);
            WorldTexts.ShowIcon(_weather, _game.Gateway.World, WorldTexts.IsCold(_profile));
            _widgets.Tick();
            foreach (AppWindow window in _windows) if (window.IsVisible) window.App.Tick();
        }
    }
}
