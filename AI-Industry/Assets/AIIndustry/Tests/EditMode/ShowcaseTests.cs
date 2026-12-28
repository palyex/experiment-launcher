using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Menuisier : commander une vitrine, l'attendre, la personnaliser, et la laisser derrière soi en déménageant.</summary>
    public class ShowcaseTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PremisesSite[] Sites = PremisesCatalog.All.Select(premises => new PremisesSite(premises.Premises,
            new[] { new DeviceDefinition(EnergyCatalog.BreakerId, startsOn: true) },
            new SpaceLayout(12, 10, new SocketDefinition[0], showcases: new[] { new ShowcaseSpot("vitrine-1", new Placement(-6, 1.02, 0, -90), 2), new ShowcaseSpot("vitrine-2", new Placement(1, 1.02, 5, 0), 1) }))).ToArray();

        private GameSession _session;
        private PlayerProfile _alice;
        private List<ShowcaseChanged> _news;

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _news = new List<ShowcaseChanged>();
            _session.ShowcaseChanged += _news.Add;
            _alice = _session.AddPlayer(Alice, Money.Zero, Sites, save);
        }

        [SetUp]
        public void Open() => Start(new PlayerSave { moneyCents = 500000000, experience = 100000 });

        /// <summary>Passe par le format réseau, comme en ligne.</summary>
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;
        private void Reload() => Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));
        private static OrderShowcaseCommand Order(string spot) => new OrderShowcaseCommand(spot, ShowcaseFinish.Navy, ShowcaseLight.Violet, ShowcaseBack.Mirror);

        [Test]
        public void Le_menuisier_est_paye_davance_puis_pose_la_vitrine_choisie()
        {
            Money before = _alice.Wallet.Balance, price = _alice.Showcases.PriceOf(_alice.Showcases.Spots[0]);
            Assert.AreEqual(RejectionReason.None, Do(Order("vitrine-1")));
            Assert.AreEqual(before - price, _alice.Wallet.Balance);
            Assert.IsNull(_alice.Showcases.Find("vitrine-1"), "Elle n'est pas encore posée.");
            Assert.AreEqual(RejectionReason.CarpenterBusy, Do(Order("vitrine-2")));

            _session.Advance(ShowcaseCatalog.CarpenterSeconds / 2);
            Reload(); // il finit son travail même si l'on quitte la partie
            Assert.AreEqual("vitrine-1", _alice.Showcases.Job.Spot.Id);
            _session.Advance(ShowcaseCatalog.CarpenterSeconds / 2 + 1);
            IReadOnlyShowcase showcase = _alice.Showcases.Find("vitrine-1");
            Assert.AreEqual((ShowcaseFinish.Navy, ShowcaseLight.Violet, ShowcaseBack.Mirror), (showcase.Finish, showcase.Light, showcase.Back));
            Assert.AreEqual(ShowcaseChange.Installed, _news.Last().Change);
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(Order("vitrine-1")));
            Assert.AreEqual(RejectionReason.UnknownShowcase, Do(Order("vitrine-9")));
        }

        [Test]
        public void Une_vitrine_se_personnalise_gratuitement_et_se_sauvegarde()
        {
            var change = new CustomizeShowcaseCommand("vitrine-1", ShowcaseFinish.Brass, ShowcaseLight.Rainbow, ShowcaseBack.Hexagons);
            Assert.AreEqual(RejectionReason.UnknownShowcase, Do(change), "Pas encore posée.");
            Do(Order("vitrine-1"));
            _session.Advance(ShowcaseCatalog.CarpenterSeconds + 1);
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.None, Do(change));
            Assert.AreEqual(before, _alice.Wallet.Balance);
            Assert.Throws<System.IO.InvalidDataException>(() => Do(new CustomizeShowcaseCommand("vitrine-1", (ShowcaseFinish)99, ShowcaseLight.Blue, ShowcaseBack.Felt)), "Un choix inventé ne passe pas le réseau.");
            Reload();
            IReadOnlyShowcase showcase = _alice.Showcases.Installed.Single();
            Assert.AreEqual((ShowcaseFinish.Brass, ShowcaseLight.Rainbow, ShowcaseBack.Hexagons), (showcase.Finish, showcase.Light, showcase.Back));
        }

        [Test]
        public void La_deuxieme_vitrine_coute_plus_cher_et_il_faut_pouvoir_payer()
        {
            ShowcaseSpot single = _alice.Showcases.Spots[1];
            Money first = _alice.Showcases.PriceOf(single);
            Do(Order("vitrine-1"));
            _session.Advance(ShowcaseCatalog.CarpenterSeconds + 1);
            Assert.Greater(_alice.Showcases.PriceOf(single).Cents, first.Cents);
            Start(new PlayerSave { moneyCents = 100 });
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(Order("vitrine-1")));
            Assert.AreEqual(100, _alice.Wallet.Balance.Cents);
        }

        [Test]
        public void Chaque_place_est_devant_le_mur_et_a_portee_de_main()
        {
            ShowcaseSpot spot = _alice.Showcases.Spots[0];
            Placement left = spot.Slot(0), right = spot.Slot(1);
            Assert.AreEqual(ShowcaseCatalog.SlotWidth, System.Math.Abs(left.Z - right.Z), 0.001, "Côte à côte le long du mur ouest.");
            Assert.AreEqual(left.X, right.X, 0.001);
            Assert.AreEqual(spot.Placement.X + ShowcaseCatalog.ShelfDepth / 2, left.X, 0.001, "Au milieu de l'étagère, pas dans le mur.");
            Assert.LessOrEqual(left.Y, SpaceLayout.MaxHeight);
        }

        [Test]
        public void Les_vitrines_restent_dans_lancien_logement()
        {
            Do(Order("vitrine-1"));
            _session.Advance(ShowcaseCatalog.CarpenterSeconds + 1);
            Assert.AreEqual(RejectionReason.None, Do(new MoveCommand()));
            Assert.IsEmpty(_alice.Showcases.Installed);
            Assert.IsNull(_alice.Showcases.Job);
        }
    }
}
