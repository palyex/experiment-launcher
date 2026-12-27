using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    /// <summary>Demandes des clients, contrats livrés, en retard ou abandonnés.</summary>
    public class ClientTests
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

        private void ReleaseFirstVersion()
        {
            Ok(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));
            Ok(new CreateModelCommand("Pixel", AiKind.Image));
            Ok(new TrainVersionCommand(AiData.Public));
            _session.Advance(AiCatalog.Work(1) + 1);
            Ok(new TestVersionCommand());
        }

        private IReadOnlyContract AcceptFirst()
        {
            IReadOnlyContract offer = _alice.Clients.Offers[0];
            Ok(new AcceptContractCommand(offer.Client.Id));
            return offer;
        }

        [Test]
        public void Les_clients_attendent_la_premiere_version()
        {
            _session.Advance(300);
            Assert.AreEqual(0, _alice.Clients.Offers.Count);
            ReleaseFirstVersion();
            _session.Advance(2);
            Assert.AreEqual(1, _alice.Clients.Offers.Count);
            _session.Advance(PlayerClients.RefillSeconds + 1);
            Assert.AreEqual(2, _alice.Clients.Offers.Count);
            Assert.IsTrue(_alice.Clients.Offers.All(offer => offer.Client.Kind == AiKind.Image && offer.Client.MinVersion == 1));
            Assert.AreEqual(2, _alice.Clients.Offers.Select(offer => offer.Client).Distinct().Count());
        }

        [Test]
        public void Une_demande_repart_si_personne_ny_repond()
        {
            ReleaseFirstVersion();
            _session.Advance(2);
            IReadOnlyContract first = _alice.Clients.Offers[0];
            _session.Advance(PlayerClients.OfferSeconds);
            Assert.IsFalse(_alice.Clients.Offers.Contains(first));
        }

        [Test]
        public void Un_contrat_livre_a_temps_paie_et_donne_confiance()
        {
            ReleaseFirstVersion();
            _session.Advance(2);
            IReadOnlyContract contract = AcceptFirst();
            Assert.AreEqual(RejectionReason.UnknownOffer, Do(new AcceptContractCommand(contract.Client.Id)));
            Money paid = Money.Zero;
            _session.ClientsChanged += change => { if (change.Change == ClientChange.Delivered) paid = change.Reward; };
            _session.Advance(_alice.Clients.SecondsToFinish + 1);
            Assert.AreEqual(contract.Reward, paid);
            Assert.IsNull(_alice.Clients.Current);
            Assert.AreEqual(1, _alice.Clients.Delivered);
            Assert.AreEqual(ClientCatalog.DeliveredTrust, _alice.Clients.Trust);
            Assert.IsTrue(_alice.Wallet.History.Any(entry => entry.Reason == TransactionReason.Contract && entry.Amount == contract.Reward));
        }

        [Test]
        public void Un_contrat_ralentit_lentrainement_de_moitie()
        {
            ReleaseFirstVersion();
            _session.Advance(2);
            Ok(new TrainVersionCommand(AiData.Public));
            double alone = _alice.Lab.TrainingSecondsLeft;
            AcceptFirst();
            Assert.AreEqual(alone * 2, _alice.Lab.TrainingSecondsLeft, 0.01);
            Ok(new AbandonContractCommand());
            Assert.AreEqual(alone, _alice.Lab.TrainingSecondsLeft, 0.01);
            Assert.AreEqual(RejectionReason.NoContract, Do(new AbandonContractCommand()));
        }

        [Test]
        public void En_retard_le_client_part_sans_payer()
        {
            ReleaseFirstVersion();
            _session.Advance(2);
            AcceptFirst();
            _session.Advance(_alice.Clients.SecondsToFinish + 1);
            _session.Advance(PlayerClients.RefillSeconds * 2);
            IReadOnlyContract contract = AcceptFirst();
            Ok(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));
            Assert.IsTrue(double.IsPositiveInfinity(_alice.Clients.SecondsToFinish));
            long before = _alice.Wallet.Balance.Cents;
            _session.Advance(contract.DelaySeconds + 1);
            Assert.IsNull(_alice.Clients.Current);
            Assert.AreEqual(0, _alice.Clients.Trust);
            Assert.AreEqual(1, _alice.Clients.Delivered);
            Assert.LessOrEqual(_alice.Wallet.Balance.Cents, before);
        }

        [Test]
        public void Il_faut_un_pc_allume_et_un_seul_contrat_a_la_fois()
        {
            ReleaseFirstVersion();
            _session.Advance(PlayerClients.RefillSeconds + 3);
            string first = _alice.Clients.Offers[0].Client.Id, second = _alice.Clients.Offers[1].Client.Id;
            Ok(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));
            Assert.AreEqual(RejectionReason.NoComputerRunning, Do(new AcceptContractCommand(first)));
            Ok(new ToggleDeviceCommand(Alice, PlayerProfile.PersonalComputerId));
            Ok(new AcceptContractCommand(first));
            Assert.AreEqual(RejectionReason.ContractInProgress, Do(new AcceptContractCommand(second)));
        }

        [Test]
        public void Clients_et_contrat_reviennent_avec_la_sauvegarde()
        {
            ReleaseFirstVersion();
            _session.Advance(PlayerClients.RefillSeconds + 3);
            IReadOnlyContract contract = AcceptFirst();
            _session.Advance(20);
            string offer = _alice.Clients.Offers[0].Client.Id;
            double progress = _alice.Clients.Progress, left = _alice.Clients.SecondsLeft;
            Start(_session.CreateSave(Alice));
            Assert.AreEqual(contract.Client, _alice.Clients.Current.Client);
            Assert.AreEqual(contract.Reward, _alice.Clients.Current.Reward);
            Assert.AreEqual(progress, _alice.Clients.Progress, 1e-9);
            Assert.AreEqual(left, _alice.Clients.SecondsLeft, 1e-9);
            Assert.AreEqual(offer, _alice.Clients.Offers[0].Client.Id);
        }

        [Test]
        public void Le_catalogue_est_equilibre()
        {
            Assert.AreEqual(ClientCatalog.All.Count, ClientCatalog.All.Select(client => client.Id).Distinct().Count());
            foreach (AiKind kind in System.Enum.GetValues(typeof(AiKind)))
                Assert.GreaterOrEqual(ClientCatalog.All.Count(client => client.Kind == kind && client.MinVersion == 1), 2, kind.ToString());
            foreach (ContractSize size in System.Enum.GetValues(typeof(ContractSize)))
                for (int version = 1; version <= AiCatalog.MaxVersion; version++)
                {
                    Assert.Greater(ClientCatalog.Reward(size, version, 100).Cents, ClientCatalog.Reward(size, version, 0).Cents);
                    if (version > 1) Assert.Greater(ClientCatalog.Reward(size, version, 0).Cents, ClientCatalog.Reward(size, version - 1, 0).Cents, $"{size} {version}");
                    double seconds = ClientCatalog.Work(size, version) / (ClientCatalog.ExpectedCompute(version) * ClientCatalog.ComputeShare);
                    Assert.Less(seconds, ClientCatalog.Delay(size), "Un PC adapté à la version livre à temps.");
                }
        }
    }
}
