using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    public enum ClientChange
    {
        /// <summary>De nouvelles demandes sont arrivées, ou d'autres sont reparties.</summary>
        OffersChanged = 0,
        Accepted,
        Delivered,
        /// <summary>Le délai est passé : le client est parti sans payer.</summary>
        Late,
        Abandoned,
        /// <summary>Les commandes de PC ont changé.</summary>
        OrdersChanged,
        OrderAccepted,
        OrderDelivered,
        OrderLate,
        OrderAbandoned,
        /// <summary>PC posé chez le client, puis chaque câble branché, puis mis en route.</summary>
        OrderSetUp,
        OrderConnected,
        OrderStarted
    }

    /// <summary>Travail proposé par un client, ou en cours.</summary>
    public interface IReadOnlyContract
    {
        ClientDefinition Client { get; }
        double Work { get; }
        Money Reward { get; }

        /// <summary>Temps accordé une fois le contrat accepté.</summary>
        double DelaySeconds { get; }
    }

    public interface IReadOnlyPlayerClients
    {
        IReadOnlyList<IReadOnlyContract> Offers { get; }

        /// <summary>Contrat en cours, ou null. Un seul à la fois.</summary>
        IReadOnlyContract Current { get; }

        /// <summary>De 0 à 1.</summary>
        double Progress { get; }
        double SecondsLeft { get; }

        /// <summary>Temps de calcul restant avec les PC allumés ; infini s'ils sont éteints.</summary>
        double SecondsToFinish { get; }

        /// <summary>Confiance des clients, de 0 à 100. Elle fait monter les prix.</summary>
        int Trust { get; }
        int Delivered { get; }
        CommandResult CanAccept(string clientId);
    }

    /// <summary>
    /// Clients d'un joueur : des demandes qui changent, et un contrat à la fois. Un contrat prend la moitié de la
    /// puissance des PC. Livré à temps, il paie et fait grandir la confiance ; en retard, il la fait baisser.
    /// </summary>
    public sealed class PlayerClients : IReadOnlyPlayerClients
    {
        public const int MaxOffers = 3;
        public const double RefillSeconds = 45, OfferSeconds = 600;

        private sealed class Contract : IReadOnlyContract
        {
            public ClientDefinition Client { get; set; }
            public double Work { get; set; }
            public Money Reward { get; set; }
            public double DelaySeconds { get; set; }

            /// <summary>Temps avant que la demande ne reparte.</summary>
            public double SecondsLeft;
        }

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly Func<IReadOnlyAiModel> _model;
        private readonly Func<double> _compute;
        private readonly List<Contract> _offers = new List<Contract>();
        private Contract _current;
        private double _workDone;
        private double _refill;
        private uint _random;

        public PlayerClients(Wallet wallet, PlayerProgress progress, Func<IReadOnlyAiModel> model, Func<double> compute, uint seed)
        {
            _wallet = wallet;
            _progress = progress;
            _model = model;
            _compute = compute;
            _random = seed == 0 ? 1u : seed;
        }

        /// <summary>Client concerné, ou null, puis somme payée.</summary>
        public event Action<ClientChange, ClientDefinition, Money> Changed;

        public IReadOnlyList<IReadOnlyContract> Offers => _offers;
        public IReadOnlyContract Current => _current;
        public double Progress => _current == null ? 0 : Math.Min(1, _workDone / _current.Work);
        public double SecondsLeft { get; private set; }
        public double SecondsToFinish => _current == null ? 0 : Speed <= 0 ? double.PositiveInfinity : (_current.Work - _workDone) / Speed;
        public int Trust { get; private set; }
        public int Delivered { get; private set; }

        /// <summary>Part de la puissance qui reste à l'entraînement de l'IA.</summary>
        public double TrainingShare => _current == null ? 1 : 1 - ClientCatalog.ComputeShare;

        private double Speed => _compute() * ClientCatalog.ComputeShare;
        private int Version => _model()?.Version ?? 0;

        public CommandResult CanAccept(string clientId)
        {
            if (_offers.All(offer => offer.Client.Id != clientId)) return Rejected(RejectionReason.UnknownOffer);
            if (_current != null) return Rejected(RejectionReason.ContractInProgress);
            return _compute() <= 0 ? Rejected(RejectionReason.NoComputerRunning) : CommandResult.Accepted;
        }

        public CommandResult Accept(string clientId)
        {
            CommandResult result = CanAccept(clientId);
            if (!result.IsAccepted) return result;
            _current = _offers.First(offer => offer.Client.Id == clientId);
            _offers.Remove(_current);
            _workDone = 0;
            SecondsLeft = _current.DelaySeconds;
            Changed?.Invoke(ClientChange.Accepted, _current.Client, Money.Zero);
            return CommandResult.Accepted;
        }

        public CommandResult Abandon()
        {
            if (_current == null) return Rejected(RejectionReason.NoContract);
            End(ClientChange.Abandoned, -ClientCatalog.AbandonedTrust);
            return CommandResult.Accepted;
        }

        internal void Advance(double seconds)
        {
            AdvanceOffers(seconds);
            if (_current == null) return;
            _workDone += Speed * seconds;
            SecondsLeft -= seconds;
            if (_workDone >= _current.Work) Deliver();
            else if (SecondsLeft <= 0) End(ClientChange.Late, -ClientCatalog.LateTrust);
        }

        private void Deliver()
        {
            Money reward = _current.Reward;
            Delivered++;
            _wallet.Credit(reward, TransactionReason.Contract);
            End(ClientChange.Delivered, ClientCatalog.DeliveredTrust, reward);
            _progress.Add(_progress.ExperienceFor(reward));
        }

        private void End(ClientChange change, int trust, Money reward = default)
        {
            ClientDefinition client = _current.Client;
            _current = null;
            _workDone = SecondsLeft = 0;
            Trust = Math.Max(0, Math.Min(ClientCatalog.MaxTrust, Trust + trust));
            Changed?.Invoke(change, client, reward);
        }

        private void AdvanceOffers(double seconds)
        {
            if (Version < 1) return;
            bool changed = false;
            for (int i = _offers.Count - 1; i >= 0; i--)
            {
                _offers[i].SecondsLeft -= seconds;
                if (_offers[i].SecondsLeft > 0) continue;
                _offers.RemoveAt(i);
                changed = true;
            }
            _refill -= seconds;
            if (_refill <= 0 && _offers.Count < MaxOffers)
            {
                changed |= AddOffer();
                _refill = RefillSeconds;
            }
            if (changed) Changed?.Invoke(ClientChange.OffersChanged, null, Money.Zero);
        }

        private bool AddOffer()
        {
            IReadOnlyAiModel model = _model();
            ClientDefinition[] free = ClientCatalog.All.Where(client => client.Kind == model.Kind && client.MinVersion <= model.Version
                && _current?.Client != client && _offers.All(offer => offer.Client != client)).ToArray();
            if (free.Length == 0) return false;
            ClientDefinition chosen = free[(int)(Random() * free.Length)];
            _offers.Add(new Contract
            {
                Client = chosen, Work = ClientCatalog.Work(chosen.Size, model.Version), Reward = _progress.Local(ClientCatalog.Reward(chosen.Size, model.Version, Trust)),
                DelaySeconds = ClientCatalog.Delay(chosen.Size), SecondsLeft = OfferSeconds
            });
            return true;
        }

        private double Random()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / (uint.MaxValue + 1.0);
        }

        internal void Reset()
        {
            _offers.Clear();
            _current = null;
            _workDone = _refill = SecondsLeft = 0;
            Trust = Delivered = 0;
        }

        internal ClientsSave CreateSave() => new ClientsSave
        {
            random = _random, refill = _refill, trust = Trust, delivered = Delivered, offers = _offers.Select(Write).ToList(),
            hasContract = _current != null, contract = _current == null ? new ContractSave() : Write(_current), workDone = _workDone, secondsLeft = SecondsLeft
        };

        internal void Restore(ClientsSave save)
        {
            if (save == null || save.random == 0) return; // partie d'avant la version 0.9.0
            _random = unchecked((uint)save.random);
            if (_random == 0) _random = 1;
            _refill = Positive(save.refill);
            Trust = Math.Max(0, Math.Min(ClientCatalog.MaxTrust, save.trust));
            Delivered = Math.Max(0, save.delivered);
            foreach (ContractSave entry in save.offers ?? new List<ContractSave>())
                if (Read(entry) is Contract offer && _offers.Count < MaxOffers && _offers.All(other => other.Client != offer.Client)) _offers.Add(offer);
            if (!save.hasContract) return;
            _current = Read(save.contract);
            if (_current == null) return;
            _workDone = Positive(save.workDone);
            SecondsLeft = Math.Min(Positive(save.secondsLeft), _current.DelaySeconds);
        }

        private static ContractSave Write(Contract contract) => new ContractSave
        {
            client = contract.Client.Id, work = contract.Work, rewardCents = contract.Reward.Cents, delay = contract.DelaySeconds, secondsLeft = contract.SecondsLeft
        };

        private static Contract Read(ContractSave entry)
        {
            ClientDefinition client = ClientCatalog.Find(entry?.client);
            if (client == null || !(entry.work > 0) || entry.rewardCents <= 0 || !(entry.delay > 0)) return null;
            return new Contract { Client = client, Work = entry.work, Reward = Money.FromCents(entry.rewardCents), DelaySeconds = entry.delay, SecondsLeft = Positive(entry.secondsLeft) };
        }

        private static double Positive(double value) => value > 0 ? value : 0;
        private static CommandResult Rejected(RejectionReason reason) => CommandResult.Rejected(reason);
    }
}
