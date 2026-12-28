using System;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Coffre du véhicule sorti : ce qu'il contient, la place qui reste, et de quoi tout reprendre.</summary>
    internal sealed class TrunkView
    {
        private readonly VisualElement _panel, _slots, _items;
        private readonly MenuBackdrop _backdrop;
        private readonly Label _title, _count;
        private readonly IGameGateway _gateway;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly InterfaceArt _art;
        private readonly Action _close;

        public TrunkView(VisualElement root, IGameGateway gateway, IReadOnlyPlayerProfile profile, InterfaceArt art, Action close)
        {
            _gateway = gateway;
            _profile = profile;
            _art = art;
            _close = close;
            _panel = root.Q("coffre");
            VisualElement window = _panel.Box("feuille");
            VisualElement header = window.Box("feuille__entete");
            _title = header.Text("Coffre", "feuille__titre");
            _count = header.Text("", "feuille__info").Named("coffre-nombre");
            header.IconButton("x", null, "feuille__fermer", close).Named("coffre-fermer");
            _slots = window.Box("coffre__places");
            _items = window.Scroll("feuille__corps").contentContainer.With("grille");
            _backdrop = new MenuBackdrop(_panel);
            _gateway.HardwareChanged += OnHardwareChanged;
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _backdrop.SetOpen(false);
            _gateway.HardwareChanged -= OnHardwareChanged;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            _backdrop.SetOpen(open);
            _panel.EnableInClassList("voile--visible", open);
            if (open) Refresh();
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (!IsOpen || change.Owner != _gateway.LocalPlayer) return;
            // Un PC ou une pièce occupe les deux mains ; des cartons s'empilent, on peut continuer.
            if (change.Change == HardwareChange.Unloaded && _profile.Hardware.Hands != HandsContent.Parcels) _close();
            else Refresh();
        }

        private void Refresh()
        {
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            VehicleDefinition vehicle = _profile.Garage.Out?.Definition;
            int space = vehicle?.Space ?? 0;
            _title.text = vehicle == null ? "Coffre" : $"Coffre, {vehicle.Name.ToLowerInvariant()}";
            _count.text = $"{hardware.LoadedSpace} places prises sur {space}";
            _slots.Clear();
            for (int i = 0; i < space; i++) _slots.Box(i < hardware.LoadedSpace ? "coffre__place coffre__place--prise" : "coffre__place");
            _items.Clear();
            if (hardware.LoadedSpace == 0) _items.Text("Le coffre est vide. Prenez un carton, une pièce ou un PC, puis visez votre véhicule pour l'y ranger.", "vide");
            foreach (IReadOnlyComputer computer in hardware.Computers.Where(item => item.IsLoaded))
            {
                int id = computer.Id;
                Card(computer.Build.Installed(ComponentCategory.Case).Product, HardwareTexts.Name(hardware, computer), $"{HardwareTexts.Compute(computer.Build.Compute)}, {VehicleCatalog.BoxesPerComputer} places",
                    () => _gateway.Send(new UnloadComputerCommand(id))).Named($"coffre-pc-{id}");
            }
            foreach (IReadOnlyHardwareItem item in hardware.Items.Where(item => item.Place == ItemPlace.LoadedBox || item.Place == ItemPlace.LoadedPart))
            {
                int id = item.Id;
                Card(item.Product, item.Product.Name, item.Place == ItemPlace.LoadedBox ? "Dans son carton" : HardwareTexts.Name(item.Product.Category, item.Product.IsServer), () => _gateway.Send(new UnloadItemCommand(id))).Named($"coffre-{id}");
            }
        }

        private Button Card(ProductDefinition product, string name, string detail, Action take)
        {
            VisualElement card = _items.Box("piece");
            card.Photo(_art, product, "piece__photo");
            card.Text(name, "piece__nom");
            card.Text(detail, "piece__detail");
            return card.IconButton("hand", "Prendre", "bouton bouton--principal piece__action", take);
        }
    }
}
