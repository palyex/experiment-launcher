using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Fiche du PC : ce qui est monté, ce qui manque, et ce que l'on peut en faire. Le montage lui-même se fait
    /// à la main, dans la pièce ; ici on contrôle, on démonte, on démarre et on déplace.
    /// </summary>
    internal sealed class ComputerSheetView
    {
        private readonly LocalGame _game;
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly Action _close;
        private readonly VisualElement _panel;
        private readonly VisualElement _parts;
        private readonly Label _name;
        private readonly Label _state;
        private readonly Label _next;
        private readonly Label _watts;
        private readonly VisualElement _wattsGauge;
        private readonly Label _compute;
        private readonly Label _memory;
        private readonly Button _power;
        private readonly Button _move;
        private readonly Button _store;
        private MachineView _machine;

        public ComputerSheetView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, Action close)
        {
            _game = game;
            _gateway = game.Gateway;
            _profile = profile;
            _close = close;
            _panel = root.Q("fiche-pc");

            VisualElement sheet = _panel.Box("fiche").Named("fiche");
            VisualElement title = sheet.Box("fiche__entete");
            VisualElement titles = title.Box("fiche__titres");
            _name = titles.Text("", "fiche__titre");
            _state = titles.Text("", "fiche__etat").Named("fiche-etat");
            title.IconButton("x", null, "feuille__fermer", close).Named("fiche-fermer");
            _next = sheet.Text("", "fiche__suite").Named("fiche-suite");
            _parts = sheet.Box("fiche__pieces");
            VisualElement numbers = sheet.Box("fiche__chiffres");
            _compute = Number(numbers, "Puissance");
            _memory = Number(numbers, "Mémoire IA");
            VisualElement power = sheet.Box("fiche__courant");
            power.Text("Alimentation", "fiche__detail");
            _watts = power.Text("", "fiche__detail");
            _wattsGauge = sheet.Gauge("fiche__jauge");

            VisualElement actions = sheet.Box("fiche__actions");
            _power = actions.IconButton("power", " ", "bouton", () => _gateway.Send(new ToggleComputerCommand(_machine.Data.Id))).Named("fiche-demarrer");
            _move = actions.IconButton("move", "Déplacer", "bouton bouton--sombre", () => _gateway.Send(new LiftComputerCommand(_machine.Data.Id))).Named("fiche-deplacer");
            _store = actions.IconButton("package", "Ranger", "bouton bouton--sombre", () => _gateway.Send(new RemoveComponentCommand(_machine.Data.Id, ComponentCategory.Case))).Named("fiche-ranger");

            _gateway.HardwareChanged += OnHardwareChanged;
        }

        public bool IsOpen { get; private set; }

        public void Dispose() => _gateway.HardwareChanged -= OnHardwareChanged;

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            _panel.EnableInClassList("fiche-pc--visible", open);
            if (open) _machine = _game.Space.Machines.Active;
            if (_machine == null) return; // démonté entre-temps
            if (open) _machine.Camera.Open(_game.Player.ViewCamera);
            else _machine.Camera.Close();
            _machine.Refresh(); // le panneau s'ouvre pour montrer l'intérieur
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
            // La pièce démontée ou le PC soulevé est dans les mains : le joueur doit pouvoir marcher.
            if (change.Change == HardwareChange.Removed || change.Change == HardwareChange.ComputerLifted) _close();
            else Refresh();
        }

        private void Refresh()
        {
            IReadOnlyComputerBuild computer = _machine.Data.Build;
            _name.text = HardwareTexts.Name(_profile.Hardware, _machine.Data);
            IReadOnlyList<RejectionReason> faults = computer.FindFaults();
            _state.text = computer.IsRunning ? "En marche" : faults.Count == 0 ? "Prêt à démarrer" : "En montage";
            _state.EnableInClassList("fiche__etat--marche", computer.IsRunning || faults.Count == 0);
            // Une pièce trop faible se signale avant une pièce qui manque encore.
            RejectionReason worst = faults.FirstOrDefault(fault => !RejectionTexts.IsMissingPart(fault) && fault != RejectionReason.CableMissing && fault != RejectionReason.CordUnplugged);
            _next.text = computer.IsRunning ? "Arrêtez-le pour changer une pièce." : RejectionTexts.For(worst != RejectionReason.None ? worst : faults.FirstOrDefault());
            _next.Show(computer.IsRunning || faults.Count > 0);

            _parts.Clear();
            foreach (ComponentCategory category in ComputerBuild.BuildOrder) ShowPart(computer, category);

            _compute.text = HardwareTexts.Compute(computer.Compute);
            _memory.text = $"{computer.AiMemory}\u00A0Go";
            int capacity = computer.Installed(ComponentCategory.PowerSupply)?.Product.Capacity ?? 0;
            _watts.text = capacity > 0 ? $"{computer.WattsUsed} sur {capacity}\u00A0W" : $"{computer.WattsUsed}\u00A0W demandés";
            _wattsGauge.Fill(capacity > 0 ? computer.WattsUsed / (double)capacity : 0);
            _wattsGauge.EnableInClassList("jauge__plein--alerte", computer.WattsUsed > capacity);

            _power.Q<Label>().text = computer.IsRunning ? "Arrêter" : "Démarrer";
            _power.EnableInClassList("bouton--principal", !computer.IsRunning);
            _power.EnableInClassList("bouton--sombre", computer.IsRunning);
            _power.SetEnabled(computer.IsRunning || faults.Count == 0);
            // Le boîtier ne se démonte pas de lui-même : vide, il se range au dépôt.
            _store.Show(ComputerBuild.BuildOrder.All(category => category == ComponentCategory.Case || computer.Installed(category) == null));
        }

        private void ShowPart(IReadOnlyComputerBuild computer, ComponentCategory category)
        {
            IReadOnlyHardwareItem part = computer.Installed(category);
            VisualElement row = _parts.Box("ligne").Named($"fiche-{category}");
            row.EnableInClassList("ligne--montee", part != null);
            row.Icon(CategoryIcon(category), "ligne__ico");
            VisualElement texts = row.Box("ligne__textes");
            texts.Text(HardwareTexts.Name(category, computer.IsServer), "ligne__genre");
            bool unplugged = part != null && ComputerBuild.IsCord(category) && computer.PluggedInto(category) == null;
            texts.Text(part == null ? HardwareQueries.IsOptional(category) ? "Facultatif" : "À monter" : unplugged ? part.Product.Name + ", débranché" : part.Product.Name, "ligne__nom");
            if (part != null && !computer.IsRunning && category != ComponentCategory.Case)
                row.IconButton("x", null, "ligne__retirer", () => _gateway.Send(new RemoveComponentCommand(_machine.Data.Id, category))).Named($"retirer-{category}");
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
                case ComponentCategory.PowerCord: return "plug";
                case ComponentCategory.NetworkCable: return "ethernet-port";
                default: return "cable";
            }
        }
    }
}
