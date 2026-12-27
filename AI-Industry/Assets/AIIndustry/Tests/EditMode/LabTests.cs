using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Une seule IA, améliorée de version en version : entraînement, test, revenus et niveaux.</summary>
    public class LabTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(null);

        private void Start(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(500), new[] { new DeviceDefinition(PlayerProfile.PersonalComputerId, null, false, false) }, save);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void ToggleComputer() => Ok(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));

        private void CreateRunning()
        {
            ToggleComputer();
            Ok(new CreateModelCommand("Pixel", AiKind.Text));
        }

        /// <summary>Entraîne et teste la version suivante, jusqu'au bout.</summary>
        private void NextVersion(AiData data = AiData.Public)
        {
            int version = _alice.Lab.NextVersion;
            Ok(new TrainVersionCommand(data));
            _session.Advance(AiCatalog.Work(version) + 1);
            Assert.IsTrue(_alice.Lab.IsReadyToTest);
            Ok(new TestVersionCommand());
            Assert.AreEqual(version, _alice.Lab.Model.Version);
        }

        [Test]
        public void Le_vieil_ordinateur_suffit_pour_la_premiere_version()
        {
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new TrainVersionCommand(AiData.Public)), "Il faut d'abord créer son IA.");
            Ok(new CreateModelCommand("Pixel", AiKind.Text));
            Assert.AreEqual(RejectionReason.NoComputerRunning, Do(new TrainVersionCommand(AiData.Public)));
            ToggleComputer();
            Ok(new TrainVersionCommand(AiData.Public));
            Assert.AreEqual(RejectionReason.TrainingInProgress, Do(new TrainVersionCommand(AiData.Public)));
            _session.Advance(30);
            Assert.AreEqual(0.5, _alice.Lab.TrainingProgress, 0.001);
            ToggleComputer();
            _session.Advance(500);
            Assert.AreEqual(0.5, _alice.Lab.TrainingProgress, 0.001, "Sans ordinateur allumé, l'entraînement attend.");
            ToggleComputer();
            _session.Advance(31);
            Assert.AreEqual(0, _alice.Lab.Model.Version, "Elle attend encore son test.");
            Ok(new TestVersionCommand());
            Assert.AreEqual(1, _alice.Lab.Model.Version);
            Assert.Greater(_alice.Progress.Experience, 0);
        }

        [Test]
        public void On_na_quune_seule_IA()
        {
            CreateRunning();
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new CreateModelCommand("Nova", AiKind.Image)));
            Ok(new RenameModelCommand("Nova"));
            Assert.AreEqual("Nova", _alice.Lab.Model.Name);
        }

        [Test]
        public void Les_demandes_impossibles_sont_refusees_sans_rien_couter()
        {
            ToggleComputer();
            foreach (string name in new[] { null, "", "   ", "<b>gras</b>", new string('a', AiLab.MaxNameLength + 1) }) Assert.AreEqual(RejectionReason.InvalidName, Do(new CreateModelCommand(name, AiKind.Text)));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new CreateModelCommand("Nova", (AiKind)42)));
            Ok(new CreateModelCommand("Nova", AiKind.Text));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new TrainVersionCommand((AiData)(-1))));
            Assert.AreEqual(RejectionReason.NothingToCancel, Do(new CancelTrainingCommand()));
            Assert.AreEqual(RejectionReason.NothingToTest, Do(new TestVersionCommand()));
            Assert.AreEqual(Money.FromEuros(500), _alice.Wallet.Balance);
        }

        [Test]
        public void LIA_rapporte_chaque_seconde_pendant_lentrainement()
        {
            CreateRunning();
            Assert.AreEqual(Money.Zero, _alice.Lab.IncomePerMinute, "Elle ne sait encore rien faire.");
            Ok(new TrainVersionCommand(AiData.Public));
            Money income = _alice.Lab.IncomePerMinute;
            Assert.AreEqual((long)AiCatalog.TrainingIncome(PlayerProfile.PersonalCompute, AiCatalog.Quality(1)), income.Cents);
            var payments = 0;
            _session.MoneyChanged += _ => payments++;
            _session.Advance(59);
            Assert.AreEqual(59, payments, "Un versement par seconde.");
            Assert.AreEqual(50000 + income.Cents * 59 / 60, _alice.Wallet.Balance.Cents, 1);
            Assert.AreEqual(1, _alice.Wallet.History.Count(entry => entry.Reason == TransactionReason.AiRevenue), "La banque n'en fait qu'une ligne.");
            ToggleComputer();
            Assert.AreEqual(Money.Zero, _alice.Lab.IncomePerMinute, "Ordinateur éteint, plus de revenu.");
        }

        [Test]
        public void En_service_elle_rapporte_moins_que_pendant_un_entrainement()
        {
            CreateRunning();
            NextVersion();
            long serving = _alice.Lab.IncomePerMinute.Cents;
            Assert.Greater(serving, 0);
            Ok(new TrainVersionCommand(AiData.Public));
            Assert.AreEqual(serving / AiCatalog.ServingShare, _alice.Lab.IncomePerMinute.Cents, 2);
            Ok(new CancelTrainingCommand());
            Assert.AreEqual(1, _alice.Lab.Model.Version, "Abandonner ne fait pas perdre la version en service.");
        }

        [Test]
        public void Chaque_version_demande_plus_et_rapporte_plus()
        {
            for (int version = 2; version <= AiCatalog.MaxVersion; version++)
            {
                Assert.Greater(AiCatalog.Work(version), AiCatalog.Work(version - 1));
                Assert.GreaterOrEqual(AiCatalog.Memory(version), AiCatalog.Memory(version - 1));
                Assert.Greater(AiCatalog.TrainingIncome(10, AiCatalog.Quality(version)), AiCatalog.TrainingIncome(10, AiCatalog.Quality(version - 1)));
                Assert.Greater(AiCatalog.DataPrice(version, AiData.Expert).Cents, AiCatalog.DataPrice(version, AiData.Selected).Cents);
            }
            Assert.Greater(AiCatalog.TrainingIncome(100, 50), AiCatalog.TrainingIncome(10, 50));
        }

        [Test]
        public void Il_faut_un_meilleur_PC_pour_aller_plus_loin()
        {
            CreateRunning();
            for (int i = 0; i < 3; i++) NextVersion();
            Assert.AreEqual(RejectionReason.NotEnoughAiMemory, Do(new TrainVersionCommand(AiData.Public)));
        }

        [Test]
        public void De_bonnes_donnees_coutent_et_accelerent()
        {
            CreateRunning();
            Ok(new TrainVersionCommand(AiData.Public));
            double slow = _alice.Lab.TrainingSecondsLeft;
            Ok(new CancelTrainingCommand());
            Ok(new TrainVersionCommand(AiData.Expert));
            Assert.Less(_alice.Lab.TrainingSecondsLeft, slow);
            Assert.AreEqual(Money.FromEuros(500) - AiCatalog.DataPrice(1, AiData.Expert), _alice.Wallet.Balance);
        }

        [Test]
        public void Lexperience_fait_monter_de_niveau()
        {
            Assert.AreEqual(1, _alice.Progress.Level);
            foreach ((long experience, int level) in new[] { (119L, 1), (120L, 2), (359L, 2), (360L, 3), (long.MaxValue, PlayerProgress.MaxLevel) })
            {
                Start(new PlayerSave { experience = experience });
                Assert.AreEqual(level, _alice.Progress.Level, experience.ToString());
            }
            Start(null);
            CreateRunning();
            for (int i = 0; i < 2; i++) NextVersion();
            Assert.AreEqual(2, _alice.Progress.Level);
        }

        [Test]
        public void Lentrainement_et_lIA_survivent_a_la_sauvegarde()
        {
            CreateRunning();
            NextVersion();
            Ok(new TrainVersionCommand(AiData.Selected));
            _session.Advance(45);
            double progress = _alice.Lab.TrainingProgress;
            Start(_alice.CreateSave());
            Assert.AreEqual("Pixel", _alice.Lab.Model.Name);
            Assert.AreEqual(1, _alice.Lab.Model.Version);
            Assert.IsTrue(_alice.Lab.IsTraining);
            Assert.AreEqual(AiData.Selected, _alice.Lab.Data);
            Assert.AreEqual(progress, _alice.Lab.TrainingProgress, 0.001);
            _session.Advance(300);
            Start(_alice.CreateSave());
            Assert.IsTrue(_alice.Lab.IsReadyToTest);
        }

        [Test]
        public void Les_anciennes_parties_gardent_leur_meilleure_IA()
        {
            var save = new PlayerSave();
            save.lab.models.Add(new ModelSave { name = "Pixel", size = 0, earnedCents = 100 });
            save.lab.models.Add(new ModelSave { name = "Nova", size = 2, kind = 1, earnedCents = 250 });
            save.lab.models.Add(new ModelSave { name = "<size=500>", size = 3 });
            save.lab.models.Add(new ModelSave { name = "Hors", size = 77 });
            save.lab.models.Add(null);
            Start(save);
            Assert.AreEqual("Nova", _alice.Lab.Model.Name);
            Assert.AreEqual(9, _alice.Lab.Model.Version);
            Assert.AreEqual(350, _alice.Lab.Model.Earned.Cents);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_reste_dans_les_limites()
        {
            var save = new PlayerSave { moneyCents = 100, experience = -50 };
            save.lab = new LabSave { hasModel = true, isTraining = true, workDone = double.NaN, data = 9, model = new ModelSave { name = "Triche", version = 9999, earnedCents = -5 } };
            Start(save);
            Assert.AreEqual(AiCatalog.MaxVersion, _alice.Lab.Model.Version);
            Assert.AreEqual(0, _alice.Lab.NextVersion);
            Assert.IsFalse(_alice.Lab.IsTraining);
            Assert.AreEqual(1, _alice.Progress.Level);
            _session.Advance(5);
        }
    }
}
