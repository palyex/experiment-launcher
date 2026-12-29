using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    public class CharmTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly Placement Corner = new Placement(1, 0, 1, 30), Other = new Placement(-1, 0, -1, 0);
        private static readonly SpaceLayout Room = new SpaceLayout(6, 6, new[]
        {
            new SocketDefinition("mur", SocketKind.Power, 2.2, 0.3, 1), new SocketDefinition("mur-2", SocketKind.Power, 0, 0.3, 1.9), new SocketDefinition("box", SocketKind.Network, 1.8, 0.8, 0.4)
        });

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame()
        {
            var save = new PlayerSave { moneyCents = 200000000, experience = 60L * 14 * 13 };
            save.hardware.format = 1;
            foreach (string id in ProductKit.All[2].ProductIds.Concat(new[] { "cordon-3", "reseau-5", "charm-canard", "charm-chat", "boitier-standard" })) save.hardware.items.Add(new ItemSave { product = id, place = (int)ItemPlace.Stored });
            Load(save);
            foreach (ComponentCategory category in ComputerBuild.BuildOrder.Where(category => category != ComponentCategory.Charm && category != ComponentCategory.Cables))
            {
                Take(category);
                if (category == ComponentCategory.Case) Ok(new PlaceHeldCommand(Corner));
                else Ok(new InstallHeldCommand(Pc.Id));
                if (_alice.Hardware.Hands == HandsContent.CableEnd) Ok(new PlugEndCommand());
            }
            while (Pc.Build.NextCable != null) Ok(new ConnectCableCommand(Pc.Id));
            Ok(new ToggleComputerCommand(Pc.Id));
        }

        private void Load(PlayerSave save)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.Zero, new[] { new PremisesSite(Premises.Bedroom, new DeviceDefinition[0], Room) }, save);
        }

        private IReadOnlyComputer Pc => _alice.Hardware.Computers[0];
        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);
        private void Take(ComponentCategory category) => Ok(new TakeItemCommand(_alice.Hardware.Items.First(item => item.Product.Category == category && item.Place == ItemPlace.Stored).Id));

        [Test]
        public void Un_charm_saccroche_a_un_PC_allume_et_se_reprend()
        {
            Take(ComponentCategory.Charm);
            int compute = Pc.Build.Compute;
            Ok(new InstallHeldCommand(Pc.Id));
            Assert.IsTrue(Pc.Build.IsRunning, "Le PC continue de tourner.");
            Assert.AreEqual("charm-canard", Pc.Build.Installed(ComponentCategory.Charm).Product.Id);
            Assert.AreEqual(compute, Pc.Build.Compute, "Il ne change rien à la puissance.");
            Take(ComponentCategory.Charm);
            Assert.AreEqual(RejectionReason.SlotTaken, Do(new InstallHeldCommand(Pc.Id)), "Un seul par PC.");
            Ok(new StoreHeldCommand());
            Ok(new RemoveComponentCommand(Pc.Id, ComponentCategory.Charm));
            Assert.IsNull(Pc.Build.Installed(ComponentCategory.Charm));
            Assert.IsTrue(Pc.Build.IsRunning);
            Assert.AreEqual("charm-canard", _alice.Hardware.Held.Product.Id);
        }

        [Test]
        public void Un_PC_sans_charm_na_aucun_defaut() => Assert.IsEmpty(Pc.Build.FindFaults());

        [Test]
        public void Le_charm_survit_a_la_sauvegarde()
        {
            Take(ComponentCategory.Charm);
            Ok(new InstallHeldCommand(Pc.Id));
            Load(_alice.CreateSave());
            Assert.AreEqual("charm-canard", Pc.Build.Installed(ComponentCategory.Charm).Product.Id);
            Assert.IsTrue(Pc.Build.IsRunning);
        }

        [Test]
        public void Un_charm_ne_se_vend_pas_avec_le_PC()
        {
            Money price = _alice.Market.PriceOf(Pc, AskingPrice.Fair);
            Take(ComponentCategory.Charm);
            Ok(new InstallHeldCommand(Pc.Id));
            Assert.AreEqual(price, _alice.Market.PriceOf(Pc, AskingPrice.Fair));
            Assert.IsTrue(ComputerBuild.StaysWithOwner(ComponentCategory.Charm));
        }

        [Test]
        public void Un_PC_scelle_accepte_un_charm()
        {
            Ok(new ReceiveEditionCommand(EditionCatalog.Jojo.Id, 1));
            IReadOnlyComputer red = _alice.Hardware.Computers.Single(computer => computer.Build.IsSealed);
            Take(ComponentCategory.Charm);
            Ok(new InstallHeldCommand(red.Id));
            Assert.IsTrue(red.Build.IsSealed);
            Ok(new RemoveComponentCommand(red.Id, ComponentCategory.Charm));
            Ok(new StoreHeldCommand());
            Assert.AreEqual(RejectionReason.SealedEdition, Do(new RemoveComponentCommand(red.Id, ComponentCategory.Memory)), "Le reste ne se démonte toujours pas.");
        }

        [Test]
        public void Chaque_serie_limitee_garde_son_numero()
        {
            Ok(new ReceiveEditionCommand(EditionCatalog.Jojo.Id, 2));
            Assert.AreEqual(RejectionReason.AlreadyOwned, Do(new ReceiveEditionCommand(EditionCatalog.Jojo.Id, 3)));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new ReceiveEditionCommand("inconnue", 1)));
            Load(_alice.CreateSave());
            Assert.AreEqual(2, _alice.Editions.NumberOf(EditionCatalog.Jojo));
        }

        [Test]
        public void Le_PC_Palyex_arrive_avec_son_charm()
        {
            Ok(new ReceiveEditionCommand(EditionCatalog.Palyex.Id, 3));
            IReadOnlyComputer violet = _alice.Hardware.Computers.Single(computer => computer.Build.IsSealed);
            Assert.AreEqual("charm-palyex", violet.Build.Installed(ComponentCategory.Charm).Product.Id);
            Assert.AreEqual(RejectionReason.SealedEdition, Do(new RemoveComponentCommand(violet.Id, ComponentCategory.Charm)), "Il ne quitte pas son PC.");
            Load(_alice.CreateSave());
            Assert.AreEqual(3, _alice.Editions.NumberOf(EditionCatalog.Palyex));
            Assert.AreEqual(1, _alice.Hardware.Computers.Count(computer => computer.Build.IsSealed));
        }
    }
}
