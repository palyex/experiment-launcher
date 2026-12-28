using System;
using AIIndustry.Core;
using NUnit.Framework;
using UnityEngine;

namespace AIIndustry.Tests
{
    /// <summary>Caisse du jour, codes et entraînement accéléré.</summary>
    public class BonusTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(null);

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(100), new[] { new DeviceDefinition(PlayerProfile.PersonalComputerId, startsOn: true, watts: 60) }, save);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, CommandCodec.Read(CommandCodec.Write(command))).Reason;

        [Test]
        public void Une_caisse_par_journee_jouee()
        {
            BonusGift? received = null;
            _session.BonusReceived += change => received = change.Gift;
            Assert.AreEqual(RejectionReason.None, Do(new OpenCrateCommand()));
            Assert.IsTrue(received.HasValue);
            Assert.AreEqual(RejectionReason.CrateNotReady, Do(new OpenCrateCommand()));
            _session.Advance(BonusCatalog.CrateSeconds - 5);
            Assert.AreEqual(RejectionReason.CrateNotReady, Do(new OpenCrateCommand()));
            _session.Advance(6);
            Assert.AreEqual(RejectionReason.None, Do(new OpenCrateCommand()));
        }

        [Test]
        public void Un_code_ne_sert_qu_une_fois_meme_apres_une_sauvegarde()
        {
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.UnknownCode, Do(new UseCodeCommand("RIEN")));
            Assert.AreEqual(RejectionReason.None, Do(new UseCodeCommand(" vyra ")));
            Assert.Greater(_alice.Wallet.Balance.Cents, before.Cents);
            Assert.AreEqual(RejectionReason.None, Do(new UseCodeCommand("STATUE")));
            Assert.IsTrue(_alice.Bonus.HasStatue);
            Assert.AreEqual(RejectionReason.None, Do(new UseCodeCommand("FILROUGE")));
            Assert.IsTrue(_alice.Avatar.Owns(AvatarCatalog.Find("yeux-soleil")));

            Start(JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_session.CreateSave(Alice))));
            Assert.IsTrue(_alice.Bonus.HasStatue);
            Assert.IsTrue(_alice.Avatar.Owns(AvatarCatalog.Find("yeux-soleil")));
            Assert.AreEqual(RejectionReason.CodeAlreadyUsed, Do(new UseCodeCommand("VYRA")));
        }

        [Test]
        public void Le_turbo_double_l_entrainement_et_ne_s_use_que_pendant()
        {
            Assert.AreEqual(RejectionReason.None, Do(new UseCodeCommand("TURBO")));
            _session.Advance(30);
            Assert.AreEqual(600, _alice.Bonus.BoostSeconds, 0.01, "Rien ne s'entraîne : le turbo attend.");
            if (!_alice.Space.TryGetDevice(PlayerProfile.PersonalComputerId, out DeviceState state) || !state.IsRunning) Do(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));
            Do(new CreateModelCommand("Nova", AiKind.Text));
            double normal = AiCatalog.Work(1) / (_alice.Compute * AiCatalog.Speed(AiData.Public));
            Assert.AreEqual(RejectionReason.None, Do(new TrainVersionCommand(AiData.Public)));
            Assert.AreEqual(normal / 2, _alice.Lab.TrainingSecondsLeft, 0.01);
            _session.Advance(10);
            Assert.AreEqual(590, _alice.Bonus.BoostSeconds, 0.01);
        }
    }
}
