using System.Linq;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>À droite du bureau : l'heure, l'IA et le contrat en cours, visibles sans rien ouvrir.</summary>
    internal sealed class DesktopWidgets
    {
        private readonly DesktopContext _context;
        private readonly Label _hour;
        private readonly Label _sky;
        private readonly VisualElement _skyIcon;
        private readonly Card _ai;
        private readonly AiFace _face;
        private readonly Card _client;
        private readonly Card _orders;

        public DesktopWidgets(VisualElement desk, DesktopContext context)
        {
            _context = context;
            VisualElement column = desk.Box("resume");
            column.pickingMode = PickingMode.Ignore;
            _hour = column.Text("", "resume__heure");
            VisualElement line = column.Box("resume__ciel");
            line.pickingMode = PickingMode.Ignore;
            _skyIcon = line.Box("resume__ciel-ico");
            _sky = line.Text("", "resume__ciel-texte");
            _face = new AiFace("resume__visage", true);
            _ai = new Card(column, "resume-ia", "sparkles", () => context.OpenApp("atelier"));
            _ai.Dress(_face);
            _client = new Card(column, "resume-client", "handshake", () => context.OpenApp("clients"));
            _orders = new Card(column, "resume-commandes", "package-check", () => context.OpenApp("clients"));
        }

        public void Tick()
        {
            IReadOnlyPlayerProfile profile = _context.Profile;
            IReadOnlyWorld world = _context.Game.Gateway.World;
            _hour.text = WorldTexts.Hour(world);
            bool isCold = WorldTexts.IsCold(profile);
            _sky.text = $"{WorldTexts.Name(world.Weather, isCold, WorldTexts.HasSea(profile))}, {WorldTexts.Temperature(world, RegionCatalog.Of(profile.Progress.Premises).Region):0}\u00A0°C";
            WorldTexts.ShowIcon(_skyIcon, world, isCold);

            IReadOnlyAiLab lab = profile.Lab;
            _face.Look = lab.Model?.Look ?? default;
            _face.IsThinking = lab.IsTraining;
            _ai.ShowFace(lab.Model != null);
            if (lab.Model == null) _ai.Show("Pas encore d'IA", "Créez la vôtre dans l'Atelier IA", -1);
            else if (lab.IsReadyToTest) _ai.Show(lab.Model.Name, $"La version {lab.NextVersion} attend son test", 1);
            else if (lab.IsTraining) _ai.Show(lab.Model.Name, double.IsInfinity(lab.TrainingSecondsLeft) ? $"Version {lab.NextVersion} en pause" : $"Version {lab.NextVersion} dans {Ui.Duration(lab.TrainingSecondsLeft)}", lab.TrainingProgress);
            else _ai.Show(lab.Model.Name, lab.Model.Version == 0 ? "Prête pour son premier entraînement" : $"Version {lab.Model.Version}, {lab.IncomePerMinute} par minute", -1);

            IReadOnlyPlayerClients clients = profile.Clients;
            int offers = clients.Offers.Count;
            if (clients.Current != null) _client.Show(ClientText.For(clients.Current.Client).Name, double.IsInfinity(clients.SecondsToFinish) ? "En pause : aucun PC allumé" : $"{clients.Current.Reward} dans {Ui.Duration(clients.SecondsToFinish)}", clients.Progress);
            else _client.Show(offers == 0 ? "Aucune demande" : offers == 1 ? "1 client attend" : $"{offers} clients attendent", (lab.Model?.Version ?? 0) < 1 ? "Les clients viennent avec la version 1" : offers == 0 ? "De nouvelles arrivent bientôt" : "Choisissez un contrat", -1);
            ShowOrders(profile);
        }

        /// <summary>Les PC à livrer, dans les régions où l'on en commande.</summary>
        private void ShowOrders(IReadOnlyPlayerProfile profile)
        {
            bool hasOrders = RegionCatalog.Of(profile.Progress.Premises).HasOrders;
            _orders.Show(hasOrders);
            if (!hasOrders) return;
            int accepted = profile.Orders.All.Count(order => order.IsAccepted), offers = profile.Orders.All.Count - accepted;
            if (accepted > 0) _orders.Show(accepted == 1 ? "1 PC à livrer" : $"{accepted} PC à livrer", $"Le plus pressé : {Ui.Duration(profile.Orders.All.Where(order => order.IsAccepted).Min(order => order.SecondsLeft))}", -1);
            else _orders.Show(offers == 0 ? "Aucun PC demandé" : offers == 1 ? "1 PC demandé" : $"{offers} PC demandés", offers == 0 ? "De nouvelles commandes arrivent bientôt" : "Acceptez une commande", -1);
        }

        private sealed class Card
        {
            private readonly Button _card;
            private readonly VisualElement _icon;
            private VisualElement _face;
            private readonly Label _title;
            private readonly Label _detail;
            private readonly VisualElement _fill;

            public Card(VisualElement parent, string name, string icon, System.Action open)
            {
                Button card = _card = parent.Button("", "resume__carte", open).Named(name);
                _icon = card.Icon(icon, "resume__ico");
                VisualElement texts = card.Box("resume__textes");
                texts.pickingMode = PickingMode.Ignore;
                _title = texts.Text("", "resume__titre");
                _detail = texts.Text("", "resume__detail");
                _fill = texts.Gauge("resume__jauge");
            }

            /// <summary>Un visage à la place de l'icône.</summary>
            public void Dress(VisualElement face) => _card.Insert(0, _face = face);

            public void ShowFace(bool isShown)
            {
                _face.Show(isShown);
                _icon.Show(!isShown);
            }

            public void Show(bool isVisible) => _card.Show(isVisible);

            /// <param name="progress">De 0 à 1, ou négatif pour cacher la barre.</param>
            public void Show(string title, string detail, double progress)
            {
                _title.text = title;
                _detail.text = detail;
                _fill.parent.Show(progress >= 0);
                _fill.Fill(progress);
            }
        }
    }
}
