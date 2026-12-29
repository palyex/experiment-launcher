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
    /// Fiche du PC. En haut, la pièce choisie tourne en 3D, avec ce que l'on peut en faire ; dessous, toutes les pièces en photo.
    /// Le montage lui-même se fait à la main, dans la pièce ; ici on contrôle, on démonte, on règle, on démarre et on déplace.
    /// </summary>
    internal sealed class ComputerSheetView
    {
        private const float DegreesPerPixel = 0.45f;

        private readonly LocalGame _game;
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly Action _close;
        private readonly VisualElement _panel, _stage, _empty, _about, _screen, _faces, _tints, _parts, _wattsGauge;
        private readonly Label _name, _state, _next, _watts, _compute, _memory, _screenName;
        private readonly Button _power, _store;
        private MachineView _machine;
        private ComponentCategory _shown;
        private float _grab;

        public ComputerSheetView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _game = game;
            _gateway = game.Gateway;
            _profile = profile;
            _art = art;
            _close = close;
            _panel = root.Q("fiche-pc");

            VisualElement sheet = _panel.Box("fiche").Named("fiche");
            VisualElement title = sheet.Box("fiche__entete");
            VisualElement titles = title.Box("fiche__titres");
            _name = titles.Text("", "fiche__titre");
            _state = titles.Text("", "fiche__etat").Named("fiche-etat");
            title.IconButton("x", null, "feuille__fermer", close).Named("fiche-fermer");

            _stage = sheet.Box("fiche__scene").Named("fiche-scene");
            _empty = _stage.Box("fiche__vide");
            _empty.pickingMode = PickingMode.Ignore;
            _stage.RegisterCallback<PointerDownEvent>(evt =>
            {
                _grab = evt.position.x;
                _stage.CapturePointer(evt.pointerId);
            });
            _stage.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_stage.HasPointerCapture(evt.pointerId)) return;
                _game.PartStudio.Turn((_grab - evt.position.x) * DegreesPerPixel);
                _grab = evt.position.x;
            });
            _stage.RegisterCallback<PointerUpEvent>(evt => _stage.ReleasePointer(evt.pointerId));
            _about = sheet.Box("fiche__piece");

            _screen = sheet.Box("fiche__ecran").Named("fiche-ecran");
            _screenName = _screen.Text("", "fiche__detail").Named("fiche-ecran-nom");
            _faces = _screen.Box("fiche__choix");
            _tints = _screen.Box("fiche__choix");

            _parts = sheet.Box("fiche__pieces");
            _next = sheet.Text("", "fiche__suite").Named("fiche-suite");
            VisualElement numbers = sheet.Box("fiche__chiffres");
            _compute = Number(numbers, "Puissance");
            _memory = Number(numbers, "Mémoire IA");
            VisualElement power = numbers.Box("fiche__chiffre fiche__chiffre--large");
            _watts = power.Text("", "fiche__valeur");
            _wattsGauge = power.Gauge("fiche__jauge");

            VisualElement actions = sheet.Box("fiche__actions");
            _power = actions.IconButton("power", " ", "bouton", () => _gateway.Send(new ToggleComputerCommand(_machine.Data.Id))).Named("fiche-demarrer");
            actions.IconButton("move", "Déplacer", "bouton bouton--sombre", () => _gateway.Send(new LiftComputerCommand(_machine.Data.Id))).Named("fiche-deplacer");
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
            if (!open) _game.PartStudio.Hide();
            if (open) _machine = _game.Space.Machines.Active;
            if (_machine == null) return; // démonté entre-temps
            if (open) _machine.Camera.Open(_game.Player.ViewCamera);
            else _machine.Camera.Close();
            _machine.Refresh(); // le panneau s'ouvre pour montrer l'intérieur
            if (!open) return;
            _shown = FirstShown(_machine.Data.Build);
            Refresh();
        }

        /// <summary>La plus belle pièce du PC : sa carte graphique, sinon ce qui est déjà monté.</summary>
        private static ComponentCategory FirstShown(IReadOnlyComputerBuild computer)
        {
            if (computer.Installed(ComponentCategory.Cooler)?.Product.HasScreen == true) return ComponentCategory.Cooler;
            return computer.Installed(ComponentCategory.GraphicsCard) != null ? ComponentCategory.GraphicsCard : ComponentCategory.Case;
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

        private void Select(ComponentCategory category)
        {
            _shown = category;
            Refresh();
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

            ShowStage(computer);
            ShowScreen(computer);
            _parts.Clear();
            foreach (ComponentCategory category in ComputerBuild.BuildOrder) ShowPart(computer, category);

            _compute.text = HardwareTexts.Compute(computer.Compute);
            _memory.text = $"{computer.AiMemory}\u00A0Go";
            int capacity = computer.Installed(ComponentCategory.PowerSupply)?.Product.Capacity ?? 0;
            _watts.text = capacity > 0 ? $"{computer.WattsUsed} / {capacity}\u00A0W" : $"{computer.WattsUsed}\u00A0W";
            _wattsGauge.Fill(capacity > 0 ? computer.WattsUsed / (double)capacity : 0);
            _wattsGauge.EnableInClassList("jauge__plein--alerte", computer.WattsUsed > capacity);

            _power.Q<Label>().text = computer.IsRunning ? "Arrêter" : "Démarrer";
            _power.EnableInClassList("bouton--principal", !computer.IsRunning);
            _power.EnableInClassList("bouton--sombre", computer.IsRunning);
            _power.SetEnabled(computer.IsRunning || faults.Count == 0);
            // Le boîtier ne se démonte pas de lui-même : vide, il se range au dépôt.
            _store.Show(ComputerBuild.BuildOrder.All(category => category == ComponentCategory.Case || computer.Installed(category) == null));
        }

        /// <summary>La pièce choisie, en 3D, son nom et ses caractéristiques.</summary>
        private void ShowStage(IReadOnlyComputerBuild computer)
        {
            ProductDefinition product = computer.Installed(_shown)?.Product;
            _empty.Clear();
            _about.Clear();
            VisualElement texts = _about.Box("fiche__textes");
            string kind = HardwareTexts.Name(_shown, computer.IsServer);
            if (product == null)
            {
                _game.PartStudio.Hide();
                _stage.style.backgroundImage = StyleKeyword.None;
                _empty.Icon(CategoryIcon(_shown), "fiche__vide-ico");
                texts.Text(kind, "fiche__nom");
                texts.Text(HardwareQueries.IsOptional(_shown) ? "Facultatif" : "À monter. Vous en trouverez dans la boutique.", "fiche__detail");
                return;
            }
            _stage.style.backgroundImage = Background.FromRenderTexture(_game.PartStudio.Show(product, _machine.Data, _profile, _gateway.World));
            texts.Text(product.Name, "fiche__nom").Named("fiche-piece");
            bool unplugged = ComputerBuild.IsCord(_shown) && computer.PluggedInto(_shown) == null;
            texts.Text(unplugged ? "Débranché du mur" : HardwareTexts.Specs(product), "fiche__detail");
            ComponentCategory category = _shown;
            bool isCharm = category == ComponentCategory.Charm;
            if ((!computer.IsRunning || isCharm) && category != ComponentCategory.Case)
                _about.IconButton(isCharm ? "unlink" : "wrench", isCharm ? "Décrocher" : "Démonter", "bouton bouton--sombre", () => _gateway.Send(new RemoveComponentCommand(_machine.Data.Id, category))).Named($"retirer-{category}");
        }

        /// <summary>Réglage de l'écran du watercooling. Il change tout de suite, sur la pièce qui tourne et dans le PC.</summary>
        private void ShowScreen(IReadOnlyComputerBuild computer)
        {
            bool hasScreen = _shown == ComponentCategory.Cooler && computer.Installed(ComponentCategory.Cooler)?.Product.HasScreen == true;
            _screen.Show(hasScreen);
            if (!hasScreen) return;
            IReadOnlyComputer data = _machine.Data;
            _screenName.text = $"Écran : {FaceName(data.ScreenFace)}";
            _faces.Clear();
            _tints.Clear();
            foreach (ScreenFace face in Enum.GetValues(typeof(ScreenFace)))
                _faces.IconButton(FaceIcon(face), null, face == data.ScreenFace ? "cadran cadran--choisi" : "cadran", () => _gateway.Send(new SetScreenCommand(data.Id, face, data.ScreenTint))).Named($"ecran-{face}");
            foreach (ScreenTint tint in Enum.GetValues(typeof(ScreenTint)))
                _tints.Button("", tint == data.ScreenTint ? "teinte teinte--choisie" : "teinte", () => _gateway.Send(new SetScreenCommand(data.Id, data.ScreenFace, tint))).Named($"teinte-{tint}")
                    .Box("teinte__rond").style.backgroundColor = ScreenFaceElement.ColorOf(tint);
        }

        private void ShowPart(IReadOnlyComputerBuild computer, ComponentCategory category)
        {
            IReadOnlyHardwareItem part = computer.Installed(category);
            Button tile = _parts.Button("", "tuile", () => Select(category)).Named($"fiche-{category}");
            tile.EnableInClassList("tuile--montee", part != null);
            tile.EnableInClassList("tuile--choisie", category == _shown);
            if (part != null) tile.Photo(_art, part.Product, "tuile__photo");
            else tile.Icon(CategoryIcon(category), "tuile__ico");
            tile.Text(ShortName(category, computer.IsServer), "tuile__nom").pickingMode = PickingMode.Ignore;
            if (part != null && ComputerBuild.IsCord(category) && computer.PluggedInto(category) == null) tile.Box("tuile__alerte").pickingMode = PickingMode.Ignore;
        }

        /// <summary>Nom qui tient sous une petite photo.</summary>
        private static string ShortName(ComponentCategory category, bool isServer)
        {
            switch (category)
            {
                case ComponentCategory.PowerCord: return "Secteur";
                case ComponentCategory.NetworkCable: return "Internet";
                case ComponentCategory.Cables: return "Gaines";
                case ComponentCategory.GraphicsCard when !isServer: return "Graphique";
                default: return HardwareTexts.Name(category, isServer);
            }
        }

        private static string FaceName(ScreenFace face)
        {
            switch (face)
            {
                case ScreenFace.Temperature: return "température";
                case ScreenFace.Compute: return "puissance";
                case ScreenFace.Clock: return "heure";
                case ScreenFace.Model: return "votre IA";
                case ScreenFace.Income: return "gains";
                case ScreenFace.Waves: return "vagues";
                case ScreenFace.Bars: return "égaliseur";
                default: return "petit visage";
            }
        }

        private static string FaceIcon(ScreenFace face)
        {
            switch (face)
            {
                case ScreenFace.Temperature: return "thermometer";
                case ScreenFace.Compute: return "gauge";
                case ScreenFace.Clock: return "clock";
                case ScreenFace.Model: return "sparkles";
                case ScreenFace.Income: return "banknote";
                case ScreenFace.Waves: return "radio";
                case ScreenFace.Bars: return "music";
                default: return "smile";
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
                case ComponentCategory.PowerCord:
                case ComponentCategory.PowerStrip: return "plug";
                case ComponentCategory.NetworkCable: return "ethernet-port";
                case ComponentCategory.Charm: return "key-round";
                default: return "cable";
            }
        }
    }
}
