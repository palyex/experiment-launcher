using System;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Achat et pose des peintures, sols et lumières.</summary>
    public class StyleTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(null);

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(150), Array.Empty<DeviceDefinition>(), save);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;

        [Test]
        public void Acheter_un_style_le_pose_et_on_peut_revenir_en_arriere()
        {
            int changes = 0;
            _session.StyleChanged += change => { if (change.Owner == Alice && change.Target == StyleTarget.Walls) changes++; };
            Assert.AreEqual(RejectionReason.None, Do(new BuyStyleCommand("mur-sauge")));
            Assert.AreEqual("70 €", _alice.Wallet.Balance.ToString().Replace('\u00A0', ' ').Replace('\u202F', ' '));
            Assert.AreEqual("mur-sauge", _alice.Style.Current(StyleTarget.Walls).Id);
            Assert.AreEqual(RejectionReason.None, Do(new ApplyStyleCommand(StyleTarget.Walls, null)));
            Assert.IsNull(_alice.Style.Current(StyleTarget.Walls));
            Assert.AreEqual(RejectionReason.None, Do(new ApplyStyleCommand(StyleTarget.Walls, "mur-sauge")));
            Assert.AreEqual(3, changes);
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new BuyStyleCommand("mur-sauge")));
        }

        [Test]
        public void Un_achat_impossible_ne_coute_rien()
        {
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new BuyStyleCommand("mur-inconnu")));
            Assert.AreEqual(RejectionReason.LevelTooLow, Do(new BuyStyleCommand("mur-nuit")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new ApplyStyleCommand(StyleTarget.Walls, "mur-sauge")), "Pas encore acheté.");
            Assert.AreEqual(RejectionReason.None, Do(new BuyStyleCommand("sol-noyer")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new ApplyStyleCommand(StyleTarget.Walls, "sol-noyer")), "Un sol ne va pas au mur.");
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new ApplyStyleCommand((StyleTarget)99, null)));
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new BuyStyleCommand("mur-ciel")));
            Assert.AreEqual(0, _alice.Wallet.Balance.Cents);
        }

        [Test]
        public void Les_styles_reviennent_avec_la_sauvegarde()
        {
            Do(new BuyStyleCommand("chaise-noire"));
            Do(new BuyStyleCommand("pc-neige"));
            Do(new ApplyStyleCommand(StyleTarget.Chair, null));
            Start(_session.CreateSave(Alice));
            Assert.AreEqual("pc-neige", _alice.Style.Current(StyleTarget.Computer).Id);
            Assert.IsNull(_alice.Style.Current(StyleTarget.Chair));
            Assert.IsTrue(_alice.Style.Owns(StyleCatalog.Find("chaise-noire")));
        }

        [Test]
        public void Chaque_categorie_a_un_style_accessible_tot()
        {
            Assert.AreEqual(StyleCatalog.All.Count, StyleCatalog.All.Select(style => style.Id).Distinct().Count());
            foreach (StyleTarget target in Enum.GetValues(typeof(StyleTarget)))
                Assert.IsTrue(StyleCatalog.All.Any(style => style.Target == target && style.RequiredLevel <= 2), target.ToString());
        }
    }
}
