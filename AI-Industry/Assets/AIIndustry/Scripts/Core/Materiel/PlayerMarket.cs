using System;
using System.Collections.Generic;
using System.Linq;

namespace AIIndustry.Core
{
    /// <summary>Prix demandé dans une annonce.</summary>
    public enum AskingPrice { Low = 0, Fair, High }

    /// <summary>Ce qui vient de se passer avec les annonces d'un joueur.</summary>
    public enum MarketChange
    {
        Listed = 0,
        Withdrawn,
        OfferReceived,
        /// <summary>L'acheteur a refusé la contre-proposition et s'en va.</summary>
        BuyerLeft,
        /// <summary>L'acheteur accepte de payer plus.</summary>
        OfferRaised,
        OfferDeclined,
        Sold,
        /// <summary>Le PC de l'annonce n'est plus en état d'être vendu.</summary>
        ListingLost
    }

    /// <summary>Proposition d'un acheteur.</summary>
    public interface IReadOnlyOffer
    {
        int Id { get; }

        /// <summary>Numéro de l'acheteur dans MarketCatalog.Buyers.</summary>
        int Buyer { get; }
        Money Amount { get; }
        double SecondsLeft { get; }

        /// <summary>Vrai si l'on a déjà négocié : c'est son dernier prix.</summary>
        bool IsFinal { get; }
    }

    /// <summary>Annonce : un PC du joueur, à vendre d'occasion.</summary>
    public interface IReadOnlyListing
    {
        int ComputerId { get; }
        Money Price { get; }
        AskingPrice Asking { get; }
        int Views { get; }
        IReadOnlyList<IReadOnlyOffer> Offers { get; }
    }

    public interface IReadOnlyPlayerMarket
    {
        IReadOnlyList<IReadOnlyListing> Listings { get; }
        int Sold { get; }
        IReadOnlyListing Find(int computerId);

        /// <summary>Prix d'une annonce pour ce PC.</summary>
        Money PriceOf(IReadOnlyComputer computer, AskingPrice asking);

        /// <summary>« None » si ce PC peut être mis en vente, sinon ce qui l'empêche.</summary>
        RejectionReason Check(IReadOnlyComputer computer);
    }

    /// <summary>Règles du marché de l'occasion.</summary>
    public static class MarketCatalog
    {
        /// <summary>Nombre d'acheteurs différents : leurs noms sont dans l'interface.</summary>
        public const int Buyers = 16;
        public const int MaxListings = 6, MaxOffers = 3;
        public const double OfferSeconds = 240;

        /// <summary>Part de la valeur des pièces demandée dans l'annonce.</summary>
        public static int PercentOf(AskingPrice asking) => asking == AskingPrice.Low ? 80 : asking == AskingPrice.Fair ? 95 : 110;

        /// <summary>Attente moyenne entre deux acheteurs.</summary>
        public static double SecondsBetweenBuyers(AskingPrice asking) => asking == AskingPrice.Low ? 18 : asking == AskingPrice.Fair ? 45 : 110;
    }

    /// <summary>
    /// Vente d'occasion : on met en ligne un PC monté, des acheteurs font une offre, on accepte, on refuse ou on négocie une fois.
    /// L'acheteur vient chercher le PC et ses pièces ; les câbles muraux restent au joueur.
    /// </summary>
    public sealed class PlayerMarket : IReadOnlyPlayerMarket
    {
        private sealed class Offer : IReadOnlyOffer
        {
            public int Id { get; set; }
            public int Buyer { get; set; }
            public Money Amount { get; set; }
            public double SecondsLeft { get; set; }
            public bool IsFinal { get; set; }
        }

        private sealed class Listing : IReadOnlyListing
        {
            public readonly List<Offer> All = new List<Offer>();
            public int ComputerId { get; set; }
            public Money Price { get; set; }
            public AskingPrice Asking { get; set; }
            public int Views { get; set; }
            public double NextBuyer { get; set; }
            public double NextView { get; set; }
            public IReadOnlyList<IReadOnlyOffer> Offers => All;
        }

        private readonly Wallet _wallet;
        private readonly PlayerHardware _hardware;
        private readonly Func<Money, Money> _localPrice;
        private readonly List<Listing> _listings = new List<Listing>();
        private uint _random;
        private int _lastOffer;

        internal PlayerMarket(Wallet wallet, PlayerHardware hardware, Func<Money, Money> localPrice, uint seed)
        {
            _wallet = wallet;
            _hardware = hardware;
            _localPrice = localPrice;
            _random = seed == 0 ? 1u : seed;
        }

        /// <summary>Ce qui a changé, l'acheteur concerné (ou -1) et la somme.</summary>
        public event Action<MarketChange, int, Money> Changed;

        public IReadOnlyList<IReadOnlyListing> Listings => _listings;
        public int Sold { get; private set; }
        public IReadOnlyListing Find(int computerId) => Get(computerId);
        private Listing Get(int computerId) => _listings.Find(item => item.ComputerId == computerId);

        public RejectionReason Check(IReadOnlyComputer computer)
        {
            if (computer == null) return RejectionReason.UnknownItem;
            if (computer.IsCarried) return RejectionReason.HandsFull;
            if (computer.AtCustomer != null) return RejectionReason.BeingInstalled;
            if (computer.Build.IsSealed) return RejectionReason.SealedEdition;
            // Les câbles muraux restent au joueur : un PC débranché se vend très bien.
            return computer.Build.FindFaults().FirstOrDefault(fault => fault != RejectionReason.MissingPowerCord && fault != RejectionReason.MissingNetworkCable && fault != RejectionReason.CordUnplugged);
        }

        public Money PriceOf(IReadOnlyComputer computer, AskingPrice asking)
        {
            Money parts = Money.Zero;
            foreach (ComponentCategory category in ComputerBuild.BuildOrder)
                if (!ComputerBuild.StaysWithOwner(category) && computer.Build.Installed(category) is IReadOnlyHardwareItem item) parts += _localPrice(item.Product.Price);
            return Share(parts, MarketCatalog.PercentOf(asking));
        }

        /// <summary>Pourcentage d'une somme, arrondi à l'euro : personne ne propose 412,37 €.</summary>
        private static Money Share(Money amount, int percent) => Money.FromEuros(Math.Max(1, amount.Cents / 100 * percent / 100));

        internal CommandResult List(int computerId, AskingPrice asking)
        {
            if (!Enum.IsDefined(typeof(AskingPrice), asking)) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            IReadOnlyComputer computer = _hardware.FindComputer(computerId);
            RejectionReason reason = Check(computer);
            if (reason != RejectionReason.None) return CommandResult.Rejected(reason);
            Listing listing = Get(computerId);
            if (listing == null)
            {
                if (_listings.Count >= MarketCatalog.MaxListings) return CommandResult.Rejected(RejectionReason.TooManyListings);
                _listings.Add(listing = new Listing { ComputerId = computerId });
            }
            else if (listing.Asking == asking) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            listing.Asking = asking;
            listing.Price = PriceOf(computer, asking);
            listing.All.Clear();
            listing.NextView = 2;
            listing.NextBuyer = Wait(asking);
            Changed?.Invoke(MarketChange.Listed, -1, listing.Price);
            return CommandResult.Accepted;
        }

        internal CommandResult Withdraw(int computerId)
        {
            if (_listings.RemoveAll(item => item.ComputerId == computerId) == 0) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            Changed?.Invoke(MarketChange.Withdrawn, -1, Money.Zero);
            return CommandResult.Accepted;
        }

        internal CommandResult Accept(int offerId)
        {
            if (!TryFind(offerId, out Listing listing, out Offer offer)) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            RejectionReason reason = Check(_hardware.FindComputer(listing.ComputerId));
            if (reason != RejectionReason.None) return CommandResult.Rejected(reason);
            CommandResult paid = _wallet.Credit(offer.Amount, TransactionReason.SecondHand);
            if (!paid.IsAccepted) return paid;
            _listings.Remove(listing);
            Sold++;
            _hardware.Sell(listing.ComputerId);
            Changed?.Invoke(MarketChange.Sold, offer.Buyer, offer.Amount);
            return paid;
        }

        internal CommandResult Decline(int offerId)
        {
            if (!TryFind(offerId, out Listing listing, out Offer offer)) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            listing.All.Remove(offer);
            Changed?.Invoke(MarketChange.OfferDeclined, offer.Buyer, offer.Amount);
            return CommandResult.Accepted;
        }

        /// <summary>Demande plus, une seule fois : l'acheteur monte son prix, ou s'en va.</summary>
        internal CommandResult Negotiate(int offerId)
        {
            if (!TryFind(offerId, out Listing listing, out Offer offer) || offer.IsFinal || offer.Amount >= listing.Price) return CommandResult.Rejected(RejectionReason.UnknownOffer);
            if (Random() < 0.35)
            {
                listing.All.Remove(offer);
                Changed?.Invoke(MarketChange.BuyerLeft, offer.Buyer, offer.Amount);
                return CommandResult.Accepted;
            }
            long gap = (listing.Price - offer.Amount).Cents / 100;
            offer.Amount += Money.FromEuros(Math.Max(1, gap * (50 + (int)(Random() * 51)) / 100));
            offer.IsFinal = true;
            offer.SecondsLeft = MarketCatalog.OfferSeconds;
            Changed?.Invoke(MarketChange.OfferRaised, offer.Buyer, offer.Amount);
            return CommandResult.Accepted;
        }

        internal void Advance(double seconds)
        {
            foreach (Listing listing in _listings.ToArray())
            {
                IReadOnlyComputer computer = _hardware.FindComputer(listing.ComputerId);
                // Porté, il est seulement en train de changer de place.
                if (computer == null || !computer.IsCarried && (Check(computer) != RejectionReason.None || PriceOf(computer, listing.Asking) != listing.Price))
                {
                    _listings.Remove(listing);
                    Changed?.Invoke(MarketChange.ListingLost, -1, Money.Zero);
                    continue;
                }
                foreach (Offer offer in listing.All.ToArray())
                    if ((offer.SecondsLeft -= seconds) <= 0)
                    {
                        listing.All.Remove(offer);
                        Changed?.Invoke(MarketChange.OfferDeclined, offer.Buyer, offer.Amount);
                    }
                if ((listing.NextView -= seconds) <= 0)
                {
                    listing.Views++;
                    listing.NextView = MarketCatalog.SecondsBetweenBuyers(listing.Asking) * (0.05 + 0.2 * Random());
                }
                if ((listing.NextBuyer -= seconds) > 0) continue;
                listing.NextBuyer = Wait(listing.Asking);
                if (listing.All.Count < MarketCatalog.MaxOffers) Add(listing);
            }
        }

        private double Wait(AskingPrice asking) => MarketCatalog.SecondsBetweenBuyers(asking) * (0.6 + 0.8 * Random());

        private void Add(Listing listing)
        {
            int buyer = (int)(Random() * MarketCatalog.Buyers);
            while (_listings.Any(item => item.All.Any(offer => offer.Buyer == buyer))) buyer = (buyer + 1) % MarketCatalog.Buyers;
            // Un prix bas se paie sans discuter ; un prix élevé attire surtout ceux qui marchandent.
            double dice = Random(), fullPrice = listing.Asking == AskingPrice.Low ? 0.75 : listing.Asking == AskingPrice.Fair ? 0.4 : 0.15;
            int percent = dice < fullPrice ? 100 : 78 + (int)(Random() * 20);
            Money amount = percent == 100 ? listing.Price : Share(listing.Price, percent);
            listing.All.Add(new Offer { Id = ++_lastOffer, Buyer = buyer, Amount = amount, SecondsLeft = MarketCatalog.OfferSeconds });
            Changed?.Invoke(MarketChange.OfferReceived, buyer, amount);
        }

        private bool TryFind(int offerId, out Listing listing, out Offer offer)
        {
            offer = null;
            listing = _listings.Find(item => item.All.Exists(entry => entry.Id == offerId));
            if (listing != null) offer = listing.All.Find(entry => entry.Id == offerId);
            return offer != null;
        }

        /// <summary>Suite de nombres identique sur toutes les machines, entre 0 et 1.</summary>
        private double Random()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / (uint.MaxValue + 1.0);
        }

        /// <summary>Nouveau départ : les PC sont restés là-bas, les annonces aussi.</summary>
        internal void Reset() => _listings.Clear();

        internal MarketSave CreateSave() => new MarketSave
        {
            random = _random, sold = Sold, lastOffer = _lastOffer,
            listings = _listings.Select(item => new ListingSave { computer = item.ComputerId, asking = (int)item.Asking, views = item.Views, nextBuyer = item.NextBuyer, nextView = item.NextView,
                offers = item.All.Select(offer => new OfferSave { id = offer.Id, buyer = offer.Buyer, cents = offer.Amount.Cents, secondsLeft = offer.SecondsLeft, isFinal = offer.IsFinal }).ToList() }).ToList()
        };

        internal void Restore(MarketSave save)
        {
            if (save == null || save.random == 0) return;
            _random = unchecked((uint)save.random);
            if (_random == 0) _random = 1u;
            Sold = Math.Max(0, save.sold);
            _lastOffer = Math.Max(0, save.lastOffer);
            foreach (ListingSave entry in save.listings ?? new List<ListingSave>())
            {
                IReadOnlyComputer computer = entry == null ? null : _hardware.FindComputer(entry.computer);
                if (computer == null || Get(entry.computer) != null || _listings.Count >= MarketCatalog.MaxListings || !Enum.IsDefined(typeof(AskingPrice), entry.asking)) continue;
                var asking = (AskingPrice)entry.asking;
                double most = MarketCatalog.SecondsBetweenBuyers(asking) * 1.4;
                var listing = new Listing
                {
                    ComputerId = entry.computer, Asking = asking, Price = PriceOf(computer, asking), Views = Math.Max(0, entry.views),
                    NextBuyer = entry.nextBuyer >= 0 && entry.nextBuyer <= most ? entry.nextBuyer : most, NextView = entry.nextView >= 0 && entry.nextView <= most ? entry.nextView : 1
                };
                foreach (OfferSave offer in entry.offers ?? new List<OfferSave>())
                {
                    // Une offre ne dépasse jamais le prix de l'annonce.
                    if (offer == null || offer.id < 1 || offer.id > _lastOffer || offer.buyer < 0 || offer.buyer >= MarketCatalog.Buyers || offer.cents <= 0 || Money.FromCents(offer.cents) > listing.Price
                        || !(offer.secondsLeft > 0) || listing.All.Count >= MarketCatalog.MaxOffers || listing.All.Exists(item => item.Id == offer.id)) continue;
                    listing.All.Add(new Offer { Id = offer.id, Buyer = offer.buyer, Amount = Money.FromCents(offer.cents), SecondsLeft = Math.Min(offer.secondsLeft, MarketCatalog.OfferSeconds), IsFinal = offer.isFinal });
                }
                _listings.Add(listing);
            }
        }
    }
}
