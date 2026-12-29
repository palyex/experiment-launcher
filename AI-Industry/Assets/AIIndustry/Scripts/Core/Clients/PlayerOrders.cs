using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Câbles à brancher chez un client.</summary>
    [Flags]
    public enum CustomerCable
    {
        None = 0,
        Power = 1,
        Network = 2,
        Screen = 4,
        All = Power | Network | Screen
    }

    /// <summary>PC demandé par un habitant.</summary>
    public interface IReadOnlyPcOrder
    {
        CustomerDefinition Customer { get; }

        /// <summary>Puissance et mémoire pour l'IA que le PC doit avoir, au moins.</summary>
        int Compute { get; }
        int AiMemory { get; }
        Money Reward { get; }
        bool IsAccepted { get; }

        /// <summary>Vrai si seul un mini PC convient.</summary>
        bool WantsMini { get; }

        /// <summary>Temps restant pour livrer, ou avant que la demande ne reparte.</summary>
        double SecondsLeft { get; }

        /// <summary>PC posé chez lui, en cours d'installation, ou null. Le délai ne court plus.</summary>
        IReadOnlyComputer Installed { get; }
        CustomerCable Cables { get; }

        /// <summary>Avancement du premier démarrage, de 0 à 1. Zéro tant qu'il n'est pas lancé.</summary>
        double Boot { get; }

        /// <summary>« None » si ce PC convient, sinon ce qui ne va pas.</summary>
        RejectionReason Check(IReadOnlyComputerBuild build);
    }

    /// <summary>Ce qu'une livraison a rapporté.</summary>
    public readonly struct DeliveryReceipt
    {
        internal DeliveryReceipt(CustomerDefinition customer, Money price, Money tip, int stars, double wear, int tour, bool isFast)
        {
            IsFast = isFast;
            Customer = customer;
            Price = price;
            Tip = tip;
            Stars = stars;
            Wear = wear;
            Tour = tour;
        }

        public CustomerDefinition Customer { get; }

        /// <summary>Prix payé pour le PC, puis pourboire.</summary>
        public Money Price { get; }
        public Money Tip { get; }
        public int Stars { get; }
        public double Wear { get; }

        /// <summary>Vrai s'il restait plus de la moitié du délai.</summary>
        public bool IsFast { get; }

        /// <summary>Rang dans la tournée, à partir de 1.</summary>
        public int Tour { get; }
    }

    public interface IReadOnlyPlayerOrders
    {
        /// <summary>Dernière livraison faite pendant cette partie, ou null.</summary>
        DeliveryReceipt? Last { get; }

        /// <summary>Avis des clients : leur nombre et leur moyenne sur 5.</summary>
        int Reviews { get; }
        double Rating { get; }

        /// <summary>Tournée en cours : livraisons enchaînées, et temps pour faire la suivante. Zéro s'il n'y en a pas.</summary>
        int Tour { get; }
        double TourSecondsLeft { get; }

        /// <summary>Commandes proposées ou en cours en même temps. Une bonne réputation en amène davantage.</summary>
        int Capacity { get; }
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
        public const int MaxOrders = 9;
        private const int FirstOrders = 4;
        private const double RefillSeconds = 40, OfferSeconds = 900;

        private sealed class Order : IReadOnlyPcOrder
        {
            public CustomerDefinition Customer { get; set; }
            public int Compute { get; set; }
            public int AiMemory { get; set; }
            public Money Reward { get; set; }
            public bool IsAccepted { get; set; }
            public bool WantsMini { get; set; }
            public double SecondsLeft { get; set; }
            public IReadOnlyComputer Installed { get; set; }
            public CustomerCable Cables { get; set; }
            public double BootLeft { get; set; }
            public double Boot => BootLeft > 0 ? 1 - BootLeft / OrderCatalog.BootSeconds : 0;

            public RejectionReason Check(IReadOnlyComputerBuild build)
            {
                // Les câbles muraux restent au joueur : le client a les siens.
                RejectionReason fault = build.FindFaults().FirstOrDefault(item => item != RejectionReason.MissingPowerCord && item != RejectionReason.MissingNetworkCable && item != RejectionReason.CordUnplugged);
                if (fault != RejectionReason.None) return fault;
                if (build.IsSealed) return RejectionReason.SealedEdition;
                if (WantsMini && !build.IsMini) return RejectionReason.MiniOnly;
                return build.IsServer ? RejectionReason.WrongMachineKind : build.Compute < Compute || build.AiMemory < AiMemory ? RejectionReason.OrderTooWeak : RejectionReason.None;
            }
        }

        private readonly Wallet _wallet;
        private readonly PlayerProgress _progress;
        private readonly PlayerHardware _hardware;
        private readonly Func<ProductDefinition, RejectionReason> _checkUnlocked;
        private readonly List<Order> _orders = new List<Order>();
        /// <summary>Commerciaux de l'entreprise, et leur rapidité : ils amènent plus de commandes, plus souvent.</summary>
        internal Func<(int Count, double Speed)> Sellers = () => (0, 0);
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
        public DeliveryReceipt? Last { get; private set; }
        public int Reviews { get; private set; }
        private double _stars;
        public double Rating => Reviews == 0 ? 0 : _stars / Reviews;
        public int Tour { get; private set; }
        public double TourSecondsLeft { get; private set; }
        public int Capacity => FirstOrders + (Reviews >= 4 && Rating >= 4 ? 1 : 0) + (Reviews >= 12 && Rating >= 4.5 ? 1 : 0) + Sellers().Count;

        private void Review(int stars)
        {
            Reviews++;
            _stars += stars;
        }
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
            if (order.Installed != null) return CommandResult.Rejected(RejectionReason.BeingInstalled);
            Review(2);
            Remove(order, ClientChange.OrderAbandoned);
            return CommandResult.Accepted;
        }

        /// <summary>Retire une commande pour la confier à l'atelier. Null si elle n'existe pas.</summary>
        internal IReadOnlyPcOrder Take(string customerId)
        {
            Order order = Get(customerId);
            if (order?.Installed != null) return null;
            if (order != null) Remove(order, ClientChange.OrdersChanged);
            return order;
        }

        /// <summary>Vérifie que le PC porté convient à ce client.</summary>
        private RejectionReason CheckCarried(Order order)
        {
            if (order == null || !order.IsAccepted) return RejectionReason.NoContract;
            if (order.Installed != null) return RejectionReason.BeingInstalled;
            IReadOnlyComputer carried = _hardware.CarriedMachine;
            return carried == null ? RejectionReason.HandsEmpty : order.Check(carried.Build);
        }

        /// <summary>Pose sur le bureau du client le PC que le joueur a dans les bras. Il est arrivé à temps : le délai s'arrête.</summary>
        internal CommandResult SetUp(string customerId)
        {
            Order order = Get(customerId);
            RejectionReason reason = CheckCarried(order);
            if (reason != RejectionReason.None) return CommandResult.Rejected(reason);
            if (!order.Customer.WantsInstall) return Deliver(customerId);
            order.Installed = _hardware.LeaveAt(customerId);
            Changed?.Invoke(ClientChange.OrderSetUp, order.Customer, Money.Zero);
            return CommandResult.Accepted;
        }

        internal CommandResult Connect(string customerId, CustomerCable cable)
        {
            Order order = Get(customerId);
            if (order?.Installed == null) return CommandResult.Rejected(RejectionReason.NoContract);
            if (cable != CustomerCable.Power && cable != CustomerCable.Network && cable != CustomerCable.Screen) return CommandResult.Rejected(RejectionReason.UnknownItem);
            if ((order.Cables & cable) != 0) return CommandResult.Rejected(RejectionReason.AlreadyConnected);
            order.Cables |= cable;
            Changed?.Invoke(ClientChange.OrderConnected, order.Customer, Money.Zero);
            return CommandResult.Accepted;
        }

        /// <summary>
        /// Remet le PC au client. Sur le pas de la porte, il paie tout de suite ; s'il fait entrer, on démarre le PC posé et branché,
        /// et il paie une fois son IA installée.
        /// </summary>
        internal CommandResult Deliver(string customerId)
        {
            Order order = Get(customerId);
            if (order?.Installed != null)
            {
                if (order.BootLeft > 0) return CommandResult.Rejected(RejectionReason.BeingInstalled);
                if (order.Cables != CustomerCable.All) return CommandResult.Rejected(RejectionReason.CablesMissing);
                order.BootLeft = OrderCatalog.BootSeconds;
                Changed?.Invoke(ClientChange.OrderStarted, order.Customer, Money.Zero);
                return CommandResult.Accepted;
            }
            RejectionReason reason = CheckCarried(order);
            if (reason != RejectionReason.None) return CommandResult.Rejected(reason);
            return order.Customer.WantsInstall ? CommandResult.Rejected(RejectionReason.InstallFirst) : Complete(order, _hardware.CarriedMachine);
        }

        private CommandResult Complete(Order order, IReadOnlyComputer computer)
        {
            double wear = computer.Wear, left = order.SecondsLeft / OrderCatalog.DeliverySeconds;
            int tour = Tour + 1, stars = OrderCatalog.Stars(left, wear);
            Money price = Share(order.Reward, OrderCatalog.PaidShare(wear)), tip = Share(order.Reward, OrderCatalog.TipShare(left, wear, tour)), reward = price + tip;
            CommandResult paid = _wallet.Credit(reward, TransactionReason.Contract);
            if (!paid.IsAccepted) return paid;
            _hardware.Sell(computer.Id);
            Delivered++;
            Review(stars);
            Tour = tour;
            TourSecondsLeft = OrderCatalog.TourSeconds;
            Last = new DeliveryReceipt(order.Customer, price, tip, stars, wear, tour, left >= OrderCatalog.FastShare);
            Remove(order, ClientChange.OrderDelivered, reward);
            _progress.Add(_progress.ExperienceFor(reward));
            return paid;
        }

        internal void Advance(double seconds)
        {
            if (!RegionCatalog.Of(_progress.Premises).HasOrders) return;
            if (Tour > 0 && (TourSecondsLeft -= seconds) <= 0) (Tour, TourSecondsLeft) = (0, 0);
            foreach (Order order in _orders.ToArray())
            {
                if (order.Installed != null) // on est chez lui : il ne regarde plus l'heure
                {
                    if (order.BootLeft > 0 && (order.BootLeft -= seconds) <= 0) Complete(order, order.Installed);
                    continue;
                }
                order.SecondsLeft -= seconds;
                if (order.SecondsLeft > 0) continue;
                if (order.IsAccepted) Review(1);
                Remove(order, order.IsAccepted ? ClientChange.OrderLate : ClientChange.OrdersChanged);
            }
            _refill -= seconds;
            if (_refill > 0 || _orders.Count >= Capacity) return;
            _refill = RefillSeconds / (1 + 2 * Sellers().Speed);
            Add();
        }

        internal void Reset()
        {
            _orders.Clear();
            _refill = TourSecondsLeft = _stars = 0;
            Delivered = Reviews = Tour = 0;
            Last = null;
        }

        private void Add()
        {
            CustomerDefinition[] free = OrderCatalog.In(RegionCatalog.Of(_progress.Premises).Region).Where(customer => Get(customer.Id) == null).ToArray();
            if (free.Length == 0) return;
            CustomerDefinition customer = free[(int)(Random() * free.Length)];
            IReadOnlyList<ProductKit> models = customer.WantsMini ? OrderCatalog.Minis(_checkUnlocked) : OrderCatalog.Models(_checkUnlocked);
            if (models.Count == 0) return;
            // Les trois plus beaux PC que le joueur sait construire : les commandes suivent sa progression.
            ProductKit model = models[models.Count - 1 - (int)(Random() * Math.Min(3, models.Count))];
            _orders.Add(new Order
            {
                Customer = customer, WantsMini = customer.WantsMini, Compute = OrderCatalog.Compute(model), AiMemory = OrderCatalog.Memory(model), Reward = _progress.Local(OrderCatalog.Reward(model)), SecondsLeft = OfferSeconds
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

        private static Money Share(Money price, double share) => Money.FromCents((long)Math.Round(price.Cents * share / 100) * 100);

        internal OrdersSave CreateSave() => new OrdersSave
        {
            random = _random, refill = _refill, delivered = Delivered, reviews = Reviews, stars = _stars, streak = Tour, streakLeft = TourSecondsLeft,
            orders = _orders.Select(order => new OrderSave { customer = order.Customer.Id, compute = order.Compute, memory = order.AiMemory, rewardCents = order.Reward.Cents, accepted = order.IsAccepted, secondsLeft = order.SecondsLeft, cables = (int)order.Cables, boot = order.BootLeft }).ToList()
        };

        internal void Restore(OrdersSave save)
        {
            Read(save);
            _hardware.BringBack(id => Get(id)?.Installed != null);
        }

        private void Read(OrdersSave save)
        {
            if (save == null || save.random == 0) return;
            _random = unchecked((uint)save.random);
            if (_random == 0) _random = 1u;
            _refill = save.refill > 0 ? Math.Min(save.refill, RefillSeconds) : 0;
            Delivered = Math.Max(0, save.delivered);
            Reviews = Math.Max(0, save.reviews);
            _stars = EnergyCatalog.Clamp(save.stars, Reviews, 5.0 * Reviews);
            TourSecondsLeft = EnergyCatalog.Clamp(save.streakLeft, 0, OrderCatalog.TourSeconds);
            Tour = TourSecondsLeft > 0 ? Math.Max(0, save.streak) : 0;
            foreach (OrderSave entry in save.orders ?? new List<OrderSave>())
            {
                CustomerDefinition customer = OrderCatalog.Find(entry?.customer);
                if (customer == null || Get(customer.Id) != null || _orders.Count >= MaxOrders || entry.compute < 1 || entry.memory < 0 || entry.rewardCents <= 0 || !(entry.secondsLeft > 0)) continue;
                var order = new Order
                {
                    Customer = customer, WantsMini = customer.WantsMini, Compute = entry.compute, AiMemory = entry.memory, Reward = Money.FromCents(entry.rewardCents), IsAccepted = entry.accepted,
                    SecondsLeft = Math.Min(entry.secondsLeft, entry.accepted ? OrderCatalog.DeliverySeconds : OfferSeconds)
                };
                _orders.Add(order);
                // Installation commencée : elle reprend si le PC est bien là et s'il convient.
                IReadOnlyComputer left = _hardware.Computers.FirstOrDefault(computer => computer.AtCustomer == customer.Id);
                if (left == null || !order.IsAccepted || !customer.WantsInstall || order.Check(left.Build) != RejectionReason.None) continue;
                order.Installed = left;
                order.Cables = (CustomerCable)entry.cables & CustomerCable.All;
                order.BootLeft = order.Cables == CustomerCable.All ? EnergyCatalog.Clamp(entry.boot, 0, OrderCatalog.BootSeconds) : 0;
            }
        }
    }
}
