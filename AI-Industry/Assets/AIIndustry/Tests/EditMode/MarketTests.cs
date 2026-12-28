using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>La Bonne Puce : annonces, offres, négociation et vente d'un PC d'occasion.</summary>
    public class MarketTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;
        private List<MarketChanged> _news;

        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) },
            new SpaceLayout(12, 10, Enumerable.Range(0, 8).Select(i => new SocketDefinition("mur-" + i, SocketKind.Power, i - 3, 0.3, 1.8, 0)).Append(new SocketDefinition("box", SocketKind.Network, 0, 0.8, 1.8)).ToArray()))).ToArray();

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _news = new List<MarketChanged>();
            _session.MarketChanged += _news.Add;
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        private static PlayerSave WithComputers(int count, bool complete = true)
        {
            var save = new PlayerSave { experience = 100000, premises = (int)Premises.Warehouse, hardware = new HardwareSave { format = 2 } };
            IEnumerable<string> parts = ProductKit.All[0].ProductIds;
            for (int i = 0; i < count; i++)
            {
                save.hardware.computers.Add(new ComputerSave { cables = 3, powerSocket = "mur-" + i, networkSocket = "box", at = new PlacementSave { x = i - 3 } });
                foreach (string part in complete ? parts.Append("cordon-3").Append("reseau-5") : parts.Take(3))
                    save.hardware.items.Add(new ItemSave { product = part, place = (int)ItemPlace.Installed, computer = i });
            }
            return save;
        }

        /// <summary>Passe par le format réseau, comme en ligne.</summary>
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));
        private IReadOnlyComputer First => _alice.Hardware.Computers[0];

        private IReadOnlyOffer WaitForOffer(System.Func<IReadOnlyOffer, bool> wanted)
        {
            for (int i = 0; i < 20000; i++)
            {
                IReadOnlyOffer offer = _alice.Market.Listings.SelectMany(listing => listing.Offers).FirstOrDefault(wanted);
                if (offer != null) return offer;
                _session.Advance(1);
            }
            Assert.Fail("Aucune offre.");
            return null;
        }

        [Test]
        public void Vendre_un_PC_paie_le_joueur_et_lui_laisse_ses_cables()
        {
            Start(WithComputers(2));
            int id = First.Id;
            Ok(new ListComputerCommand(id, AskingPrice.Fair));
            IReadOnlyOffer offer = WaitForOffer(_ => true);
            Assert.LessOrEqual(offer.Amount.Cents, _alice.Market.Find(id).Price.Cents);
            Money amount = offer.Amount;
            Ok(new AcceptOfferCommand(offer.Id));
            Assert.AreEqual(amount, _alice.Wallet.Balance);
            Assert.IsNull(_alice.Hardware.FindComputer(id));
            Assert.AreEqual(1, _alice.Hardware.Computers.Count);
            Assert.AreEqual(2, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Stored), "Les deux câbles muraux.");
            Assert.AreEqual(1, _alice.Market.Sold);
            Assert.AreEqual(0, _alice.Market.Listings.Count);
            Assert.AreEqual(MarketChange.Sold, _news.Last().Change);
            Assert.AreEqual(RejectionReason.UnknownOffer, Do(new AcceptOfferCommand(offer.Id)), "On ne vend pas deux fois.");
        }

        [Test]
        public void Un_PC_incomplet_ne_se_vend_pas()
        {
            Start(WithComputers(1, false));
            Assert.AreNotEqual(RejectionReason.None, Do(new ListComputerCommand(First.Id, AskingPrice.Low)));
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ListComputerCommand(999, AskingPrice.Low)));
        }

        [Test]
        public void Un_prix_bas_attire_plus_dacheteurs_quun_prix_fort()
        {
            int Views(AskingPrice asking)
            {
                Start(WithComputers(1));
                Ok(new ListComputerCommand(First.Id, asking));
                _session.Advance(600);
                return _alice.Market.Find(First.Id).Views;
            }
            Assert.Greater(Views(AskingPrice.Low), Views(AskingPrice.High));
            Assert.Less(_alice.Market.PriceOf(First, AskingPrice.Low).Cents, _alice.Market.PriceOf(First, AskingPrice.Fair).Cents);
        }

        [Test]
        public void On_negocie_une_seule_fois_et_jamais_au_dessus_du_prix()
        {
            Start(WithComputers(6));
            foreach (IReadOnlyComputer computer in _alice.Hardware.Computers) Ok(new ListComputerCommand(computer.Id, AskingPrice.High));
            int raised = 0, left = 0;
            for (int i = 0; i < 40; i++)
            {
                IReadOnlyOffer offer = WaitForOffer(item => !item.IsFinal && item.Amount < _alice.Market.Listings.First(listing => listing.Offers.Contains(item)).Price);
                IReadOnlyListing listing = _alice.Market.Listings.First(item => item.Offers.Contains(offer));
                Money before = offer.Amount;
                Ok(new NegotiateOfferCommand(offer.Id));
                if (listing.Offers.Contains(offer))
                {
                    raised++;
                    Assert.Greater(offer.Amount.Cents, before.Cents);
                    Assert.LessOrEqual(offer.Amount.Cents, listing.Price.Cents);
                    Assert.AreEqual(RejectionReason.UnknownOffer, Do(new NegotiateOfferCommand(offer.Id)));
                    Ok(new DeclineOfferCommand(offer.Id));
                }
                else left++;
            }
            Assert.Greater(raised, 10);
            Assert.Greater(left, 4);
        }

        [Test]
        public void Demonter_le_PC_retire_son_annonce()
        {
            Start(WithComputers(1));
            Ok(new ListComputerCommand(First.Id, AskingPrice.Fair));
            Ok(new RemoveComponentCommand(First.Id, ComponentCategory.Memory));
            _session.Advance(2);
            Assert.AreEqual(0, _alice.Market.Listings.Count);
            Assert.AreEqual(MarketChange.ListingLost, _news.Last().Change);
        }

        [Test]
        public void Les_annonces_et_les_offres_sont_enregistrees()
        {
            Start(WithComputers(2));
            Ok(new ListComputerCommand(First.Id, AskingPrice.Low));
            IReadOnlyOffer offer = WaitForOffer(_ => true);
            Money amount = offer.Amount;
            Reload();
            IReadOnlyListing listing = _alice.Market.Listings.Single();
            Assert.AreEqual(AskingPrice.Low, listing.Asking);
            Assert.AreEqual(amount, listing.Offers[0].Amount);
            Ok(new AcceptOfferCommand(listing.Offers[0].Id));
            Assert.AreEqual(amount, _alice.Wallet.Balance);
            Reload();
            Assert.AreEqual(1, _alice.Market.Sold);
            Assert.AreEqual(1, _alice.Hardware.Computers.Count);
        }

        [Test]
        public void Une_vieille_sauvegarde_ou_une_sauvegarde_truquee_ne_casse_rien()
        {
            PlayerSave save = WithComputers(1);
            save.market = null;
            Start(save);
            Assert.AreEqual(0, _alice.Market.Listings.Count);
            save = WithComputers(1);
            save.market = new MarketSave { random = 7, lastOffer = 3, listings = { new ListingSave { computer = 0, asking = 9 }, new ListingSave { computer = 55 }, new ListingSave { computer = 0, asking = 1, offers = { new OfferSave { id = 1, cents = 99999999999, secondsLeft = 50 }, null } } } };
            Start(save);
            Assert.IsTrue(_alice.Market.Listings.All(listing => listing.Offers.Count == 0), "Une offre trop belle est ignorée.");
        }
    }
}
