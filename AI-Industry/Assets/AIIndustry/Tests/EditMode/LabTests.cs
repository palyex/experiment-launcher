using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Entraînement, publication, revenus et niveaux.</summary>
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
        private static TrainModelCommand Small(string name, AiKind kind = AiKind.Text, AiData data = AiData.Public) => new TrainModelCommand(name, kind, AiSize.Small, data);

        private void Finish(TrainModelCommand command)
        {
            Ok(command);
            _session.Advance(AiCatalog.Work(AiSize.Small));
            Assert.IsNull(_alice.Lab.Training);
        }

        [Test]
        public void Le_vieil_ordinateur_suffit_pour_une_petite_IA_gratuite()
        {
            Assert.AreEqual(RejectionReason.NoComputerRunning, Do(Small("Pixel")));
            ToggleComputer();
            Ok(Small("Pixel"));
            Assert.AreEqual(RejectionReason.TrainingInProgress, Do(Small("Nova")));
            _session.Advance(90);
            Assert.AreEqual(0.5, _alice.Lab.TrainingProgress, 0.001);
            ToggleComputer();
            _session.Advance(500);
            Assert.AreEqual(0.5, _alice.Lab.TrainingProgress, 0.001, "Sans ordinateur allumé, l'entraînement attend.");
            ToggleComputer();
            _session.Advance(91);
            Assert.AreEqual("Pixel", _alice.Lab.Models.Single().Name);
            Assert.Greater(_alice.Progress.Experience, 0);
        }

        [Test]
        public void Les_demandes_impossibles_sont_refusees_sans_rien_couter()
        {
            ToggleComputer();
            foreach (string name in new[] { null, "", "   ", "<b>gras</b>", new string('a', AiLab.MaxNameLength + 1) }) Assert.AreEqual(RejectionReason.InvalidName, Do(Small(name)));
            Assert.AreEqual(RejectionReason.NotEnoughAiMemory, Do(new TrainModelCommand("Nova", AiKind.Text, AiSize.Medium, AiData.Public)));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new TrainModelCommand("Nova", (AiKind)42, AiSize.Small, AiData.Public)));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new TrainModelCommand("Nova", AiKind.Text, (AiSize)(-1), AiData.Public)));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new PublishModelCommand("Fantome", true)));
            Assert.AreEqual(RejectionReason.NothingToCancel, Do(new CancelTrainingCommand()));
            Assert.AreEqual(Money.FromEuros(500), _alice.Wallet.Balance);
        }

        [Test]
        public void Une_IA_publiee_rapporte_puis_lasse_le_public()
        {
            ToggleComputer();
            Finish(Small("Pixel"));
            Ok(new CancelTrainingCommand()); // on arrête de la perfectionner
            Money before = _alice.Wallet.Balance;
            _session.Advance(60);
            Assert.AreEqual(before, _alice.Wallet.Balance, "Hors ligne, elle ne rapporte rien.");
            Ok(new PublishModelCommand("pixel", true));
            Money first = _alice.Lab.IncomePerMinute;
            Assert.IsTrue(first.IsPositive);
            _session.Advance(5);
            Assert.Greater(_alice.Wallet.Balance.Cents, before.Cents);
            for (int i = 0; i < 60; i++) _session.Advance(60);
            Assert.Less(_alice.Lab.IncomePerMinute.Cents, first.Cents);
            Assert.Greater(_alice.Lab.IncomePerMinute.Cents, 0);
        }

        [Test]
        public void Une_IA_qui_apprend_rapporte_chaque_seconde()
        {
            ToggleComputer();
            Ok(Small("Pixel"));
            int quality = _alice.Lab.Training.Quality;
            Assert.AreEqual((long)AiCatalog.TrainingIncome(PlayerProfile.PersonalCompute, quality), _alice.Lab.TrainingIncomePerMinute.Cents);
            var payments = 0;
            _session.MoneyChanged += _ => payments++;
            _session.Advance(60);
            Assert.AreEqual(60, payments, "Un versement par seconde.");
            Assert.AreEqual(50000 + _alice.Lab.TrainingIncomePerMinute.Cents, _alice.Wallet.Balance.Cents, 1);
            Assert.AreEqual(1, _alice.Wallet.History.Count(entry => entry.Reason == TransactionReason.AiRevenue), "La banque n'en fait qu'une ligne.");
            ToggleComputer();
            Assert.AreEqual(Money.Zero, _alice.Lab.IncomePerMinute, "Ordinateur éteint, plus de revenu.");
        }

        [Test]
        public void Un_gros_PC_et_une_meilleure_IA_rapportent_plus()
        {
            Assert.Greater(AiCatalog.TrainingIncome(100, 50), AiCatalog.TrainingIncome(10, 50));
            Assert.Greater(AiCatalog.TrainingIncome(100, 80), AiCatalog.TrainingIncome(100, 50));
        }

        [Test]
        public void Une_IA_terminee_se_perfectionne_et_continue_de_rapporter()
        {
            ToggleComputer();
            Finish(Small("Pixel"));
            int quality = _alice.Lab.Models[0].Quality;
            Assert.AreEqual("Pixel", _alice.Lab.Refining.Name);
            Assert.IsTrue(_alice.Lab.IncomePerMinute.IsPositive);
            _session.Advance(AiCatalog.Work(AiSize.Small) + 1);
            Assert.AreEqual(2, _alice.Lab.Models[0].Version);
            Assert.Greater(_alice.Lab.Models[0].Quality, quality);
            PlayerSave save = _alice.CreateSave();
            Start(save);
            Assert.AreEqual(2, _alice.Lab.Refining.Version);
            for (int i = 0; i < 100; i++) _session.Advance(60);
            Assert.AreEqual(AiCatalog.MaxVersion, _alice.Lab.Models[0].Version);
            Assert.AreEqual(1, _alice.Lab.TrainingProgress);
            Assert.IsTrue(_alice.Lab.TrainingIncomePerMinute.IsPositive, "Au maximum, elle rapporte toujours.");
            Ok(Small("Nova"));
            Assert.IsNull(_alice.Lab.Refining);
        }

        [Test]
        public void Une_seule_IA_par_domaine_est_en_ligne()
        {
            ToggleComputer();
            Finish(Small("Pixel"));
            Finish(Small("Nova"));
            Finish(Small("Orbe", AiKind.Code));
            Assert.AreEqual(RejectionReason.InvalidName, Do(Small("PIXEL")), "Un nom ne sert qu'une fois.");
            Ok(new PublishModelCommand("Pixel", true));
            Ok(new PublishModelCommand("Orbe", true));
            Ok(new PublishModelCommand("Nova", true));
            CollectionAssert.AreEquivalent(new[] { "Nova", "Orbe" }, _alice.Lab.Models.Where(model => model.IsPublished).Select(model => model.Name));
            Assert.AreEqual(RejectionReason.UnknownModel, Do(new PublishModelCommand("Nova", true)));
        }

        [Test]
        public void De_meilleures_donnees_et_une_plus_grande_taille_font_une_meilleure_IA()
        {
            foreach (AiSize size in new[] { AiSize.Small, AiSize.Medium, AiSize.Large, AiSize.Giant })
            {
                Assert.Less(AiCatalog.Quality(size, AiData.Public), AiCatalog.Quality(size, AiData.Selected));
                Assert.Less(AiCatalog.Quality(size, AiData.Selected), AiCatalog.Quality(size, AiData.Expert));
                Assert.LessOrEqual(AiCatalog.Quality(size, AiData.Expert), 100);
                if (size > AiSize.Small) Assert.Greater(AiCatalog.Quality(size, AiData.Public), AiCatalog.Quality(size - 1, AiData.Public));
            }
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
            ToggleComputer();
            for (int i = 0; i < 3; i++) Finish(Small("IA " + i));
            Assert.AreEqual(2, _alice.Progress.Level);
        }

        [Test]
        public void Lentrainement_et_les_IA_survivent_a_la_sauvegarde()
        {
            ToggleComputer();
            Finish(Small("Pixel", data: AiData.Selected));
            Ok(new PublishModelCommand("Pixel", true));
            Ok(Small("Nova", AiKind.Voice));
            _session.Advance(45);
            PlayerSave save = _alice.CreateSave();
            long experience = _alice.Progress.Experience;
            Start(save);
            Assert.AreEqual("Nova", _alice.Lab.Training.Name);
            Assert.AreEqual(0.25, _alice.Lab.TrainingProgress, 0.001);
            Assert.IsTrue(_alice.Lab.Models.Single().IsPublished);
            Assert.AreEqual(experience, _alice.Progress.Experience);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ne_cree_pas_dIA_parfaite()
        {
            var save = new PlayerSave { moneyCents = 100, experience = -50 };
            save.lab.models.Add(new ModelSave { name = "Triche", quality = 9999, published = true, age = -10 });
            save.lab.models.Add(new ModelSave { name = "triche", published = true });
            save.lab.models.Add(new ModelSave { name = "<size=500>", published = true });
            save.lab.models.Add(new ModelSave { name = "Hors", kind = 77 });
            save.lab.models.Add(null);
            Start(save);
            Assert.AreEqual(AiCatalog.Quality(AiSize.Small, AiData.Public), _alice.Lab.Models.Single().Quality);
            Assert.AreEqual(1, _alice.Progress.Level);
        }
    }
}
