using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Messages courts en haut à droite, dont les raisons de refus d'une action.</summary>
    internal sealed class NotificationView
    {
        private const int MaxVisible = 4;
        private const long DurationMs = 4200;
        private const long FadeMs = 220;

        private readonly VisualElement _container;
        private readonly LocalGame _game;
        private readonly Multiplayer _shared;
        private readonly Dictionary<PlayerId, string> _present = new Dictionary<PlayerId, string>();

        public NotificationView(VisualElement root, LocalGame game)
        {
            _container = root.Q("notifications");
            _game = game;
            game.Notifications.Posted += OnPosted;
            game.Gateway.CommandRejected += OnRejected;
            game.Gateway.HardwareChanged += OnHardwareChanged;
            game.Gateway.LabChanged += OnLabChanged;
            game.Gateway.EnergyChanged += OnEnergyChanged;
            game.Gateway.ProgressChanged += OnProgressChanged;
            game.Gateway.ClientsChanged += OnClientsChanged;
            game.Gateway.MarketChanged += OnMarketChanged;
            game.Gateway.MoneyChanged += OnMoneyChanged;
            game.Gateway.StaffChanged += OnStaffChanged;
            game.Gateway.ShowcaseChanged += OnShowcaseChanged;
            game.Gateway.BonusReceived += OnBonusReceived;
            _shared = Multiplayer.Current;
            if (_shared == null) return;
            foreach (PlayerId id in _shared.Game.Players) _present[id] = _shared.Game.NameOf(id);
            _shared.PlayersChanged += OnPlayersChanged;
            _shared.ChatReceived += OnChatReceived;
        }

        public void Dispose()
        {
            _game.Notifications.Posted -= OnPosted;
            _game.Gateway.CommandRejected -= OnRejected;
            _game.Gateway.HardwareChanged -= OnHardwareChanged;
            _game.Gateway.LabChanged -= OnLabChanged;
            _game.Gateway.EnergyChanged -= OnEnergyChanged;
            _game.Gateway.ProgressChanged -= OnProgressChanged;
            _game.Gateway.ClientsChanged -= OnClientsChanged;
            _game.Gateway.MarketChanged -= OnMarketChanged;
            _game.Gateway.MoneyChanged -= OnMoneyChanged;
            _game.Gateway.StaffChanged -= OnStaffChanged;
            _game.Gateway.ShowcaseChanged -= OnShowcaseChanged;
            _game.Gateway.BonusReceived -= OnBonusReceived;
            if (_shared == null) return;
            _shared.PlayersChanged -= OnPlayersChanged;
            _shared.ChatReceived -= OnChatReceived;
        }

        private void OnPlayersChanged()
        {
            foreach (PlayerId id in _shared.Game.Players.Where(id => !_present.ContainsKey(id)))
            {
                _present[id] = _shared.Game.NameOf(id);
                Show($"{_present[id]} arrive dans la partie.", "users", "notification--succes");
            }
            foreach (PlayerId id in _present.Keys.Where(id => !_shared.Game.Has(id)).ToArray())
            {
                Show($"{_present[id]} a quitté la partie.", "users", "");
                _present.Remove(id);
            }
        }

        private void OnChatReceived(PlayerId id, string text)
        {
            if (id != _shared.LocalPlayer) Show($"{_shared.Game.NameOf(id)} : {text}", "message-square-text", "");
        }

        private void OnMoneyChanged(MoneyChanged change)
        {
            if (change.Player != _game.Gateway.LocalPlayer || change.Transaction.Reason != TransactionReason.Gift) return;
            Money amount = change.Transaction.Amount;
            if (amount.IsPositive) Show($"Un ami vous offre {amount}.", "gift", "notification--succes");
            else Show($"Vous avez offert {-amount}.", "gift", "");
        }

        private void OnStaffChanged(StaffChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == StaffChange.Hired) Show($"{change.Employee.Name} rejoint votre équipe.", "users", "notification--succes");
            else if (change.Change == StaffChange.Dismissed) Show($"{change.Employee.Name} quitte votre équipe.", "user-x", "");
            else if (change.Change == StaffChange.Sold) Show($"{change.Employee.Name} a livré {change.Customer.Name}. Il vous reste {change.Amount}.", "package-check", "notification--succes");
        }

        private void OnShowcaseChanged(ShowcaseChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            if (change.Change == ShowcaseChange.CarpenterCalled) Show("Émile, le menuisier, est en route.", "truck", "");
            else if (change.Change == ShowcaseChange.Installed) Show("Votre vitrine est posée. Ouvrez-la avec un PC dans les bras pour l'exposer.", "sparkles", "notification--succes");
        }

        private void OnPosted(string message) => Show(message, "info", "");
        private void OnRejected(RejectionReason reason) => Show(RejectionTexts.For(reason), "triangle-alert", "notification--refus");

        private void OnHardwareChanged(HardwareChanged change)
        {
            string name = change.Item?.Product.Name;
            if (change.Owner == _game.Gateway.LocalPlayer && change.By != change.Owner && change.Change == HardwareChange.Ordered)
                Show($"{FriendTexts.NameOf(change.By)} commande {(name != null ? name : "du matériel")} pour vous, avec votre argent.", "shopping-cart", "");
            if (change.Owner == _game.Gateway.LocalPlayer && change.By != change.Owner && change.Change == HardwareChange.HelperGone)
                Show($"{FriendTexts.NameOf(change.By)} ne vous aide plus. Ce qui était dans ses mains est posé chez vous.", "package", "");
            if (change.By != _game.Gateway.LocalPlayer) return;
            switch (change.Change)
            {
                case HardwareChange.Ordered: Show(change.Owner != change.By ? $"Commande passée. Livraison chez {FriendTexts.NameOf(change.Owner)}." : name != null ? $"{name}, commande passée. Livraison devant chez vous." : "Commande passée. Livraison devant chez vous.", "truck", ""); break;
                case HardwareChange.EditionDelivered: Show($"Votre {EditionCatalog.Find(change.Item.Product.Edition).Name} est chez vous, monté et branché.", "star", "notification--succes"); break;
                case HardwareChange.ServerDelivered: Show("Votre baie vous attend sur le quai, au rez-de-chaussée.", "server", "notification--succes"); break;
                case HardwareChange.Delivered: Show("Un livreur a déposé vos colis sur le parking.", "package", ""); break;
                case HardwareChange.Returned: Show($"{name} renvoyé et remboursé.", "rotate-ccw", ""); break;
                case HardwareChange.Loaded: Show("Chargé. Conduisez doucement : un PC craint les chocs.", "package-check", ""); break;
                case HardwareChange.BoxesThrown: Show("Cartons recyclés.", "trash-2", "notification--succes"); break;
                case HardwareChange.Unplugged: Show("Le câble est trop court : il est sorti de sa prise.", "plug", "notification--refus"); break;
                case HardwareChange.StripPlugged: Show($"Multiprise branchée : {change.Item.Product.Outlets} PC peuvent s'y brancher.", "plug", "notification--succes"); break;
                case HardwareChange.StripUnplugged: Show($"Cette multiprise n'a pas de courant : posez-la à moins de {change.Item.Product.LengthMm / 1000} m d'une prise murale libre.", "plug", "notification--refus"); break;
                case HardwareChange.Started: Show("C'est parti, la machine démarre.", "power", "notification--succes"); break;
            }
        }

        private void OnLabChanged(LabChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            switch (change.Change)
            {
                case LabChange.Created: Show($"{change.Model.Name} est née. Entraînez sa première version.", "sparkles", "notification--succes"); break;
                case LabChange.Started: Show($"{change.Model.Name} s'entraîne. Vous gagnez de l'argent chaque seconde.", "sparkles", ""); break;
                case LabChange.Trained: Show($"{change.Model.Name} a fini d'apprendre. Faites-lui passer son test.", "badge-check", "notification--succes"); break;
                case LabChange.Validated: Show($"{change.Model.Name} passe en version {change.Model.Version}.", "badge-check", "notification--succes"); break;
                case LabChange.Cancelled: Show("Entraînement abandonné.", "x", ""); break;
            }
        }

        // Une facture payée s'affiche déjà à côté du solde : pas de message.
        private void OnEnergyChanged(EnergyChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            switch (change.Change)
            {
                case EnergyChange.Overloaded: Show("Trop d'appareils en marche. Éteignez-en un, sinon le courant va sauter.", "zap", "notification--refus"); break;
                case EnergyChange.Tripped: Show("Le courant a sauté. Remettez-le au tableau électrique, près de la porte.", "zap", "notification--refus"); break;
                case EnergyChange.Slowed: Show("Un PC a trop chaud et ralentit. Rafraîchissez la pièce.", "flame", "notification--refus"); break;
                case EnergyChange.Recovered: Show("Le PC a refroidi. Il retrouve toute sa vitesse.", "thermometer", "notification--succes"); break;
                case EnergyChange.Overheated: Show("Un PC s'est arrêté pour ne pas griller. Laissez-le refroidir.", "flame", "notification--refus"); break;
                case EnergyChange.Unpaid: Show("Facture d'électricité impayée. Le reste sera prélevé la prochaine fois.", "receipt", "notification--refus"); break;
                case EnergyChange.ElectricianCalled: Show("L'électricien est en route.", "plug", ""); break;
                case EnergyChange.SocketAdded: Show("Une nouvelle prise est posée. Un PC de plus peut s'y brancher.", "plug", "notification--succes"); break;
                case EnergyChange.Upgraded: Show("Votre installation électrique est plus puissante.", "zap", "notification--succes"); break;
                case EnergyChange.Installed: Show("Installé chez vous. Il ne reste qu'à l'allumer.", "fan", "notification--succes"); break;
            }
        }

        private void OnClientsChanged(ClientsChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer || change.Client == null && change.Customer == null) return;
            string name = change.Customer?.Name ?? ClientText.For(change.Client).Name;
            switch (change.Change)
            {
                case ClientChange.Accepted: Show($"Contrat signé avec {name}. Gardez vos PC allumés.", "handshake", ""); break;
                case ClientChange.Delivered: Show($"{name} est ravi et vous paie {change.Reward}.", "handshake", "notification--succes"); break;
                case ClientChange.Late: Show($"Trop tard : {name} est parti sans payer.", "hourglass", "notification--refus"); break;
                case ClientChange.OrderAccepted: Show($"{name} compte sur vous. Le PC est à livrer {change.Customer.Address}.", "handshake", ""); break;
                case ClientChange.OrderDelivered: break; // le reçu de livraison le dit mieux : voir DeliveryView
                case ClientChange.OrderLate: Show($"Trop tard : {name} a acheté son PC ailleurs.", "hourglass", "notification--refus"); break;
                case ClientChange.OrderAbandoned: Show($"Commande annulée. {name} ne vous attend plus.", "x", ""); break;
                case ClientChange.Abandoned: Show("Contrat abandonné. Vos clients vous font un peu moins confiance.", "x", ""); break;
            }
        }

        private void OnMarketChanged(MarketChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer) return;
            string name = change.Buyer >= 0 ? BuyerText.Of(change.Buyer).Name : "";
            switch (change.Change)
            {
                case MarketChange.Listed: Show($"Annonce en ligne à {change.Amount}. Les acheteurs vont vous écrire.", "banknote", ""); break;
                case MarketChange.OfferReceived: Show($"{name} vous propose {change.Amount} pour votre PC. Répondez dans La Bonne Puce.", "message-square-text", "notification--succes"); break;
                case MarketChange.OfferRaised: Show($"{name} monte à {change.Amount}.", "trending-up", "notification--succes"); break;
                case MarketChange.BuyerLeft: Show($"{name} trouve ça trop cher et s'en va.", "user-x", "notification--refus"); break;
                case MarketChange.Sold: Show($"PC vendu à {name} pour {change.Amount}.", "handshake", "notification--succes"); break;
                case MarketChange.ListingLost: Show("Ce PC a changé : son annonce est retirée.", "x", "notification--refus"); break;
            }
        }

        private void OnBonusReceived(BonusReceived received)
        {
            if (received.Owner == _game.Gateway.LocalPlayer) Show($"{BonusTexts.Name(received.Gift)}. {BonusTexts.Detail(received.Gift)}", "gift", "notification--succes");
        }

        private void OnProgressChanged(ProgressChanged change)
        {
            if (change.Owner != _game.Gateway.LocalPlayer || !change.LevelUp) return;
            if (_game.Gateway.TryGetProfile(change.Owner, out IReadOnlyPlayerProfile profile))
                Show($"Niveau {profile.Progress.Level} atteint. Du nouveau matériel vous attend en boutique.", "star", "notification--niveau");
        }

        private void Show(string message, string icon, string look)
        {
            // Répéter la même action relance le message au lieu de l'empiler.
            for (int i = _container.childCount - 1; i >= 0; i--)
                if (_container[i].Q<Label>().text == message) _container.RemoveAt(i);
            while (_container.childCount >= MaxVisible) _container.RemoveAt(0);

            VisualElement card = _container.Box("notification");
            card.pickingMode = PickingMode.Ignore;
            if (look.Length > 0) card.AddToClassList(look);
            card.Icon(icon, "notification__ico");
            card.Text(message, "notification__texte");
            card.schedule.Execute(() => card.AddToClassList("notification--visible")).ExecuteLater(20);
            card.schedule.Execute(() => card.RemoveFromClassList("notification--visible")).ExecuteLater(DurationMs);
            card.schedule.Execute(card.RemoveFromHierarchy).ExecuteLater(DurationMs + FadeMs);
        }
    }
}
