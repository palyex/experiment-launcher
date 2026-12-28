using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>PC demandé par un habitant.</summary>
    public interface IReadOnlyPcOrder
    {
        CustomerDefinition Customer { get; }

        /// <summary>Puissance et mémoire pour l'IA que le PC doit avoir, au moins.</summary>
        int Compute { get; }
        int AiMemory { get; }
        Money Reward { get; }
        bool IsAccepted { get; }

        /// <summary>Temps restant pour livrer, ou avant que la demande ne reparte.</summary>
        double SecondsLeft { get; }

        /// <summary>« None » si ce PC convient, sinon ce qui ne va pas.</summary>
        RejectionReason Check(IReadOnlyComputerBuild build);
    }

    public interface IReadOnlyPlayerOrders
    {
        IReadOnlyList<IReadOnlyPcOrder> All { get; }
        int Delivered { get; }
        IReadOnlyPcOrder Find(string customerId);
    }

    /// <summary>
    /// Commandes de PC : on accepte, on monte le PC, on le charge dans son véhicule et on le livre à l'adresse du client.
    /// Le trajet n'est que visuel, mais la partie sait quel PC est chargé, porté ou vendu.
    /// </summary>
    public sealed class PlayerOrders : IReadOnlyPlayerOrders
    {
        public const int MaxOrders = 4;
        private const double RefillSeconds = 40, OfferSeconds = 900;

        private sealed class Order : IReadOnlyPcOrder
        {
            public CustomerDefinition Customer { get; set; }
            public int Compute { get; set; }
            public int AiMemory { get; set; }
            public Money Reward { get; set; }
            public bool IsAccepted { get; set; }
            public double SecondsLeft { get; set; }

            public RejectionReason Check(IReadOnlyComputerBuild build)
            {
                // Les câbles muraux restent au joueur : le client a les siens.
                RejectionReason fault = build.FindFaults().FirstOrDefault(item => item != RejectionReason.MissingPowerCord && item != RejectionReason.MissingNetworkCable && item != RejectionReason.CordUnplugged);
                if (fault != RejectionReason.None) return fault;
                if (build.IsSealed) return RejectionReason.SealedEdition;
                return build.IsServer ? RejectionReason.WrongMachineKind : build.Compute < Compute || build.AiMemory < AiMemory ? RejectionReason.OrderTooWeak : RejectionReason.None;
            }
        }

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly PlayerHardware _hardware;
        private readonly Func<ProductDefinition, RejectionReason> _checkUnlocked;
        private readonly List<Order> _orders = new List<Order>();
        private double _refill;
        private uint _random;

        internal PlayerOrders(Wallet wallet, PlayerProgress progress, PlayerHardware hardware, Func<ProductDefinition, RejectionReason> checkUnlocked, uint seed)
        {
            _wallet = wallet;
            _progress = progress;
            _hardware = hardware;
            _checkUnlocked = checkUnlocked;
            _random = seed == 0 ? 1u : seed;
        }

        /// <summary>Client concerné, ou null, puis somme payée.</summary>
        public event Action<ClientChange, CustomerDefinition, Money> Changed;

        public IReadOnlyList<IReadOnlyPcOrder> All => _orders;
        public int Delivered { get; private set; }
        public IReadOnlyPcOrder Find(string customerId) => Get(customerId);
        private Order Get(string customerId) => _orders.Find(order => order.Customer.Id == customerId);

        internal CommandResult Accept(string customerId)
        {
            Order order = Get(customerId);
            if (order == null || order.IsAccepted) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            order.IsAccepted = true;
            order.SecondsLeft = OrderCatalog.DeliverySeconds;
            Changed?.Invoke(ClientChange.OrderAccepted, order.Customer, Money.Zero);
            return CommandResult.Accepted;
        }

        internal CommandResult Abandon(string customerId)
        {
            Order order = Get(customerId);
            if (order == null || !order.IsAccepted) return CommandResult.Rejected(RejectionReason.NoContract);
            Remove(order, ClientChange.OrderAbandoned);
            return CommandResult.Accepted;
        }

        /// <summary>Retire une commande pour la confier à l'atelier. Null si elle n'existe pas.</summary>
        internal IReadOnlyPcOrder Take(string customerId)
        {
            Order order = Get(customerId);
            if (order != null) Remove(order, ClientChange.OrdersChanged);
            return order;
        }

        /// <summary>Remet au client le PC que le joueur a dans les bras.</summary>
        internal CommandResult Deliver(string customerId)
        {
            Order order = Get(customerId);
            if (order == null || !order.IsAccepted) return CommandResult.Rejected(RejectionReason.NoContract);
            IReadOnlyComputer carried = _hardware.CarriedMachine;
            if (carried == null) return CommandResult.Rejected(RejectionReason.HandsEmpty);
            RejectionReason reason = order.Check(carried.Build);
            if (reason != RejectionReason.None) return CommandResult.Rejected(reason);
            Money reward = order.Reward;
            CommandResult paid = _wallet.Credit(reward, TransactionReason.Contract);
            if (!paid.IsAccepted) return paid;
            _hardware.SellCarried();
            Delivered++;
            Remove(order, ClientChange.OrderDelivered, reward);
            _progress.Add(_progress.ExperienceFor(reward));
            return paid;
        }

        internal void Advance(double seconds)
        {
            if (!RegionCatalog.Of(_progress.Premises).HasOrders) return;
            foreach (Order order in _orders.ToArray())
            {
                order.SecondsLeft -= seconds;
                if (order.SecondsLeft <= 0) Remove(order, order.IsAccepted ? ClientChange.OrderLate : ClientChange.OrdersChanged);
            }
            _refill -= seconds;
            if (_refill > 0 || _orders.Count >= MaxOrders) return;
            _refill = RefillSeconds;
            Add();
        }

        internal void Reset()
        {
            _orders.Clear();
            _refill = 0;
            Delivered = 0;
        }

        private void Add()
        {
            IReadOnlyList<ProductKit> models = OrderCatalog.Models(_checkUnlocked);
            CustomerDefinition[] free = OrderCatalog.All.Where(customer => Get(customer.Id) == null).ToArray();
            if (models.Count == 0 || free.Length == 0) return;
            // Les trois plus beaux PC que le joueur sait construire : les commandes suivent sa progression.
            ProductKit model = models[models.Count - 1 - (int)(Random() * Math.Min(3, models.Count))];
            _orders.Add(new Order
            {
                Customer = free[(int)(Random() * free.Length)], Compute = OrderCatalog.Compute(model), AiMemory = OrderCatalog.Memory(model), Reward = _progress.Local(OrderCatalog.Reward(model)), SecondsLeft = OfferSeconds
            });
            Changed?.Invoke(ClientChange.OrdersChanged, null, Money.Zero);
        }

        private void Remove(Order order, ClientChange change, Money reward = default)
        {
            _orders.Remove(order);
            Changed?.Invoke(change, change == ClientChange.OrdersChanged ? null : order.Customer, reward);
        }

        private double Random()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / (uint.MaxValue + 1.0);
        }

        internal OrdersSave CreateSave() => new OrdersSave
        {
            random = _random, refill = _refill, delivered = Delivered,
            orders = _orders.Select(order => new OrderSave { customer = order.Customer.Id, compute = order.Compute, memory = order.AiMemory, rewardCents = order.Reward.Cents, accepted = order.IsAccepted, secondsLeft = order.SecondsLeft }).ToList()
        };

        internal void Restore(OrdersSave save)
        {
            if (save == null || save.random == 0) return;
            _random = unchecked((uint)save.random);
            if (_random == 0) _random = 1u;
            _refill = save.refill > 0 ? Math.Min(save.refill, RefillSeconds) : 0;
            Delivered = Math.Max(0, save.delivered);
            foreach (OrderSave entry in save.orders ?? new List<OrderSave>())
            {
                CustomerDefinition customer = OrderCatalog.Find(entry?.customer);
                if (customer == null || Get(customer.Id) != null || _orders.Count >= MaxOrders || entry.compute < 1 || entry.memory < 0 || entry.rewardCents <= 0 || !(entry.secondsLeft > 0)) continue;
                _orders.Add(new Order
                {
                    Customer = customer, Compute = entry.compute, AiMemory = entry.memory, Reward = Money.FromCents(entry.rewardCents), IsAccepted = entry.accepted,
                    SecondsLeft = Math.Min(entry.secondsLeft, entry.accepted ? OrderCatalog.DeliverySeconds : OfferSeconds)
                });
            }
        }
    }
}
