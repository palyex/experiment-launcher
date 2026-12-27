using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Écran de montage. La prochaine étape est toujours proposée en bas : un clic par pièce, un clic par câble.
    /// À droite, la fiche dit ce qui est monté, ce qui manque et permet de changer d'avis.
    /// </summary>
    internal sealed class AssemblyView
    {
        private const long AutomaticStepMs = 120;

        private readonly LocalGame _game;
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly VisualElement _panel;
        private readonly Label _step;
        private readonly Label _hint;
        private readonly VisualElement _tray;
        private readonly VisualElement _parts;
        private readonly Label _state;
        private readonly Label _watts;
        private readonly VisualElement _wattsGauge;
        private readonly Label _compute;
        private readonly Label _memory;
        private readonly VisualElement _faults;
        private readonly Button _automatic;
        private readonly HashSet<ComponentCategory> _skipped = new HashSet<ComponentCategory>();

        private ComponentCategory? _chosen;
        private bool _isAutomatic;

        public AssemblyView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _game = game;
            _gateway = game.Gateway;
            _profile = profile;
            _art = art;
            _panel = root.Q("montage");

            VisualElement header = _panel.Box("montage__entete");
            header.IconButton("arrow-left", "Quitter l'établi", "bouton bouton--sombre", close).Named("montage-quitter");

            VisualElement sheet = _panel.Box("fiche").Named("fiche");
            VisualElement title = sheet.Box("fiche__entete");
            title.Text("Votre PC", "fiche__titre");
            _state = title.Text("", "fiche__etat").Named("fiche-etat");
            _parts = sheet.Box("fiche__pieces");
            VisualElement numbers = sheet.Box("fiche__chiffres");
            _compute = Number(numbers, "Puissance");
            _memory = Number(numbers, "Mémoire IA");
            VisualElement power = sheet.Box("fiche__courant");
            power.Text("Alimentation", "fiche__detail");
            _watts = power.Text("", "fiche__detail");
            _wattsGauge = sheet.Gauge("fiche__jauge");
            _faults = sheet.Box("fiche__alertes").Named("fiche-alertes");

            VisualElement dock = _panel.Box("plateau");
            VisualElement line = dock.Box("plateau__ligne");
            VisualElement texts = line.Box("plateau__textes");
            _step = texts.Text("", "plateau__etape").Named("montage-etape");
            _hint = texts.Text("", "plateau__aide").Named("montage-aide");
            _automatic = line.IconButton("wand-sparkles", "Tout monter", "bouton bouton--sombre", () => _isAutomatic = true).Named("montage-auto");
            _tray = dock.Box("plateau__cartes").Named("montage-cartes");

            _gateway.HardwareChanged += OnHardwareChanged;
            _panel.schedule.Execute(AutomaticStep).Every(AutomaticStepMs);
        }

        public bool IsOpen { get; private set; }

        public void Dispose() => _gateway.HardwareChanged -= OnHardwareChanged;

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            _isAutomatic = false;
            _chosen = null;
            _skipped.Clear();
            _panel.EnableInClassList("montage--visible", open);
            if (open) _game.Space.Workbench.Camera.Open(_game.Player.ViewCamera);
            else _game.Space.Workbench.Camera.Close();
            if (open) Refresh();
        }

        private static Label Number(VisualElement parent, string label)
        {
            VisualElement box = parent.Box("fiche__chiffre");
            Label value = box.Text("", "fiche__valeur");
            box.Text(label, "fiche__detail");
            return value;
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (!IsOpen || change.Owner != _gateway.LocalPlayer) return;
            if (change.Change == HardwareChange.Installed || change.Change == HardwareChange.Removed) _chosen = null;
            if (change.Change == HardwareChange.Removed)
            {
                _chosen = change.Item.Product.Category;
                _isAutomatic = false; // le joueur reprend la main
            }
            Refresh();
        }

        /// <summary>Catégorie à monter maintenant, ou null quand il ne reste que les câbles et le démarrage.</summary>
        private ComponentCategory? NextPart()
        {
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            if (_chosen != null && hardware.Computer.Installed(_chosen.Value) == null) return _chosen;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                if (hardware.Computer.Installed(category) != null || _skipped.Contains(category)) continue;
                if (!HardwareQueries.IsOptional(category)) return category;
                if (hardware.Stock(category).Any(item => hardware.Computer.CheckFit(item.Product) == RejectionReason.None)) return category;
            }
            return null;
        }

        private void Refresh()
        {
            IReadOnlyComputerBuild computer = _profile.Hardware.Computer;
            ShowSheet(computer);
            _tray.Clear();
            _automatic.Show(_profile.Hardware.HasBuiltComputer && !computer.IsRunning && AutomaticAction() != null);

            if (computer.IsRunning)
            {
                Say("Votre PC tourne", "Il est prêt à servir, et il accélère déjà vos entraînements.");
                Action("monitor", "Utiliser le PC", "bouton--principal", "montage-utiliser", () => _game.Screens.Open(GameScreen.WorkbenchDesktop));
                Action("power", "Arrêter le PC", "bouton--sombre", "montage-demarrer", () => _gateway.Send(new ToggleComputerCommand()));
            }
            else if (NextPart() is ComponentCategory category) ShowPartStep(category);
            else if (computer.NextCable is CableKind cable)
            {
                Say($"Branchez {HardwareTexts.Name(cable)}", "Il part de l'alimentation et se clipse dans sa prise.");
                Action("plug", "Brancher", "bouton--principal", "montage-brancher", () => _gateway.Send(new ConnectCableCommand()));
            }
            else
            {
                IReadOnlyList<RejectionReason> faults = computer.FindFaults();
                Say(faults.Count == 0 ? "Tout est en place" : "Il reste un problème", faults.Count == 0 ? "Refermez le panneau et mettez sous tension." : RejectionTexts.For(faults[0]));
                if (faults.Count == 0) Action("power", "Démarrer le PC", "bouton--principal", "montage-demarrer", () => _gateway.Send(new ToggleComputerCommand()));
            }
        }

        private void ShowPartStep(ComponentCategory category)
        {
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            IReadOnlyList<IReadOnlyHardwareItem> stock = hardware.Stock(category);
            Say(StepTitle(category), stock.Count > 0 ? StepHint(category) : "Vous n'en avez pas. Commandez-la dans la boutique de l'ordinateur.");
            foreach (IGrouping<string, IReadOnlyHardwareItem> group in stock.GroupBy(item => item.Product.Id))
            {
                IReadOnlyHardwareItem item = group.First();
                RejectionReason reason = hardware.Computer.CanInstall(item.Product).Reason;
                Button card = _tray.Button("", "carte", () => _gateway.Send(new InstallItemCommand(item.Id))).Named($"monter-{item.Product.Id}");
                card.EnableInClassList("carte--impossible", reason != RejectionReason.None);
                card.Photo(_art, item.Product, "carte__photo");
                VisualElement texts = card.Box("carte__textes");
                texts.pickingMode = PickingMode.Ignore;
                texts.Text(item.Product.Name + (group.Count() > 1 ? $" (x{group.Count()})" : ""), "carte__nom");
                texts.Text(reason == RejectionReason.None ? HardwareTexts.Specs(item.Product) : RejectionTexts.For(reason), "carte__detail");
            }
            if (HardwareQueries.IsOptional(category))
                _tray.Button("Passer", "bouton bouton--sombre plateau__passer", () =>
                {
                    _skipped.Add(category);
                    _chosen = null;
                    Refresh();
                }).Named("montage-passer");
        }

        private void Say(string step, string hint)
        {
            _step.text = step;
            _hint.text = hint;
        }

        private void Action(string icon, string text, string look, string name, Action action) =>
            _tray.IconButton(icon, text, $"bouton bouton--grand {look}", action).Named(name);

        private void ShowSheet(IReadOnlyComputerBuild computer)
        {
            IReadOnlyList<RejectionReason> faults = computer.FindFaults();
            _state.text = computer.IsRunning ? "En marche" : faults.Count == 0 ? "Prêt à démarrer" : "En montage";
            _state.EnableInClassList("fiche__etat--marche", computer.IsRunning || faults.Count == 0);

            _parts.Clear();
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                IReadOnlyHardwareItem part = computer.Installed(category);
                Button row = _parts.Button("", "ligne", () =>
                {
                    if (computer.Installed(category) != null || computer.IsRunning) return;
                    _chosen = category;
                    _skipped.Remove(category);
                    Refresh();
                }).Named($"fiche-{category}");
                row.EnableInClassList("ligne--choisie", part == null && !computer.IsRunning && NextPart() == category);
                row.EnableInClassList("ligne--montee", part != null);
                row.Icon(CategoryIcon(category), "ligne__ico");
                VisualElement texts = row.Box("ligne__textes");
                texts.pickingMode = PickingMode.Ignore;
                texts.Text(HardwareTexts.Name(category), "ligne__genre");
                texts.Text(part != null ? part.Product.Name : HardwareQueries.IsOptional(category) ? "Facultatif" : "À monter", "ligne__nom");
                if (part != null && !computer.IsRunning)
                    row.IconButton("x", null, "ligne__retirer", () => _gateway.Send(new RemoveComponentCommand(category))).Named($"retirer-{category}");
            }

            _compute.text = HardwareTexts.Compute(computer.Compute);
            _memory.text = $"{computer.AiMemory}\u00A0Go";
            int capacity = computer.Installed(ComponentCategory.PowerSupply)?.Product.Capacity ?? 0;
            _watts.text = capacity > 0 ? $"{computer.WattsUsed} sur {capacity}\u00A0W" : $"{computer.WattsUsed}\u00A0W demandés";
            _wattsGauge.Fill(capacity > 0 ? computer.WattsUsed / (double)capacity : 0);
            _wattsGauge.EnableInClassList("jauge__plein--alerte", computer.WattsUsed > capacity);
            _faults.Clear();
            foreach (RejectionReason fault in faults.Where(fault => !RejectionTexts.IsMissingPart(fault) && fault != RejectionReason.CableMissing))
                _faults.Text(RejectionTexts.For(fault), "fiche__alerte");
        }

        // ---------- Montage automatique ----------

        private void AutomaticStep()
        {
            if (!_isAutomatic || !IsOpen || _game.Space.Workbench.IsMoving) return;
            IGameCommand next = AutomaticAction();
            if (next == null) _isAutomatic = false;
            else _gateway.Send(next);
        }

        /// <summary>Meilleure pièce compatible de la prochaine catégorie, puis les câbles. Null quand il n'y a plus rien à faire.</summary>
        private IGameCommand AutomaticAction()
        {
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            if (hardware.Computer.IsRunning) return null;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
            {
                if (hardware.Computer.Installed(category) != null) continue;
                IReadOnlyHardwareItem item = hardware.Stock(category).FirstOrDefault(candidate => hardware.Computer.CanInstall(candidate.Product).IsAccepted);
                if (item != null) return new InstallItemCommand(item.Id);
            }
            return hardware.Computer.NextCable != null ? new ConnectCableCommand() : null;
        }

        // ---------- Textes ----------

        private static string StepTitle(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Posez le boîtier";
                case ComponentCategory.PowerSupply: return "Glissez l'alimentation";
                case ComponentCategory.Motherboard: return "Vissez la carte mère";
                case ComponentCategory.Processor: return "Posez le processeur";
                case ComponentCategory.Memory: return "Clipsez la mémoire";
                case ComponentCategory.Storage: return "Insérez le stockage";
                case ComponentCategory.Cooler: return "Fixez le refroidisseur";
                case ComponentCategory.GraphicsCard: return "Enfichez la carte graphique";
                default: return "Habillez les câbles";
            }
        }

        private static string StepHint(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "Tout le reste se fixe dedans. Il est couché, ouvert vers vous.";
                case ComponentCategory.PowerSupply: return "Elle se loge en bas du boîtier, prises vers l'intérieur.";
                case ComponentCategory.Motherboard: return "Elle s'aligne sur les entretoises et tient par quatre vis.";
                case ComponentCategory.Processor: return "Il se pose sans forcer sur son support, au centre de la carte.";
                case ComponentCategory.Memory: return "Un clic de chaque côté : la barrette est bien en place.";
                case ComponentCategory.Storage: return "Il se glisse à plat dans son petit connecteur.";
                case ComponentCategory.Cooler: return "Il recouvre le processeur et l'empêche de chauffer.";
                case ComponentCategory.GraphicsCard: return "C'est elle qui fait l'essentiel des calculs de vos IA.";
                default: return "Des gaines de couleur, pour le plaisir des yeux.";
            }
        }

        public static string CategoryIcon(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Case: return "box";
                case ComponentCategory.Motherboard: return "circuit-board";
                case ComponentCategory.Processor: return "cpu";
                case ComponentCategory.Cooler: return "fan";
                case ComponentCategory.Memory: return "memory-stick";
                case ComponentCategory.Storage: return "hard-drive";
                case ComponentCategory.PowerSupply: return "zap";
                case ComponentCategory.GraphicsCard: return "gpu";
                default: return "cable";
            }
        }
    }
}
