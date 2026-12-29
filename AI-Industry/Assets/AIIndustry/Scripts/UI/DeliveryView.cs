using System.Globalization;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Livraison vue par le joueur : en route, une flèche vers le client avec la distance, le temps et l'état du PC ;
    /// chez lui, ce qu'il reste à faire ; à la fin, un reçu avec les étoiles et le détail de la somme. Rien à cliquer.
    /// </summary>
    internal sealed class DeliveryView
    {
        private const long RefreshMs = 60, ReceiptMs = 6500, FirstStarMs = 320, StarMs = 150, FlashMs = 420;
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        private readonly LocalGame _game;
        private readonly IReadOnlyPlayerProfile _profile;
        private readonly VisualElement _guide, _arrow, _gauge, _bar, _receipt, _strip;
        private readonly Label _name, _address, _distance, _time, _state;
        private readonly IVisualElementScheduledItem _calm;
        private int _receipts;

        public DeliveryView(VisualElement root, LocalGame game, IReadOnlyPlayerProfile profile)
        {
            _game = game;
            _profile = profile;
            _strip = root.Q("montage");
            _guide = root.Q("livraison");
            _guide.Clear();
            VisualElement heading = Box(_guide, "livraison__cap");
            _arrow = heading.Icon("navigation", "livraison__fleche");
            VisualElement words = Box(_guide, "livraison__mots");
            _name = words.Text("", "livraison__nom").Named("livraison-nom");
            _address = words.Text("", "livraison__adresse");
            _distance = Measure("livraison__mesure", "distance").Named("livraison-distance");
            _time = Measure("livraison__mesure", "restantes");
            VisualElement state = Box(_guide, "livraison__mesure livraison__mesure--etat");
            _state = state.Text("", "livraison__libelle").Named("livraison-etat");
            _bar = state.Box("jauge livraison__jauge");
            _gauge = _bar.Box("jauge__plein");
            _receipt = root.Q("recu");
            _receipt.EnableInClassList("recu--visible", false);
            _calm = _guide.schedule.Execute(() => _guide.EnableInClassList("livraison--choc", false));
            _calm.Pause();
            _guide.schedule.Execute(Refresh).Every(RefreshMs);
            game.Gateway.ClientsChanged += OnClientsChanged;
            game.Gateway.HardwareChanged += OnHardwareChanged;
        }

        public void Dispose()
        {
            _game.Gateway.ClientsChanged -= OnClientsChanged;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
        }

        private static VisualElement Box(VisualElement parent, string classes)
        {
            VisualElement box = parent.Box(classes);
            box.pickingMode = PickingMode.Ignore;
            return box;
        }

        private Label Measure(string classes, string label)
        {
            VisualElement box = Box(_guide, classes);
            Label value = box.Text("", "livraison__valeur");
            box.Text(label, "livraison__libelle");
            return value;
        }

        /// <summary>Le PC chargé ou porté qui convient au client le plus proche.</summary>
        private bool TryFind(out CustomerView target, out IReadOnlyPcOrder order, out IReadOnlyComputer computer)
        {
            target = null;
            order = null;
            computer = null;
            IReadOnlyPlayerHardware hardware = _profile.Hardware;
            IReadOnlyComputer carried = hardware.CarriedMachine;
            Vector3 here = _game.Player.transform.position;
            float nearest = float.PositiveInfinity;
            foreach (CustomerView customer in _game.Customers)
            {
                IReadOnlyPcOrder wanted = _profile.Orders.Find(customer.CustomerId);
                if (wanted == null || !wanted.IsAccepted) continue;
                float distance = (customer.transform.position - here).sqrMagnitude;
                if (distance >= nearest) continue;
                IReadOnlyComputer good = wanted.Installed ?? (carried != null && wanted.Check(carried.Build) == RejectionReason.None ? carried
                    : hardware.Computers.FirstOrDefault(item => item.IsLoaded && wanted.Check(item.Build) == RejectionReason.None));
                if (good == null) continue;
                (nearest, target, order, computer) = (distance, customer, wanted, good);
            }
            return target != null;
        }

        private void Refresh()
        {
            // Au-dessus d'un PC en chantier, c'est l'avancement du montage qui compte.
            bool isShown = TryFind(out CustomerView target, out IReadOnlyPcOrder order, out IReadOnlyComputer computer) && !_strip.ClassListContains("montage--visible");
            _guide.EnableInClassList("livraison--visible", isShown);
            if (!isShown) return;
            Transform view = _game.Player.ViewCamera.transform;
            Vector3 way = target.transform.position - _game.Player.transform.position, front = view.forward;
            way.y = front.y = 0f;
            // L'icône pointe déjà vers le haut à droite : on la redresse.
            _arrow.style.rotate = new Rotate(Vector3.SignedAngle(front, way, Vector3.up) - 45f);
            Write(_name, order.Customer.Name);
            Write(_address, order.Customer.Address);
            float meters = way.magnitude;
            Write(_distance, meters >= 950f ? (meters / 1000f).ToString("0.0", French) + " km" : $"{Mathf.Max(5, Mathf.RoundToInt(meters / 5f) * 5)} m");
            bool isInside = order.Installed != null;
            _time.parent.style.display = isInside ? DisplayStyle.None : DisplayStyle.Flex; // arrivé à temps, le délai ne compte plus
            if (isInside)
            {
                int plugged = ((order.Cables & CustomerCable.Power) != 0 ? 1 : 0) + ((order.Cables & CustomerCable.Network) != 0 ? 1 : 0) + ((order.Cables & CustomerCable.Screen) != 0 ? 1 : 0);
                Write(_state, plugged < 3 ? $"Câbles branchés : {plugged} sur 3" : order.Boot > 0 ? "L'IA s'installe" : "Allumez le PC");
                _gauge.Fill(order.Boot > 0 ? order.Boot : plugged / 3d);
                _bar.EnableInClassList("livraison__jauge--secoue", false);
                _bar.EnableInClassList("livraison__jauge--abime", false);
                return;
            }
            Write(_time, Ui.Duration(order.SecondsLeft));
            double wear = computer.Wear;
            Write(_state, wear <= 0 ? "PC intact" : wear <= OrderCatalog.ScratchedWear ? "PC un peu secoué" : "PC abîmé");
            _gauge.Fill(1 - wear);
            _bar.EnableInClassList("livraison__jauge--secoue", wear > 0 && wear <= OrderCatalog.ScratchedWear);
            _bar.EnableInClassList("livraison__jauge--abime", wear > OrderCatalog.ScratchedWear);
        }

        private static void Write(Label label, string text)
        {
            if (label.text != text) label.text = text;
        }

        private void OnHardwareChanged(HardwareChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer || change.Change != HardwareChange.Jolted) return;
            _guide.EnableInClassList("livraison--choc", true);
            _calm.ExecuteLater(FlashMs);
        }

        private void OnClientsChanged(ClientsChanged change)
        {
            if (change.Owner == _game.Gateway.LocalPlayer && change.Change == ClientChange.OrderDelivered && _profile.Orders.Last is DeliveryReceipt receipt) Show(receipt);
        }

        private void Show(DeliveryReceipt receipt)
        {
            int number = ++_receipts;
            _receipt.Clear();
            _receipt.Text(receipt.Customer.Name, "recu__client").Named("recu-client");
            _receipt.Text(Thanks(receipt), "recu__mot");
            VisualElement stars = Box(_receipt, "recu__etoiles");
            for (int i = 0; i < 5; i++)
            {
                VisualElement star = stars.Icon("star", "recu__etoile");
                if (i < receipt.Stars) star.schedule.Execute(() => star.AddToClassList("recu__etoile--gagnee")).ExecuteLater(FirstStarMs + i * StarMs);
            }
            double paid = OrderCatalog.PaidShare(receipt.Wear);
            Line("Le PC", receipt.Price.ToString(), "");
            if (paid < 0.995) Line("dont remise, il est abîmé", $"-{(1 - paid) * 100:0} %", "recu__somme--moins");
            if (receipt.Tip.IsPositive)
            {
                string[] reasons = new[] { receipt.IsFast ? "rapide" : null, receipt.Wear <= 0 ? "intact" : null, receipt.Tour > 1 ? $"tournée de {receipt.Tour}" : null }.Where(reason => reason != null).ToArray();
                Line($"Pourboire : {string.Join(", ", reasons)}", $"+{receipt.Tip}", "recu__somme--plus");
            }
            VisualElement total = Box(_receipt, "recu__total");
            total.Text("Reçu", "recu__total-libelle");
            total.Text((receipt.Price + receipt.Tip).ToString(), "recu__total-somme").Named("recu-total");
            _receipt.EnableInClassList("recu--visible", true);
            _receipt.schedule.Execute(() =>
            {
                if (number == _receipts) _receipt.EnableInClassList("recu--visible", false);
            }).ExecuteLater(ReceiptMs);
        }

        private void Line(string label, string value, string tone)
        {
            VisualElement line = Box(_receipt, "recu__ligne");
            line.Text(label, "recu__libelle");
            Label sum = line.Text(value, "recu__somme");
            if (tone.Length > 0) sum.AddToClassList(tone);
        }

        private static string Thanks(DeliveryReceipt receipt) =>
            receipt.Stars >= 5 ? "« Impeccable, merci ! »" : receipt.Stars == 4 ? "« Très bien, merci. »" : receipt.Stars == 3 ? "« Il a pris un coup en route… »" : "« Il est dans un drôle d'état. »";
    }
}
