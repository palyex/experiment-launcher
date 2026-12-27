using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using NUnit.Framework;

namespace AIIndustry.Tests
{
    public class HardwareTests
    {
        private static readonly PlayerId Alice = new PlayerId(1);
        private static readonly PlayerId Bob = new PlayerId(2);
        private static readonly string[] Starter = { "boitier-compact", "alimentation-400", "carte-mere-a4", "processeur-4", "refroidisseur-s", "memoire-ddr4-8", "stockage-256" };

        private GameSession _session;
        private PlayerProfile _alice;

        [SetUp]
        public void NewGame() => Start(5000);

        private void Start(long euros, PlayerSave save = null)
        {
            _session = new GameSession(false);
            _alice = _session.AddPlayer(Alice, Money.FromEuros(euros), new DeviceDefinition[0], save);
            _session.AddPlayer(Bob, Money.FromEuros(500), new DeviceDefinition[0]);
        }

        private RejectionReason Do(IGameCommand command) => _session.Execute(Alice, command).Reason;
        private void Ok(IGameCommand command) => Assert.AreEqual(RejectionReason.None, Do(command), command.GetType().Name);

        /// <summary>Achète un produit, attend la livraison et le prend en main.</summary>
        private void Hold(string product)
        {
            Ok(new OrderProductCommand(product));
            _session.Advance(PlayerHardware.DeliverySeconds);
            Ok(new UnpackParcelCommand(_alice.Hardware.Items.Last().Id));
        }

        private RejectionReason TryInstall(string product)
        {
            Hold(product);
            RejectionReason reason = Do(new InstallCarriedCommand());
            if (reason != RejectionReason.None) Ok(new StoreCarriedCommand());
            return reason;
        }

        private void Build(params string[] products)
        {
            foreach (string product in products) Assert.AreEqual(RejectionReason.None, TryInstall(product), product);
            while (_alice.Hardware.Computer.NextCable != null) Ok(new ConnectCableCommand());
        }

        [Test]
        public void Un_premier_PC_complet_tient_dans_500_euros_et_demarre()
        {
            Start(500);
            Build(Starter);
            Ok(new ToggleComputerCommand());
            Assert.IsTrue(_alice.Hardware.Computer.IsRunning);
            Assert.AreEqual(Money.FromEuros(189), _alice.Wallet.Balance);
            Build2AfterStop("graphique-4");
            Ok(new ToggleComputerCommand());
        }

        private void Build2AfterStop(string product)
        {
            Assert.AreEqual(RejectionReason.ComputerRunning, TryInstall(product), "On ne monte rien dans une machine allumée.");
            Ok(new ToggleComputerCommand());
            Ok(new TakeStoredCommand(_alice.Hardware.Items.Single(item => item.Place == ItemPlace.Stored).Id));
            Ok(new InstallCarriedCommand());
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand()));
            Ok(new ConnectCableCommand());
        }

        [Test]
        public void Un_achat_est_debite_puis_livre_apres_le_delai()
        {
            Ok(new OrderProductCommand("stockage-256"));
            Assert.AreEqual(Money.FromEuros(4971), _alice.Wallet.Balance);
            _session.Advance(PlayerHardware.DeliverySeconds - 0.1);
            Assert.AreEqual(ItemPlace.InTransit, _alice.Hardware.Items[0].Place);
            _session.Advance(0.2);
            Assert.AreEqual(ItemPlace.Parcel, _alice.Hardware.Items[0].Place);
        }

        [Test]
        public void Sans_argent_ou_produit_inconnu_rien_nest_commande()
        {
            Start(20);
            Assert.AreEqual(RejectionReason.NotEnoughMoney, Do(new OrderProductCommand("stockage-256")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new OrderProductCommand("gratuit")));
            Assert.AreEqual(RejectionReason.UnknownProduct, Do(new OrderProductCommand(null)));
            Assert.AreEqual(0, _alice.Hardware.Items.Count);
            Assert.AreEqual(Money.FromEuros(20), _alice.Wallet.Balance);
        }

        [Test]
        public void Les_cartons_ont_chacun_leur_place_et_leur_nombre_est_limite()
        {
            for (int i = 0; i < PlayerHardware.ParcelSlots; i++) Ok(new OrderProductCommand("refroidisseur-s"));
            Money before = _alice.Wallet.Balance;
            Assert.AreEqual(RejectionReason.TooManyParcels, Do(new OrderProductCommand("refroidisseur-s")));
            Assert.AreEqual(before, _alice.Wallet.Balance, "Une commande refusée ne coûte rien.");
            CollectionAssert.AllItemsAreUnique(_alice.Hardware.Items.Select(item => item.ParcelSlot));
        }

        [Test]
        public void On_ne_porte_quun_objet_a_la_fois()
        {
            Hold("stockage-256");
            Ok(new OrderProductCommand("stockage-256"));
            _session.Advance(60);
            int second = _alice.Hardware.Items.Last().Id;
            Assert.AreEqual(RejectionReason.HandsFull, Do(new UnpackParcelCommand(second)));
            Ok(new StoreCarriedCommand());
            Assert.AreEqual(RejectionReason.HandsEmpty, Do(new StoreCarriedCommand()));
            Ok(new UnpackParcelCommand(second));
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new UnpackParcelCommand(second)));
        }

        [Test]
        public void Renvoyer_un_objet_rembourse_une_seule_fois()
        {
            Hold("graphique-24");
            int id = _alice.Hardware.Carried.Id;
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ReturnProductCommand(id)), "Il faut d'abord le ranger.");
            Ok(new StoreCarriedCommand());
            Ok(new ReturnProductCommand(id));
            Assert.AreEqual(Money.FromEuros(5000), _alice.Wallet.Balance);
            Assert.AreEqual(RejectionReason.UnknownItem, Do(new ReturnProductCommand(id)));
            Assert.AreEqual(Money.FromEuros(5000), _alice.Wallet.Balance);
        }

        [Test]
        public void Un_joueur_ne_touche_pas_au_materiel_dun_autre()
        {
            Ok(new OrderProductCommand("stockage-256"));
            _session.Advance(60);
            Assert.AreEqual(RejectionReason.UnknownItem, _session.Execute(Bob, new UnpackParcelCommand(_alice.Hardware.Items[0].Id)).Reason);
        }

        [Test]
        public void Les_incompatibilites_sont_refusees_au_montage()
        {
            Assert.AreEqual(RejectionReason.MissingCase, TryInstall("carte-mere-a4"));
            Build("boitier-compact");
            Assert.AreEqual(RejectionReason.MotherboardTooLarge, TryInstall("carte-mere-b5"));
            Assert.AreEqual(RejectionReason.MissingMotherboard, TryInstall("processeur-4"));
            Build("carte-mere-a4");
            Assert.AreEqual(RejectionReason.WrongSocket, TryInstall("processeur-12"));
            Assert.AreEqual(RejectionReason.WrongMemory, TryInstall("memoire-ddr5-32"));
            Assert.AreEqual(RejectionReason.MissingProcessor, TryInstall("refroidisseur-s"));
            Assert.AreEqual(RejectionReason.CardTooLong, TryInstall("graphique-24"));
            Assert.AreEqual(RejectionReason.SlotTaken, TryInstall("boitier-standard"));
        }

        [Test]
        public void La_machine_explique_pourquoi_elle_refuse_de_demarrer()
        {
            Assert.AreEqual(RejectionReason.MissingCase, Do(new ToggleComputerCommand()));
            var expected = new Dictionary<string, RejectionReason>
            {
                ["boitier-standard"] = RejectionReason.MissingMotherboard, ["carte-mere-b5"] = RejectionReason.MissingProcessor,
                ["processeur-12"] = RejectionReason.MissingCooler, ["refroidisseur-s"] = RejectionReason.MissingMemory,
                ["memoire-ddr5-32"] = RejectionReason.MissingStorage, ["stockage-1000"] = RejectionReason.MissingPowerSupply,
                ["alimentation-400"] = RejectionReason.NoDisplay
            };
            foreach (KeyValuePair<string, RejectionReason> step in expected)
            {
                Assert.AreEqual(RejectionReason.None, TryInstall(step.Key));
                Assert.AreEqual(step.Value, Do(new ToggleComputerCommand()), step.Key);
            }
            Build("graphique-24");
            CollectionAssert.AreEqual(new[] { RejectionReason.CoolerTooWeak, RejectionReason.PowerSupplyTooWeak }, _alice.Hardware.Computer.FindFaults());
        }

        [Test]
        public void On_demonte_dans_lordre_et_les_cables_suivent()
        {
            Build(Starter);
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Case)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Motherboard)));
            Assert.AreEqual(RejectionReason.BlockedByAnotherPart, Do(new RemoveComponentCommand(ComponentCategory.Processor)));
            Ok(new RemoveComponentCommand(ComponentCategory.PowerSupply));
            Assert.IsFalse(_alice.Hardware.Computer.IsConnected(CableKind.Motherboard));
            Assert.AreEqual(RejectionReason.HandsFull, Do(new RemoveComponentCommand(ComponentCategory.Memory)));
            Ok(new InstallCarriedCommand());
            Assert.AreEqual(RejectionReason.CableMissing, Do(new ToggleComputerCommand()));
        }

        [Test]
        public void La_sauvegarde_redonne_exactement_la_meme_partie()
        {
            Build(Starter);
            Ok(new ToggleComputerCommand());
            Hold("graphique-4");
            Ok(new StoreCarriedCommand());
            Hold("stockage-1000");
            Ok(new OrderProductCommand("memoire-ddr4-16"));
            _session.Advance(3);
            PlayerSave save = _alice.CreateSave();
            Money balance = _alice.Wallet.Balance;

            Start(500, save);
            Assert.AreEqual(balance, _alice.Wallet.Balance);
            Assert.IsTrue(_alice.Hardware.Computer.IsRunning);
            Assert.AreEqual("stockage-1000", _alice.Hardware.Carried.Product.Id);
            Assert.AreEqual("graphique-4", _alice.Hardware.Items.Single(item => item.Place == ItemPlace.Stored).Product.Id);
            Assert.AreEqual(PlayerHardware.DeliverySeconds - 3, _alice.Hardware.Items.Single(item => item.Place == ItemPlace.InTransit).SecondsLeft, 0.001);
        }

        [Test]
        public void Une_sauvegarde_trafiquee_ne_cree_pas_de_montage_impossible()
        {
            var save = new PlayerSave { moneyCents = -5, hardware = new HardwareSave { cables = 99, running = true } };
            foreach (string id in new[] { "processeur-12", "carte-mere-a4", "boitier-compact", "carte-mere-a4", "inconnu", null })
                save.hardware.items.Add(new ItemSave { product = id, place = (int)ItemPlace.Installed });
            save.hardware.items.Add(null);
            save.hardware.items.Add(new ItemSave { product = "stockage-256", place = 42 });
            for (int i = 0; i < 2; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Carried });
            for (int i = 0; i < 12; i++) save.hardware.items.Add(new ItemSave { product = "stockage-256", place = (int)ItemPlace.Parcel, slot = 3 });

            Start(500, save);
            Assert.AreEqual(Money.Zero, _alice.Wallet.Balance);
            Assert.IsFalse(_alice.Hardware.Computer.IsRunning);
            Assert.IsNull(_alice.Hardware.Computer.Installed(ComponentCategory.Processor));
            Assert.AreEqual(1, _alice.Hardware.Items.Count(item => item.Place == ItemPlace.Carried));
            CollectionAssert.AllItemsAreUnique(_alice.Hardware.Items.Where(item => item.Place == ItemPlace.Parcel).Select(item => item.ParcelSlot));
        }

        [Test]
        public void Le_catalogue_permet_de_monter_chaque_produit()
        {
            CollectionAssert.AllItemsAreUnique(ProductCatalog.All.Select(product => product.Id));
            foreach (ComponentCategory category in System.Enum.GetValues(typeof(ComponentCategory)))
                Assert.IsTrue(ProductCatalog.All.Any(product => product.Category == category), category.ToString());
            Build("boitier-standard", "alimentation-1000", "carte-mere-b5", "processeur-12", "refroidisseur-l", "memoire-ddr5-32", "stockage-1000", "graphique-24");
            Ok(new ToggleComputerCommand());
        }
    }
}
