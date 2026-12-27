using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Clients : les demandes du quartier, et le contrat en cours.</summary>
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

        public override string Id => "clients";
        public override string Title => "Clients";
        public override Vector2 Size => new Vector2(1180f, 760f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("clients");
            VisualElement head = body.Box("clients__entete");
            VisualElement titles = head.Box("clients__titres");
            titles.Text("Clients", "titre-app");
            titles.Text("Un contrat à la fois. Il prend la moitié de la puissance de vos PC.", "clients__detail");
            VisualElement trust = head.Box("clients__confiance");
            VisualElement line = trust.Box("clients__confiance-ligne");
            line.Text("Confiance", "clients__confiance-titre");
            _trustValue = line.Text("", "clients__confiance-valeur").Named("clients-confiance");
            _trust = trust.Gauge("clients__jauge");
            _trustDetail = trust.Text("", "clients__detail");
            _work = body.Box("clients__contrat");
            _offers = body.Box("clients__demandes");
        }

        public override void Refresh()
        {
            IReadOnlyPlayerClients clients = Profile.Clients;
            _trustValue.text = $"{clients.Trust} sur {ClientCatalog.MaxTrust}";
            _trust.Fill(clients.Trust / (double)ClientCatalog.MaxTrust);
            _trustDetail.text = clients.Trust > 0 ? $"Vous êtes payé {clients.Trust / 2} % de plus. Contrats livrés : {clients.Delivered}" : "Livrez à temps pour être mieux payé.";
            ShowWork();
            ShowOffers();
            Tick();
        }

        public override void Tick()
        {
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
            _offers.Text("Demandes", "etiquette");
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

        private static void Figure(VisualElement card, string label, string value, bool isBad)
        {
            VisualElement line = card.Box("client__ligne");
            line.Text(label, "client__libelle");
            line.Text(value, isBad ? "client__valeur client__valeur--alerte" : "client__valeur");
        }
    }
}
