using System;
using System.Collections.Generic;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    public class GameSessionTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PlayerId Bob = new PlayerId(2);

        private static DeviceDefinition[] Bedroom() => new[]
        {
            new DeviceDefinition("multiprise", startsOn: true),
            new DeviceDefinition("lampe", "multiprise", startsOn: true),
            new DeviceDefinition("ordinateur", "multiprise", restartsWithPower: false),
            new DeviceDefinition("ecran", "ordinateur", startsOn: true)
        };

        private static GameSession TwoPlayers(bool debug = false)
        {
            var session = new GameSession(debug);
            session.AddPlayer(Alice, Money.FromEuros(500), Bedroom());
            session.AddPlayer(Bob, Money.FromEuros(500), Bedroom());
            return session;
        }

        private static DeviceState State(GameSession session, PlayerId player, string device)
        {
            Assert.IsTrue(session.TryGetPlayer(player, out PlayerProfile profile));
            Assert.IsTrue(profile.Space.TryGetDevice(device, out DeviceState state));
            return state;
        }

        [Test]
        public void Lecran_fonctionne_seulement_quand_lordinateur_tourne()
        {
            GameSession session = TwoPlayers();
            Assert.IsFalse(State(session, Alice, "ecran").IsRunning);
            Assert.IsTrue(session.Execute(Alice, new ToggleDeviceCommand(Alice, "ordinateur")).IsAccepted);
            Assert.IsTrue(State(session, Alice, "ecran").IsRunning);
        }

        [Test]
        public void Couper_la_multiprise_eteint_tout_et_la_rallumer_ne_relance_que_la_lampe()
        {
            GameSession session = TwoPlayers();
            session.Execute(Alice, new ToggleDeviceCommand(Alice, "ordinateur"));

            session.Execute(Alice, new ToggleDeviceCommand(Alice, "multiprise"));
            Assert.IsFalse(State(session, Alice, "lampe").IsRunning);
            Assert.IsFalse(State(session, Alice, "ordinateur").IsRunning);
            Assert.IsFalse(State(session, Alice, "ecran").IsRunning);

            session.Execute(Alice, new ToggleDeviceCommand(Alice, "multiprise"));
            Assert.IsTrue(State(session, Alice, "lampe").IsRunning);
            Assert.IsFalse(State(session, Alice, "ordinateur").IsRunning);
        }

        [Test]
        public void Un_ordinateur_sans_courant_refuse_de_demarrer()
        {
            GameSession session = TwoPlayers();
            session.Execute(Alice, new ToggleDeviceCommand(Alice, "multiprise"));
            Assert.AreEqual(RejectionReason.NoPower, session.Execute(Alice, new ToggleDeviceCommand(Alice, "ordinateur")).Reason);
            Assert.IsFalse(State(session, Alice, "ordinateur").IsOn);
        }

        [Test]
        public void Chaque_changement_est_annonce_une_seule_fois()
        {
            GameSession session = TwoPlayers();
            session.Execute(Alice, new ToggleDeviceCommand(Alice, "ordinateur"));
            var changed = new List<string>();
            session.DeviceChanged += change => changed.Add(change.DeviceId);
            session.Execute(Alice, new ToggleDeviceCommand(Alice, "multiprise"));
            CollectionAssert.AreEquivalent(new[] { "multiprise", "lampe", "ordinateur", "ecran" }, changed);
        }

        [Test]
        public void Un_joueur_ne_peut_pas_toucher_aux_appareils_dun_autre()
        {
            GameSession session = TwoPlayers();
            Assert.AreEqual(RejectionReason.NotAllowed, session.Execute(Bob, new ToggleDeviceCommand(Alice, "lampe")).Reason);
            Assert.IsTrue(State(session, Alice, "lampe").IsOn);
        }

        [Test]
        public void Les_donnees_des_joueurs_sont_separees()
        {
            GameSession session = TwoPlayers(debug: true);
            session.Execute(Alice, new DebugAdjustMoneyCommand(Money.FromEuros(100)));
            session.Execute(Alice, new ToggleDeviceCommand(Alice, "lampe"));

            session.TryGetPlayer(Alice, out PlayerProfile alice);
            session.TryGetPlayer(Bob, out PlayerProfile bob);
            Assert.AreEqual(Money.FromEuros(600), alice.Wallet.Balance);
            Assert.AreEqual(Money.FromEuros(500), bob.Wallet.Balance);
            Assert.IsTrue(State(session, Bob, "lampe").IsOn);
        }

        [Test]
        public void La_commande_de_test_est_refusee_dans_la_version_finale()
        {
            GameSession session = TwoPlayers(debug: false);
            Assert.AreEqual(RejectionReason.NotAllowed, session.Execute(Alice, new DebugAdjustMoneyCommand(Money.FromEuros(1))).Reason);
        }

        [Test]
        public void Un_joueur_ou_un_appareil_inconnu_est_refuse()
        {
            GameSession session = TwoPlayers();
            Assert.AreEqual(RejectionReason.UnknownPlayer, session.Execute(new PlayerId(99), new ToggleDeviceCommand(Alice, "lampe")).Reason);
            Assert.AreEqual(RejectionReason.UnknownDevice, session.Execute(Alice, new ToggleDeviceCommand(Alice, "grille-pain")).Reason);
            Assert.AreEqual(RejectionReason.UnknownDevice, session.Execute(Alice, new ToggleDeviceCommand(Alice, null)).Reason);
        }

        [Test]
        public void Un_branchement_impossible_est_detecte_au_demarrage()
        {
            Assert.Throws<ArgumentException>(() => new PlayerSpace(new[] { new DeviceDefinition("a", "absent") }));
            Assert.Throws<ArgumentException>(() => new PlayerSpace(new[] { new DeviceDefinition("a", "b"), new DeviceDefinition("b", "a") }));
            Assert.Throws<ArgumentException>(() => new PlayerSpace(new[] { new DeviceDefinition("a"), new DeviceDefinition("a") }));
        }

        [Test]
        public void La_passerelle_locale_transmet_refus_et_changements()
        {
            GameSession session = TwoPlayers(debug: true);
            var gateway = new LocalGameGateway(session, Alice);
            var rejected = RejectionReason.None;
            Money balance = Money.Zero;
            gateway.CommandRejected += reason => rejected = reason;
            gateway.MoneyChanged += change => balance = change.Transaction.BalanceAfter;

            gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(-501)));
            Assert.AreEqual(RejectionReason.NotEnoughMoney, rejected);
            gateway.Send(new DebugAdjustMoneyCommand(Money.FromEuros(-500)));
            Assert.AreEqual(Money.Zero, balance);
        }
    }
}
