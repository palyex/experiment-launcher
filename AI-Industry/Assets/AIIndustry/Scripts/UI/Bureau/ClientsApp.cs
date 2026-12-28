using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Clients : les demandes pour l'IA et le contrat en cours. À la montagne, un second onglet montre les PC à livrer.</summary>
    internal sealed class ClientsApp : DesktopApp
    {
        private VisualElement _trust;
        private Label _trustValue;
        private Label _trustDetail;
        private VisualElement _work;
        private VisualElement _offers;
        private VisualElement _progress;
        private Label _percent;
        private Label _left;
        private bool _isConfirming;
        private VisualElement _tabs;
        private VisualElement _contracts;
        private VisualElement _orders;
        private readonly List<(Label Label, IReadOnlyPcOrder Order)> _times = new List<(Label, IReadOnlyPcOrder)>();
        private bool _showsOrders;
        private string _abandoning;

        public override string Id => "clients";
        public override string Title => "Clients";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(1240f, 800f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("clients");
            VisualElement head = body.Box("clients__entete");
            VisualElement titles = head.Box("clients__titres");
            titles.Text("Clients", "titre-app");
            _tabs = titles.Box("filtres clients__onglets");
            _contracts = body.Box("clients__page");
            _orders = body.Box("clients__page");
            _showsOrders = HasOrders;
            VisualElement trust = head.Box("clients__confiance");
            VisualElement line = trust.Box("clients__confiance-ligne");
            line.Text("Confiance", "clients__confiance-titre");
            _trustValue = line.Text("", "clients__confiance-valeur").Named("clients-confiance");
            _trust = trust.Gauge("clients__jauge");
            _trustDetail = trust.Text("", "clients__detail");
            _work = _contracts.Box("clients__contrat");
            _offers = _contracts.Box("clients__demandes");
        }

        private bool HasOrders => RegionCatalog.Of(Profile.Progress.Premises).HasOrders;

        private void ShowTabs()
        {
            _tabs.Clear();
            _tabs.Show(HasOrders);
            Tab("PC à livrer", "commandes", true);
            Tab("Contrats pour l'IA", "contrats", false);
            _contracts.Show(!_showsOrders);
            _orders.Show(_showsOrders);
            _trust.parent.parent.Show(!_showsOrders);
        }

        private void Tab(string text, string name, bool orders)
        {
            Button tab = _tabs.Button(text, "filtre clients__onglet", () =>
            {
                _showsOrders = orders;
                Refresh();
            }).Named("clients-" + name);
            tab.EnableInClassList("filtre--actif", _showsOrders == orders);
        }

        public override void Refresh()
        {
            IReadOnlyPlayerClients clients = Profile.Clients;
            _trustValue.text = $"{clients.Trust} sur {ClientCatalog.MaxTrust}";
            _trust.Fill(clients.Trust / (double)ClientCatalog.MaxTrust);
            _trustDetail.text = clients.Trust > 0 ? $"Vous êtes payé {clients.Trust / 2} % de plus. Contrats livrés : {clients.Delivered}" : "Livrez à temps pour être mieux payé.";
            ShowTabs();
            ShowWork();
            ShowOffers();
            ShowOrders();
            Tick();
        }

        public override void Tick()
        {
            foreach ((Label label, IReadOnlyPcOrder order) in _times) label.text = Ui.Duration(order.SecondsLeft);
            IReadOnlyPlayerClients clients = Profile.Clients;
            if (clients.Current == null || _progress == null) return;
            _progress.Fill(clients.Progress);
            _percent.text = $"{Mathf.FloorToInt((float)clients.Progress * 100f)} %";
            bool isLate = clients.SecondsToFinish > clients.SecondsLeft;
            _left.text = double.IsInfinity(clients.SecondsToFinish) ? $"En pause : aucun PC allumé. Le client attend encore {Ui.Duration(clients.SecondsLeft)}."
                : isLate ? $"Trop lent : il faut {Ui.Duration(clients.SecondsToFinish)}, le client attend {Ui.Duration(clients.SecondsLeft)}."
                : $"Livraison dans {Ui.Duration(clients.SecondsToFinish)}. Le client attend jusqu'à {Ui.Duration(clients.SecondsLeft)}.";
            _left.EnableInClassList("contrat__reste--alerte", isLate);
        }

        private void ShowWork()
        {
            IReadOnlyContract contract = Profile.Clients.Current;
            _work.Clear();
            _progress = null;
            _work.Show(contract != null);
            if (contract == null)
            {
                _isConfirming = false;
                return;
            }
            ClientText text = ClientText.For(contract.Client);
            _work.Box("client__pastille contrat__pastille").Icon(text.Icon, "client__ico");
            VisualElement middle = _work.Box("contrat__milieu");
            VisualElement line = middle.Box("contrat__ligne");
            line.Text(text.Name, "contrat__nom").Named("contrat-nom");
            _percent = line.Text("", "contrat__pourcent");
            middle.Text(text.Job, "contrat__tache");
            _progress = middle.Gauge("contrat__jauge");
            _left = middle.Text("", "contrat__reste").Named("contrat-reste");
            VisualElement side = _work.Box("contrat__cote");
            side.Text(contract.Reward.ToString(), "contrat__prix");
            if (_isConfirming)
            {
                side.Button("Oui, abandonner", "bouton contrat__renoncer", () => Context.Send(new AbandonContractCommand())).Named("contrat-confirmer");
                side.Button("Garder", "bouton bouton--sombre", () => Confirm(false));
            }
            else side.Button("Abandonner", "bouton bouton--sombre", () => Confirm(true)).Named("contrat-abandonner");
        }

        private void Confirm(bool confirming)
        {
            _isConfirming = confirming;
            ShowWork();
            Tick();
        }

        private void ShowOffers()
        {
            _offers.Clear();
            if ((Profile.Lab.Model?.Version ?? 0) < 1)
            {
                VisualElement empty = _offers.Box("clients__vide");
                empty.Icon("handshake", "clients__vide-ico");
                empty.Text("Les clients attendent votre IA", "clients__vide-titre");
                empty.Text("Sortez sa version 1 : les premières demandes arriveront tout de suite après.", "clients__vide-detail");
                empty.Button("Ouvrir l'Atelier IA", "bouton bouton--principal bouton--grand", () => Context.OpenApp("atelier"));
                return;
            }
            _offers.Text("Un contrat à la fois. Il prend la moitié de la puissance de vos PC.", "etiquette");
            VisualElement row = _offers.Box("clients__cartes");
            IReadOnlyList<IReadOnlyContract> offers = Profile.Clients.Offers;
            foreach (IReadOnlyContract offer in offers) ShowOffer(row, offer);
            for (int i = offers.Count; i < PlayerClients.MaxOffers; i++)
            {
                VisualElement waiting = row.Box("client client--attente");
                waiting.Icon("hourglass", "client__sablier");
                waiting.Text(IsWaitingForVersion(offers.Count) ? "D'autres clients viendront quand votre IA aura grandi." : "Une autre demande arrive bientôt.", "client__attente");
            }
        }

        /// <summary>Vrai si tous les clients intéressés par la version actuelle sont déjà là.</summary>
        private bool IsWaitingForVersion(int shown)
        {
            int interested = 0;
            foreach (ClientDefinition client in ClientCatalog.All)
                if (client.Kind == Profile.Lab.Model.Kind && client.MinVersion <= Profile.Lab.Model.Version) interested++;
            return shown + (Profile.Clients.Current != null ? 1 : 0) >= interested;
        }

        private void ShowOffer(VisualElement row, IReadOnlyContract offer)
        {
            ClientText text = ClientText.For(offer.Client);
            VisualElement card = row.Box("client").Named($"demande-{offer.Client.Id}");
            VisualElement head = card.Box("client__tete");
            head.Box("client__pastille").Icon(text.Icon, "client__ico");
            head.Text(text.Name, "client__nom");
            card.Text(text.Job, "client__tache");
            double seconds = Profile.Compute > 0 ? offer.Work / (Profile.Compute * ClientCatalog.ComputeShare) : double.PositiveInfinity;
            bool isTooSlow = seconds > offer.DelaySeconds;
            Figure(card, "Avec vos PC", double.IsInfinity(seconds) ? "PC éteints" : Ui.Duration(seconds), isTooSlow);
            Figure(card, "Délai du client", Ui.Duration(offer.DelaySeconds), false);
            VisualElement foot = card.Box("client__pied");
            foot.Text(offer.Reward.ToString(), "client__prix");
            CommandResult result = Profile.Clients.CanAccept(offer.Client.Id);
            foot.Button("Accepter", "bouton bouton--principal", () => Context.Send(new AcceptContractCommand(offer.Client.Id))).Named($"accepter-{offer.Client.Id}").SetEnabled(result.IsAccepted);
        }

        // ---------- PC à livrer ----------

        private void ShowOrders()
        {
            _orders.Clear();
            _times.Clear();
            if (!HasOrders) return;
            int delivered = Profile.Orders.Delivered;
            _orders.Text(delivered == 0 ? "Montez le PC demandé, chargez-le dans votre véhicule, puis descendez le livrer." : delivered == 1 ? "1 PC livré jusqu'ici." : $"{delivered} PC livrés jusqu'ici.", "etiquette").Named("commandes-resume");
            VisualElement row = _orders.Box("clients__cartes");
            foreach (IReadOnlyPcOrder order in Profile.Orders.All.OrderByDescending(order => order.IsAccepted)) ShowOrder(row, order);
            for (int i = Profile.Orders.All.Count; i < PlayerOrders.MaxOrders; i++)
            {
                VisualElement waiting = row.Box("client client--attente");
                waiting.Icon("hourglass", "client__sablier");
                waiting.Text("Une autre commande arrive bientôt.", "client__attente");
            }
        }

        private void ShowOrder(VisualElement row, IReadOnlyPcOrder order)
        {
            string id = order.Customer.Id;
            VisualElement card = row.Box("client commande").Named($"commande-{id}");
            card.EnableInClassList("commande--acceptee", order.IsAccepted);
            VisualElement head = card.Box("client__tete");
            head.Box("client__pastille commande__pastille").Icon(ClientText.IconOf(order.Customer), "client__ico");
            head.Text(order.Customer.Name, "client__nom");
            card.Text($"«\u00A0{order.Customer.Wish}\u00A0»", "client__tache");
            Button address = card.IconButton("map-pin", order.Customer.Address, "commande__adresse", () => Context.ShowOnMap(id)).Named($"commande-carte-{id}");
            address.tooltip = "Voir sur la carte";
            Figure(card, "Puissance", HardwareTexts.Compute(order.Compute), false);
            Figure(card, "Mémoire pour l'IA", $"{order.AiMemory}\u00A0Go", false);
            VisualElement time = card.Box("client__ligne");
            time.Text(order.IsAccepted ? "À livrer avant" : "Demande valable", "client__libelle");
            _times.Add((time.Text("", "client__valeur"), order));
            if (order.IsAccepted) ShowBest(card, order);
            // Une fois confiée, la commande quitte cette liste : elle se suit dans l'application Équipe.
            if (Profile.Staff.CanEntrust(id).IsAccepted)
                card.IconButton("users", "Confier à l'atelier", "commande__adresse", () => Context.Send(new EntrustOrderCommand(id))).Named($"commande-confier-{id}");
            VisualElement foot = card.Box("client__pied");
            foot.Text(order.Reward.ToString(), "client__prix");
            if (!order.IsAccepted) foot.Button("Accepter", "bouton bouton--principal", () => Context.Send(new AcceptOrderCommand(id))).Named($"commande-accepter-{id}");
            else if (_abandoning == id) foot.Button("Confirmer", "bouton contrat__renoncer", () => { _abandoning = null; Context.Send(new AbandonOrderCommand(id)); }).Named($"commande-confirmer-{id}");
            else foot.Button("Annuler", "bouton bouton--sombre", () => { _abandoning = id; Refresh(); }).Named($"commande-annuler-{id}");
        }

        /// <summary>Dit si l'un des PC du joueur convient déjà, et lequel.</summary>
        private void ShowBest(VisualElement card, IReadOnlyPcOrder order)
        {
            IReadOnlyComputer good = Profile.Hardware.Computers.FirstOrDefault(computer => order.Check(computer.Build) == RejectionReason.None);
            VisualElement state = card.Box("commande__etat");
            state.EnableInClassList("commande__etat--pret", good != null);
            state.Icon(good != null ? "check" : "wrench", "commande__etat-ico");
            state.Text(good == null ? "Aucun de vos PC ne convient encore"
                : good.IsLoaded ? $"{HardwareTexts.Name(Profile.Hardware, good)} est dans le coffre" : $"{HardwareTexts.Name(Profile.Hardware, good)} convient", "commande__etat-texte");
        }

        private static void Figure(VisualElement card, string label, string value, bool isBad)
        {
            VisualElement line = card.Box("client__ligne");
            line.Text(label, "client__libelle");
            line.Text(value, isBad ? "client__valeur client__valeur--alerte" : "client__valeur");
        }
    }
}
